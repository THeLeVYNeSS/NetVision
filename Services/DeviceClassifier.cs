using NetVision.Models;

namespace NetVision.Services;

public static class DeviceClassifier
{
    public static string Classify(NetworkDevice d)
    {
        var h = d.Hostname.ToLowerInvariant();
        if (d.OpenPorts.Contains(9100) || h.Contains("printer") || h.Contains("print")) return "Printer";
        if (d.OpenPorts.Contains(3389) || h.StartsWith("pc-") || h.Contains("desktop") || h.Contains("laptop")) return "Computer";
        if (d.OpenPorts.Contains(80) || d.OpenPorts.Contains(443) || h.Contains("switch") || h.Contains("router") || h.Contains("ap-")) return "Network";
        if (d.Vendor.Contains("Apple")) return "Apple";
        return "Other";
    }
}