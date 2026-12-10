using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;\nusing System.Text.RegularExpressions;

namespace NetVision.Services;

public sealed record PingSample(DateTime Time, string Target, long? Milliseconds, string Status);
public sealed record PortTestResult(int Port, string State, long? Milliseconds);
public sealed record SpeedTestResult(DateTime Timestamp, string Server, double DownloadMbps, double UploadMbps, double LatencyMs, double JitterMs);
public sealed record AdapterInfo(string Name, string Description, string Status, string Type, string Mac, string Addresses, string Gateways, string Dns, string Speed);

public static class NetworkDiagnostics
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(35) };
    private static string HistoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetVision", "diagnostics.json");

    public static async Task<PingSample> PingAsync(string target, CancellationToken token)
    {
        using var ping = new Ping();
        var sw = Stopwatch.StartNew();
        try
        {
            var reply = await ping.SendPingAsync(target, 2500).WaitAsync(token);
            return new(DateTime.Now, target, reply.Status == IPStatus.Success ? reply.RoundtripTime : null, reply.Status.ToString());
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { return new(DateTime.Now, target, null, ex.GetType().Name); }
    }

    public static async Task<List<(int Hop, string Address, string Status, long? Ms)>> TraceRouteAsync(string target, int maxHops, IProgress<(int Hop, string Address, string Status, long? Ms)>? progress, CancellationToken token)
    {
        var results = new List<(int, string, string, long?)>();
        using var ping = new Ping();
        byte[] buffer = Encoding.ASCII.GetBytes("NETVISION-TRACE");
        for (int ttl = 1; ttl <= Math.Clamp(maxHops, 1, 40); ttl++)
        {
            token.ThrowIfCancellationRequested();
            var options = new PingOptions(ttl, true);
            var sw = Stopwatch.StartNew();
            try
            {
                var reply = await ping.SendPingAsync(target, 1800, buffer, options).WaitAsync(token);
                string address = reply.Address?.ToString() ?? "*";
                string status = reply.Status.ToString();
                long? ms = reply.Status is IPStatus.Success or IPStatus.TtlExpired ? reply.RoundtripTime : null;
                var row = (ttl, address, status, ms);
                results.Add(row); progress?.Report(row);
                if (reply.Status == IPStatus.Success) break;
            }
            catch (OperationCanceledException) { throw; }
            catch
            {
                var row = (ttl, "*", "Timeout / no reply", (long?)null);
                results.Add(row); progress?.Report(row);
            }
        }
        return results;
    }

    public static async Task<List<string>> DnsLookupAsync(string host, string recordType, CancellationToken token)
    {
        if (recordType is "MX" or "CNAME" or "TXT" or "PTR")
        {
            var psi = new ProcessStartInfo("nslookup", $"-type={recordType} \\"{host}\\"")
            {
                RedirectStandardOutput = true, RedirectStandardError = true,
                UseShellExecute = false, CreateNoWindow = true
            };
            using var process = Process.Start(psi) ?? throw new IOException("Could not start nslookup.");
            string stdout = await process.StandardOutput.ReadToEndAsync(token);
            string stderr = await process.StandardError.ReadToEndAsync(token);
            await process.WaitForExitAsync(token);
            var text = (stdout + Environment.NewLine + stderr).Trim();
            if (string.IsNullOrWhiteSpace(text)) throw new IOException("nslookup returned no output.");
            return text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).ToList();
        }
        var addresses = await Dns.GetHostAddressesAsync(host, token);
        return recordType switch
        {
            "A" => addresses.Where(x => x.AddressFamily == AddressFamily.InterNetwork).Select(x => x.ToString()).ToList(),
            "AAAA" => addresses.Where(x => x.AddressFamily == AddressFamily.InterNetworkV6).Select(x => x.ToString()).ToList(),
            _ => addresses.Select(x => x.ToString()).ToList()
        };
    }

    public static async Task<List<PortTestResult>> TestPortsAsync(string host, IEnumerable<int> ports, IProgress<PortTestResult>? progress, CancellationToken token)
    {
        var list = ports.Distinct().ToList();
        if (list.Count is 0 or > 128) throw new ArgumentException("Choose between 1 and 128 TCP ports.");
        var results = new System.Collections.Concurrent.ConcurrentBag<PortTestResult>();
        using var gate = new SemaphoreSlim(24);
        await Task.WhenAll(list.Select(async port =>
        {
            await gate.WaitAsync(token);
            try
            {
                var sw = Stopwatch.StartNew();
                using var client = new TcpClient();
                try
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(1800);
                    await client.ConnectAsync(host, port, timeout.Token);
                    var item = new PortTestResult(port, "Open", sw.ElapsedMilliseconds);
                    results.Add(item); progress?.Report(item);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    var item = new PortTestResult(port, "Timeout", null); results.Add(item); progress?.Report(item);
                }
                catch (SocketException)
                {
                    var item = new PortTestResult(port, "Closed / unreachable", sw.ElapsedMilliseconds); results.Add(item); progress?.Report(item);
                }
            }
            finally { gate.Release(); }
        }));
        return results.OrderBy(x => x.Port).ToList();
    }

    public static List<AdapterInfo> GetAdapters() => NetworkInterface.GetAllNetworkInterfaces().Select(n =>
    {
        var p = n.GetIPProperties();
        string addresses = string.Join(Environment.NewLine, p.UnicastAddresses.Select(a => $"{a.Address}  /  {a.PrefixLength}"));
        string gateways = string.Join(", ", p.GatewayAddresses.Select(g => g.Address.ToString()));
        string dns = string.Join(", ", p.DnsAddresses.Select(d => d.ToString()));
        string mac = string.Join(":", n.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2")));
        return new AdapterInfo(n.Name, n.Description, n.OperationalStatus.ToString(), n.NetworkInterfaceType.ToString(), mac, addresses, gateways, dns, n.Speed > 0 ? $"{n.Speed / 1_000_000.0:N0} Mbps" : "Unknown");
    }).ToList();

    public static async Task<SpeedTestResult> RunInternetSpeedTestAsync(string serverBaseUrl, IProgress<string>? progress, CancellationToken token)
    {
        var baseUrl = serverBaseUrl.TrimEnd('/') + "/";
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("Use a valid HTTPS LibreSpeed-compatible backend URL.");
        progress?.Report("Measuring latency and jitter...");
        var samples = new List<double>();
        for (int i = 0; i < 8; i++)
        {
            var sw = Stopwatch.StartNew();
            using var response = await Http.GetAsync(new Uri(uri, "empty.php"), HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            samples.Add(sw.Elapsed.TotalMilliseconds);
        }
        double latency = samples.Average();
        double jitter = samples.Zip(samples.Skip(1), (a,b) => Math.Abs(a-b)).DefaultIfEmpty(0).Average();

        progress?.Report("Measuring download...");
        const int downloadBytes = 12 * 1024 * 1024;
        var downloadUrl = new Uri(uri, $"garbage.php?ckSize={downloadBytes}&r={Guid.NewGuid():N}");
        var swDown = Stopwatch.StartNew();
        using (var response = await Http.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, token))
        {
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(token);
            byte[] buffer = new byte[64 * 1024];
            long total = 0;
            while (true)
            {
                int read = await stream.ReadAsync(buffer, token);
                if (read == 0) break;
                total += read;
            }
            if (total < 256 * 1024) throw new IOException("The test server returned too little download data.");
            double downloadMbps = total * 8d / swDown.Elapsed.TotalSeconds / 1_000_000d;

            progress?.Report("Measuring upload...");
            byte[] payload = new byte[4 * 1024 * 1024];
            Random.Shared.NextBytes(payload);
            using var content = new ByteArrayContent(payload);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            var swUp = Stopwatch.StartNew();
            using var upload = await Http.PostAsync(new Uri(uri, "empty.php"), content, token);
            upload.EnsureSuccessStatusCode();
            double uploadMbps = payload.Length * 8d / swUp.Elapsed.TotalSeconds / 1_000_000d;
            var result = new SpeedTestResult(DateTime.Now, uri.Host, downloadMbps, uploadMbps, latency, jitter);
            SaveSpeedResult(result);
            progress?.Report("Speedtest complete.");
            return result;
        }
    }

    private static void SaveSpeedResult(SpeedTestResult result)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(HistoryPath)!);
        List<SpeedTestResult> history = [];
        try { if (File.Exists(HistoryPath)) history = JsonSerializer.Deserialize<List<SpeedTestResult>>(File.ReadAllText(HistoryPath)) ?? []; } catch { }
        history.Insert(0, result);
        File.WriteAllText(HistoryPath, JsonSerializer.Serialize(history.Take(50), new JsonSerializerOptions { WriteIndented = true }));
    }

    public static async Task<long> RunLanSenderAsync(string host, int port, int seconds, IProgress<long>? bytesProgress, CancellationToken token)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(host, port, token);
        await using var stream = client.GetStream();
        byte[] buffer = new byte[1024 * 1024];
        Random.Shared.NextBytes(buffer);
        var until = DateTime.UtcNow.AddSeconds(Math.Clamp(seconds, 3, 60));
        long total = 0;
        while (DateTime.UtcNow < until)
        {
            await stream.WriteAsync(buffer, token);
            total += buffer.Length;
            bytesProgress?.Report(total);
        }
        await stream.FlushAsync(token);
        return total;
    }

    public static async Task RunLanReceiverAsync(int port, Action<long> completed, CancellationToken token)
    {
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        try
        {
            using var client = await listener.AcceptTcpClientAsync(token);
            await using var stream = client.GetStream();
            byte[] buffer = new byte[1024 * 1024];
            long total = 0;
            int read;
            while ((read = await stream.ReadAsync(buffer, token)) > 0) total += read;
            completed(total);
        }
        finally { listener.Stop(); }
    }

    public static string FormatMbps(long bytes, TimeSpan elapsed) =>
        elapsed.TotalSeconds <= 0 ? "—" : $"{bytes * 8d / elapsed.TotalSeconds / 1_000_000d:N2} Mbps";
}