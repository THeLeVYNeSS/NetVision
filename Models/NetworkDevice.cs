namespace NetVision.Models;

public sealed class NetworkDevice
{
    public string IpAddress { get; set; } = "";
    public string Hostname { get; set; } = "";
    public string MacAddress { get; set; } = "";
    public string Vendor { get; set; } = "Unknown";
    public string DeviceType { get; set; } = "Other";
    public bool IsOnline { get; set; }
    public long? PingMs { get; set; }
    public List<int> OpenPorts { get; set; } = [];
    public DateTime LastSeen { get; set; } = DateTime.Now;
    public string Notes { get; set; } = "";
    public string Status => IsOnline ? "Online" : "Offline";
    public string PortsText => OpenPorts.Count == 0 ? "—" : string.Join(", ", OpenPorts);
}