namespace NetVision.Models;

public sealed class NetworkDevice
{
    public string IpAddress { get; set; } = "";
    public string Hostname { get; set; } = "";
    public string MacAddress { get; set; } = "";
    public string Vendor { get; set; } = "Unknown";
    public string DeviceType { get; set; } = "Unknown";
    public string Alias { get; set; } = "";
    public string Location { get; set; } = "";
    public string Category { get; set; } = "";
    public bool IsOnline { get; set; }
    public long? PingMs { get; set; }
    public List<int> OpenPorts { get; set; } = [];
    public DateTime FirstSeen { get; set; } = DateTime.MinValue;
    public DateTime LastSeen { get; set; } = DateTime.Now;
    public string Notes { get; set; } = "";
    public string DisplayName => string.IsNullOrWhiteSpace(Alias) ? Hostname : Alias;
    public string Status => IsOnline ? "Online" : "Offline";
    public string PortsText => OpenPorts.Count == 0 ? "—" : string.Join(", ", OpenPorts);
}

public sealed class DeviceHistoryEntry
{
    public string Identity { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public string Event { get; set; } = "";
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string Details { get; set; } = "";
}