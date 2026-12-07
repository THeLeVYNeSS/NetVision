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
            Has(h, "printer", "print", "zebra", "brother", "laserjet", "officejet", "epson", "canon"))
            return "Printer";

        if (Has(h, "camera", "cam-", "ipc", "hikvision", "dahua", "axis") || p.Contains(554))
            return "Camera / CCTV";

        if (Has(h, "switch", "router", "gateway", "firewall", "access-point", "accesspoint", "unifi", "ubnt", "mikrotik") ||
            v.Contains("cisco") || v.Contains("ubiquiti") || v.Contains("mikrotik") || v.Contains("fortinet") ||
            (p.Contains(23) && (p.Contains(80) || p.Contains(443))))
            return "Network device";

        if (Has(h, "nas", "synology", "qnap", "storage") || v.Contains("synology") || p.Contains(5000) || p.Contains(5001))
            return "NAS / Storage";

        if (Has(h, "iphone", "ipad", "android", "galaxy", "pixel") ||
            v.Contains("apple") || v.Contains("samsung") || v.Contains("google"))
            return "Mobile device";

        if (Has(h, "server", "srv-", "sql", "exchange", "domain-controller") || p.Contains(3389) || p.Contains(445) || p.Contains(135))
            return "Computer / Server";

        if (Has(h, "pc-", "desktop", "laptop", "notebook", "workstation") ||
            v.Contains("dell") || v.Contains("hewlett") || v == "hp" || v.Contains("lenovo") || v.Contains("intel"))
            return "Computer";

        if (p.Contains(22) || p.Contains(80) || p.Contains(443) || p.Contains(8080) || p.Contains(8443))
            return "Web / Linux device";

        if (!string.IsNullOrWhiteSpace(d.MacAddress)) return "Other network device";
        return "Unidentified";
    }

    private static bool Has(string value, params string[] terms) => terms.Any(value.Contains);
}