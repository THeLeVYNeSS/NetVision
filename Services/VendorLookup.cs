namespace NetVision.Services;

public static class VendorLookup
{
    // Offline starter OUI database. It is intentionally conservative:
    // unknown prefixes are not guessed.
    private static readonly Dictionary<string, string> Vendors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["001A2B"]="Ayecom", ["001B63"]="Apple", ["001CB3"]="Apple",
        ["3C5AB4"]="Google", ["F4F5D8"]="Google", ["001A11"]="Google",
        ["001B21"]="Intel", ["3C970E"]="Intel", ["001E67"]="Intel",
        ["001EC9"]="Dell", ["F8BC12"]="Dell", ["B8CA3A"]="Dell",
        ["0017A4"]="HP", ["3CD92B"]="HP", ["001F29"]="HP",
        ["001BFC"]="Cisco", ["00260B"]="Cisco", ["001E49"]="Cisco",
        ["000C29"]="VMware", ["005056"]="VMware",
        ["00155D"]="Microsoft Hyper-V", ["001DD8"]="D-Link",
        ["001F33"]="Netgear", ["C40415"]="Ubiquiti", ["24A43C"]="Ubiquiti",
        ["001D7E"]="TP-Link", ["50C7BF"]="TP-Link",
        ["00089B"]="Synology", ["001132"]="Synology", ["00044B"]="NVIDIA",
        ["001632"]="Samsung"
    };

    public static string Lookup(string mac)
    {
        if (string.IsNullOrWhiteSpace(mac)) return "Unknown (no MAC)";
        var hex = new string(mac.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
        if (hex.Length < 6) return "Unknown";
        if ((Convert.ToInt32(hex[..2], 16) & 0x02) != 0) return "Private / randomized MAC";
        return Vendors.TryGetValue(hex[..6], out var vendor) ? vendor : "Unknown";
    }
}