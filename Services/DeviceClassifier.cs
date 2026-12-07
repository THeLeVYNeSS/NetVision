using NetVision.Models;

namespace NetVision.Services;

public static class DeviceClassifier
{
    public static string Classify(NetworkDevice d)
    {
        var h = (d.Hostname + " " + d.Alias).ToLowerInvariant();
        var v = d.Vendor.ToLowerInvariant();
        var p = d.OpenPorts;

        if (p.Contains(9100) || p.Contains(515) || p.Contains(631) ||
            Has(h, "printer", "print", "zebra", "zdesigner", "brother", "laserjet", "officejet", "epson", "canon", "xerox"))
            return "Printer";

        if (Has(h, "camera", "cam-", "ipc", "hikvision", "dahua", "axis") ||
            v.Contains("hikvision") || v.Contains("dahua") || v.Contains("axis") || p.Contains(554))
            return "Camera / CCTV";

        if (Has(h, "switch", "router", "gateway", "firewall", "access-point", "accesspoint", "unifi", "ubnt", "mikrotik") ||
            Has(v, "cisco", "ubiquiti", "mikrotik", "fortinet", "tp-link", "netgear", "d-link", "zyxel", "juniper") ||
            (p.Contains(23) && (p.Contains(80) || p.Contains(443))))
            return "Network device";

        if (Has(h, "nas", "synology", "qnap", "storage") || v.Contains("synology") || v.Contains("qnap") ||
            p.Contains(5000) || p.Contains(5001))
            return "NAS / Storage";

        if (Has(h, "iphone", "ipad", "android", "galaxy", "pixel") ||
            Has(v, "apple", "samsung", "google"))
            return "Mobile / Apple device";

        if (Has(h, "server", "srv-", "sql", "exchange", "domain-controller") ||
            (p.Contains(3389) && p.Contains(445)))
            return "Server";

        if (Has(h, "pc-", "desktop", "laptop", "notebook", "workstation") ||
            Has(v, "dell", "hewlett", "lenovo", "intel", "hp inc"))
            return "Computer";

        if (p.Contains(3389) || p.Contains(445) || p.Contains(135))
            return "Windows computer";

        if (p.Contains(22) || p.Contains(80) || p.Contains(443) || p.Contains(8080) || p.Contains(8443))
            return "Web / Linux device";

        if (!string.IsNullOrWhiteSpace(d.MacAddress)) return "Other network device";
        return "Unidentified";
    }

    private static bool Has(string value, params string[] terms) =>
        terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
}