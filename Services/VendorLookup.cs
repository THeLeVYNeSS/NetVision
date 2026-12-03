namespace NetVision.Services;

public static class VendorLookup
{
    // Small offline starter set. Extend with an IEEE OUI database for broad coverage.
    private static readonly Dictionary<string, string> Vendors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["00:1A:2B"]="Ayecom", ["00:1B:63"]="Apple", ["00:1C:B3"]="Apple",
        ["3C:5A:B4"]="Google", ["F4:F5:D8"]="Google", ["00:1A:11"]="Google",
        ["00:1B:21"]="Intel", ["3C:97:0E"]="Intel", ["00:1E:67"]="Intel",
        ["00:1E:C9"]="Dell", ["F8:BC:12"]="Dell", ["B8:CA:3A"]="Dell",
        ["00:17:A4"]="HP", ["3C:D9:2B"]="HP", ["00:1F:29"]="HP",
        ["00:1B:FC"]="Cisco", ["00:26:0B"]="Cisco", ["00:1E:49"]="Cisco",
        ["00:0C:29"]="VMware", ["00:50:56"]="VMware",
        ["00:15:5D"]="Microsoft Hyper-V", ["00:1D:D8"]="D-Link",
        ["00:1F:33"]="Netgear", ["C4:04:15"]="Ubiquiti", ["24:A4:3C"]="Ubiquiti",
        ["00:1D:7E"]="TP-Link", ["50:C7:BF"]="TP-Link",
        ["00:08:9B"]="Synology", ["00:11:32"]="Synology",
        ["00:04:4B"]="NVIDIA"
    };

    public static string Lookup(string mac)
    {
        if (string.IsNullOrWhiteSpace(mac)) return "Unknown";
        var prefix = string.Join(':', mac.Split(':').Take(3));
        return Vendors.TryGetValue(prefix, out var vendor) ? vendor : "Unknown";
    }
}