namespace NetVision.Services;

public static class VendorLookup
{
    // Common IEEE OUI prefixes. This offline list is a practical starter, not the complete IEEE registry.
    private static readonly Dictionary<string, string> Vendors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["001B63"]="Apple", ["001CB3"]="Apple", ["3C0754"]="Apple", ["F0DCE2"]="Apple", ["A4B197"]="Apple", ["ACBC32"]="Apple",
        ["3C5AB4"]="Google", ["F4F5D8"]="Google", ["001A11"]="Google", ["A4:77:33".Replace(":","")]="Google",
        ["001B21"]="Intel", ["3C970E"]="Intel", ["001E67"]="Intel", ["A4C3F0"]="Intel", ["001B77"]="Intel",
        ["001EC9"]="Dell", ["F8BC12"]="Dell", ["B8CA3A"]="Dell", ["D067E5"]="Dell", ["001E4F"]="Dell",
        ["0017A4"]="HP", ["3CD92B"]="HP", ["001F29"]="HP", ["2C768A"]="HP", ["9C8E99"]="HP",
        ["001BFC"]="Cisco", ["00260B"]="Cisco", ["001E49"]="Cisco", ["F07F06"]="Cisco", ["0021A0"]="Cisco",
        ["000C29"]="VMware", ["005056"]="VMware", ["00155D"]="Microsoft Hyper-V",
        ["001DD8"]="D-Link", ["001F33"]="Netgear", ["C40415"]="Ubiquiti", ["24A43C"]="Ubiquiti", ["FC:EC:DA".Replace(":","")]="Ubiquiti",
        ["001D7E"]="TP-Link", ["50C7BF"]="TP-Link", ["EC086B"]="TP-Link", ["B0487A"]="TP-Link",
        ["00089B"]="Synology", ["001132"]="Synology", ["00044B"]="NVIDIA",
        ["001632"]="Samsung", ["002566"]="Samsung", ["E4:7C:F9".Replace(":","")]="Samsung",
        ["000B82"]="Zebra Technologies", ["001E0B"]="Zebra Technologies", ["AC3FA4"]="Zebra Technologies",
        ["001A80"]="Brother", ["0024BE"]="Brother", ["008077"]="Epson",
        ["000D4B"]="Hikvision", ["C056E3"]="Hikvision", ["001C27"]="Axis Communications", ["ACCC8E"]="Axis Communications",
        ["000C42"]="PC Engines", ["001B11"]="MikroTik", ["4C5E0C"]="MikroTik",
        ["001A92"]="Belkin", ["001F3F"]="TP-Link", ["001E58"]="D-Link"
    };

    public static string Lookup(string mac)
    {
        if (string.IsNullOrWhiteSpace(mac)) return "Unknown (no MAC)";
        var hex = new string(mac.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
        if (hex.Length < 6) return "Unknown";
        if ((Convert.ToInt32(hex[..2], 16) & 0x02) != 0) return "Private / randomized MAC";
        return Vendors.TryGetValue(hex[..6], out var vendor) ? vendor : "Unknown OUI";
    }
}