namespace NetVision.Services;

public static class VendorLookup
{
    // Offline OUI starter database. Unknown prefixes remain explicitly Unknown.
    // MAC input is normalized so colon, hyphen and dotted formats are accepted.
    private static readonly Dictionary<string, string> Vendors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["001A2B"]="Ayecom", ["001B63"]="Apple", ["001CB3"]="Apple", ["F0DCE2"]="Apple",
        ["3C5AB4"]="Google", ["F4F5D8"]="Google", ["001A11"]="Google",
        ["001B21"]="Intel", ["3C970E"]="Intel", ["001E67"]="Intel", ["A4C3F0"]="Intel",
        ["001EC9"]="Dell", ["F8BC12"]="Dell", ["B8CA3A"]="Dell", ["D067E5"]="Dell",
        ["0017A4"]="HP", ["3CD92B"]="HP", ["001F29"]="HP", ["8C8Caa"]="HP",
        ["001BFC"]="Cisco", ["00260B"]="Cisco", ["001E49"]="Cisco", ["F07F06"]="Cisco",
        ["000C29"]="VMware", ["005056"]="VMware", ["00155D"]="Microsoft Hyper-V",
        ["001DD8"]="D-Link", ["001F33"]="Netgear", ["C40415"]="Ubiquiti", ["24A43C"]="Ubiquiti",
        ["001D7E"]="TP-Link", ["50C7BF"]="TP-Link", ["EC086B"]="TP-Link",
        ["00089B"]="Synology", ["001132"]="Synology", ["00044B"]="NVIDIA",
        ["001B44"]=" nedap", ["001E8C"]="ომპ", ["001565"]=" Zyxel",
        ["000B82"]="Zebra Technologies", ["001E0B"]="Zebra Technologies",
        ["0000F0"]="Samsung", ["001632"]="Samsung", ["8C7712"]="Samsung",
        ["001A80"]="Brother", ["0024BE"]="Brother", ["008077"]="Epson",
        ["000D4B"]="Hikvision", ["C0:56:E3".Replace(":","")]="Hikvision",
        ["001C27"]="Axis Communications", ["ACCC8E"]="Axis Communications"
    };

    public static string Lookup(string mac)
    {
        if (string.IsNullOrWhiteSpace(mac)) return "Unknown (no MAC)";
        var hex = new string(mac.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
        if (hex.Length < 6) return "Unknown";
        var prefix = hex[..6];
        // Locally administered / randomized MACs do not identify the hardware vendor reliably.
        if ((Convert.ToInt32(hex[..2], 16) & 0x02) != 0) return "Private / randomized MAC";
        return Vendors.TryGetValue(prefix, out var vendor) ? vendor.Trim() : "Unknown";
    }
}