using System.Collections;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using NetVision.Models;

namespace NetVision.Services;

public sealed class NetworkScanner
{
    private static readonly int[] FingerprintPorts = [22, 23, 53, 80, 135, 139, 443, 445, 515, 554, 631, 3389, 8080, 8443, 9100];
    private static readonly int[] ExtendedPorts = [21, 25, 110, 143, 5900];
    private readonly SemaphoreSlim _limit = new(64);

    public async Task<List<NetworkDevice>> ScanAsync(string cidrOrRange, bool scanPorts, IProgress<(int done, int total, string ip)>? progress, CancellationToken token)
    {
        var addresses = ParseRange(cidrOrRange);
        var results = new System.Collections.Concurrent.ConcurrentBag<NetworkDevice>();
        int done = 0;
        var tasks = addresses.Select(async ip =>
        {
            await _limit.WaitAsync(token);
            try
            {
                var device = await ProbeAsync(ip, scanPorts, token);
                if (device != null) results.Add(device);
            }
            finally
            {
                _limit.Release();
                var n = Interlocked.Increment(ref done);
                progress?.Report((n, addresses.Count, ip.ToString()));
            }
        });
        await Task.WhenAll(tasks);
        return results.OrderBy(d => IPAddress.Parse(d.IpAddress).GetAddressBytes(), ByteArrayComparer.Instance).ToList();
    }

    private static async Task<NetworkDevice?> ProbeAsync(IPAddress ip, bool scanPorts, CancellationToken token)
    {
        using var ping = new Ping();
        try
        {
            PingReply? reply = null;
            try
            {
                reply = await ping.SendPingAsync(ip, 700);
            }
            catch { /* ICMP may be blocked; TCP fingerprinting below can still discover the host. */ }

            var host = ip.ToString();
            if (reply?.Status == IPStatus.Success)
            {
                try
                {
                    var entry = await Dns.GetHostEntryAsync(ip.ToString());
                    if (!string.IsNullOrWhiteSpace(entry.HostName)) host = entry.HostName;
                }
                catch { }
            }

            // Ping first to populate the local ARP cache, then resolve the hardware address.
            var mac = ArpResolver.Resolve(ip);
            var vendor = await VendorLookup.LookupAsync(mac, token);
            var portsToProbe = scanPorts ? FingerprintPorts.Concat(ExtendedPorts).Distinct().ToArray() : FingerprintPorts;
            var open = new System.Collections.Concurrent.ConcurrentBag<int>();
            await Task.WhenAll(portsToProbe.Select(async port =>
            {
                if (await IsPortOpen(ip, port, token)) open.Add(port);
            }));

            var openPorts = open.Order().ToList();
            var pingSucceeded = reply?.Status == IPStatus.Success;
            if (!pingSucceeded && openPorts.Count == 0) return null;

            var device = new NetworkDevice
            {
                IpAddress = ip.ToString(),
                Hostname = host,
                MacAddress = mac,
                Vendor = vendor,
                IsOnline = true,
                PingMs = pingSucceeded ? reply!.RoundtripTime : null,
                OpenPorts = openPorts,
                LastSeen = DateTime.Now
            };
            device.DeviceType = DeviceClassifier.Classify(device);
            return device;
        }
        catch (OperationCanceledException) { throw; }
        catch { return null; }
    }

    private static async Task<bool> IsPortOpen(IPAddress ip, int port, CancellationToken token)
    {
        using var client = new TcpClient();
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(token);
            cts.CancelAfter(450);
            await client.ConnectAsync(ip, port, cts.Token);
            return client.Connected;
        }
        catch { return false; }
    }

    public static List<IPAddress> ParseRange(string input)
    {
        input = input.Trim();
        if (input.Contains('-'))
        {
            var parts = input.Split('-', 2);
            var start = IPAddress.Parse(parts[0].Trim()).GetAddressBytes();
            var end = IPAddress.Parse(parts[1].Trim()).GetAddressBytes();
            if (start.Length != 4 || end.Length != 4) throw new ArgumentException("Only IPv4 ranges are supported.");
            uint a = ToUInt(start), b = ToUInt(end);
            if (b < a || b - a > 4095) throw new ArgumentException("The range must be ordered and contain at most 4096 addresses.");
            return Enumerable.Range(0, checked((int)(b - a + 1))).Select(i => FromUInt(a + (uint)i)).ToList();
        }
        if (input.Contains('/'))
        {
            var parts = input.Split('/');
            var ip = IPAddress.Parse(parts[0].Trim());
            if (ip.AddressFamily != AddressFamily.InterNetwork || !int.TryParse(parts[1], out int prefix) || prefix is < 16 or > 32)
                throw new ArgumentException("CIDR must be IPv4 with prefix /16 through /32.");
            uint addr = ToUInt(ip.GetAddressBytes());
            uint mask = prefix == 0 ? 0 : uint.MaxValue << (32 - prefix);
            uint network = addr & mask, broadcast = network | ~mask;
            if (broadcast - network > 4095) throw new ArgumentException("For safety, scan ranges are limited to 4096 addresses.");
            return Enumerable.Range(0, checked((int)(broadcast - network + 1))).Select(i => FromUInt(network + (uint)i)).ToList();
        }
        var single = IPAddress.Parse(input);
        if (single.AddressFamily != AddressFamily.InterNetwork) throw new ArgumentException("Only IPv4 is supported.");
        return [single];
    }

    private static uint ToUInt(byte[] b) => ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
    private static IPAddress FromUInt(uint v) => new IPAddress(new byte[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v });

    private sealed class ByteArrayComparer : IComparer<byte[]>
    {
        public static readonly ByteArrayComparer Instance = new();
        public int Compare(byte[]? x, byte[]? y) => StructuralComparisons.StructuralComparer.Compare(x, y);
    }
}