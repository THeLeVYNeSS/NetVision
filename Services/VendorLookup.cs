using System.Net.Http;

namespace NetVision.Services;

public static class VendorLookup
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(12) };
    private static readonly SemaphoreSlim LoadLock = new(1, 1);
    private static readonly Dictionary<string, string> Vendors = new(StringComparer.OrdinalIgnoreCase);
    private static bool _loaded;

    private static readonly Dictionary<string, string> Fallback = new(StringComparer.OrdinalIgnoreCase)
    {
        ["001B63"]="Apple", ["001CB3"]="Apple", ["3C0754"]="Apple", ["F0DCE2"]="Apple",
        ["3C5AB4"]="Google", ["F4F5D8"]="Google", ["001A11"]="Google",
        ["001B21"]="Intel", ["3C970E"]="Intel", ["001E67"]="Intel",
        ["001EC9"]="Dell", ["F8BC12"]="Dell", ["B8CA3A"]="Dell",
        ["0017A4"]="HP", ["3CD92B"]="HP", ["001F29"]="HP",
        ["001BFC"]="Cisco", ["00260B"]="Cisco", ["001E49"]="Cisco",
        ["000C29"]="VMware", ["005056"]="VMware", ["00155D"]="Microsoft Hyper-V",
        ["001DD8"]="D-Link", ["001F33"]="Netgear", ["C40415"]="Ubiquiti",
        ["24A43C"]="Ubiquiti", ["001D7E"]="TP-Link", ["50C7BF"]="TP-Link",
        ["00089B"]="Synology", ["001132"]="Synology", ["00044B"]="NVIDIA",
        ["001632"]="Samsung", ["000B82"]="Zebra Technologies", ["001E0B"]="Zebra Technologies",
        ["001A80"]="Brother", ["0024BE"]="Brother", ["008077"]="Epson",
        ["000D4B"]="Hikvision", ["C056E3"]="Hikvision", ["001C27"]="Axis Communications",
        ["ACCC8E"]="Axis Communications", ["001B11"]="MikroTik", ["4C5E0C"]="MikroTik"
    };

    private static string DatabasePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetVision", "oui.csv");

    public static string Lookup(string mac)
    {
        var hex = Normalize(mac);
        if (hex.Length < 6) return string.IsNullOrWhiteSpace(mac) ? "Unknown (no MAC)" : "Unknown OUI";
        if (IsLocallyAdministered(hex)) return "Private / randomized MAC";

        lock (Vendors)
        {
            for (int length = Math.Min(9, hex.Length); length >= 6; length--)
            {
                if (length is not (6 or 7 or 9)) continue;
                if (Vendors.TryGetValue(hex[..length], out var fullName)) return fullName;
            }
        }

        for (int length = Math.Min(9, hex.Length); length >= 6; length--)
        {
            if (length is not (6 or 7 or 9)) continue;
            if (Fallback.TryGetValue(hex[..length], out var name)) return name;
        }
        return "Unknown OUI";
    }

    public static async Task<string> LookupAsync(string mac, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(mac)) return "Unknown (no MAC)";
        await EnsureDatabaseLoadedAsync(token);
        return Lookup(mac);
    }

    private static async Task EnsureDatabaseLoadedAsync(CancellationToken token)
    {
        if (_loaded) return;
        await LoadLock.WaitAsync(token);
        try
        {
            if (_loaded) return;
            Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);

            if (!File.Exists(DatabasePath) || File.GetLastWriteTimeUtc(DatabasePath) < DateTime.UtcNow.AddDays(-30))
            {
                try
                {
                    using var response = await Http.GetAsync("https://www.macaddressvendor.com/oui.csv", token);
                    response.EnsureSuccessStatusCode();
                    var csv = await response.Content.ReadAsStringAsync(token);
                    if (csv.Length > 100_000 && csv.StartsWith("prefix,", StringComparison.OrdinalIgnoreCase))
                    {
                        var temp = DatabasePath + ".tmp";
                        await File.WriteAllTextAsync(temp, csv, token);
                        File.Move(temp, DatabasePath, true);
                    }
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    // A timed-out refresh falls back to the last cached database.
                }
                catch (HttpRequestException) { }
                catch (TaskCanceledException) when (!token.IsCancellationRequested) { }
                catch (IOException) { }
            }

            if (File.Exists(DatabasePath))
            {
                try
                {
                    foreach (var line in await File.ReadAllLinesAsync(DatabasePath, token).ConfigureAwait(false))
                    {
                        if (line.Length < 8 || line.StartsWith("prefix,", StringComparison.OrdinalIgnoreCase)) continue;
                        var firstComma = line.IndexOf(',');
                        var lastComma = line.LastIndexOf(',');
                        if (firstComma <= 0 || lastComma <= firstComma) continue;
                        var prefix = new string(line[..firstComma].Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
                        var vendor = line[(lastComma + 1)..].Trim().Trim('"');
                        if (prefix.Length is 6 or 7 or 9 && vendor.Length > 0)
                            lock (Vendors) Vendors[prefix] = vendor;
                    }
                }
                catch (IOException) { }
            }
            _loaded = true;
        }
        finally { LoadLock.Release(); }
    }

    private static string Normalize(string mac) =>
        new(mac.Where(Uri.IsHexDigit).Select(char.ToUpperInvariant).ToArray());

    private static bool IsLocallyAdministered(string hex) =>
        hex.Length >= 2 && (Convert.ToInt32(hex[..2], 16) & 0x02) != 0;
}