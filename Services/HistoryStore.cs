using System.Text.Json;
using NetVision.Models;

namespace NetVision.Services;

public sealed class HistoryStore
{
    private readonly string _folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetVision");
    private string HistoryPath => Path.Combine(_folder, "history.json");
    private string TargetPath => Path.Combine(_folder, "last-target.txt");
    private string MetadataPath => Path.Combine(_folder, "device-metadata.json");
    private string EventsPath => Path.Combine(_folder, "device-events.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public List<NetworkDevice> Load()
    {
        try { return JsonSerializer.Deserialize<List<NetworkDevice>>(File.ReadAllText(HistoryPath)) ?? []; }
        catch { return []; }
    }

    public void Save(IEnumerable<NetworkDevice> devices)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(HistoryPath, JsonSerializer.Serialize(devices, JsonOptions));
    }

    public string LoadLastTarget()
    {
        try { return File.Exists(TargetPath) ? File.ReadAllText(TargetPath).Trim() : ""; }
        catch { return ""; }
    }

    public void SaveLastTarget(string target)
    {
        if (string.IsNullOrWhiteSpace(target)) return;
        Directory.CreateDirectory(_folder);
        File.WriteAllText(TargetPath, target.Trim());
    }

    private Dictionary<string, NetworkDevice> LoadMetadata()
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, NetworkDevice>>(File.ReadAllText(MetadataPath)) ?? new(); }
        catch { return new(); }
    }

    private static string Identity(NetworkDevice d) =>
        !string.IsNullOrWhiteSpace(d.MacAddress)
            ? "mac:" + new string(d.MacAddress.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant()
            : "ip:" + d.IpAddress;

    public List<NetworkDevice> ApplyMetadata(IEnumerable<NetworkDevice> devices)
    {
        var metadata = LoadMetadata();
        var result = devices.ToList();
        foreach (var d in result)
        {
            if (!metadata.TryGetValue(Identity(d), out var saved)) continue;
            d.Alias = saved.Alias;
            d.Location = saved.Location;
            d.Category = saved.Category;
            d.Notes = saved.Notes;
            d.FirstSeen = saved.FirstSeen == default ? d.LastSeen : saved.FirstSeen;
        }
        return result;
    }

    public void SaveDeviceMetadata(NetworkDevice device)
    {
        Directory.CreateDirectory(_folder);
        var metadata = LoadMetadata();
        metadata[Identity(device)] = new NetworkDevice
        {
            IpAddress = device.IpAddress, MacAddress = device.MacAddress,
            Alias = device.Alias, Location = device.Location, Category = device.Category,
            Notes = device.Notes, FirstSeen = device.FirstSeen
        };
        File.WriteAllText(MetadataPath, JsonSerializer.Serialize(metadata, JsonOptions));
    }

    public List<DeviceHistoryEntry> LoadDeviceHistory(NetworkDevice device)
    {
        try
        {
            var all = JsonSerializer.Deserialize<List<DeviceHistoryEntry>>(File.ReadAllText(EventsPath)) ?? [];
            var id = Identity(device);
            return all.Where(e => e.Identity == id || e.IpAddress == device.IpAddress)
                      .OrderByDescending(e => e.Timestamp).ToList();
        }
        catch { return []; }
    }

    public void RecordScan(IEnumerable<NetworkDevice> devices)
    {
        Directory.CreateDirectory(_folder);
        List<DeviceHistoryEntry> events;
        try { events = JsonSerializer.Deserialize<List<DeviceHistoryEntry>>(File.ReadAllText(EventsPath)) ?? []; }
        catch { events = []; }

        var previous = Load();
        var previousById = previous.GroupBy(Identity, StringComparer.OrdinalIgnoreCase)
                                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var current = devices.ToList();
        var currentIds = current.Select(Identity).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var latestEventById = events.GroupBy(e => e.Identity, StringComparer.OrdinalIgnoreCase)
                                    .ToDictionary(g => g.Key, g => g.OrderByDescending(e => e.Timestamp).First(), StringComparer.OrdinalIgnoreCase);

        foreach (var d in current)
        {
            var id = Identity(d);
            if (!previousById.TryGetValue(id, out var old))
                events.Add(new DeviceHistoryEntry { Identity = id, IpAddress = d.IpAddress, Event = "Discovered", Timestamp = DateTime.Now, Details = "Device appeared in scan results." });
            else if (!string.Equals(old.IpAddress, d.IpAddress, StringComparison.OrdinalIgnoreCase))
                events.Add(new DeviceHistoryEntry { Identity = id, IpAddress = d.IpAddress, Event = "IP changed", Timestamp = DateTime.Now, Details = $"Previous IP: {old.IpAddress}" });

            if (d.FirstSeen == default)
                d.FirstSeen = previousById.TryGetValue(id, out var first) ? first.FirstSeen : DateTime.Now;
        }

        foreach (var old in previous)
        {
            var id = Identity(old);
            if (currentIds.Contains(id)) continue;
            if (!latestEventById.TryGetValue(id, out var last) || last.Event != "Not seen")
                events.Add(new DeviceHistoryEntry { Identity = id, IpAddress = old.IpAddress, Event = "Not seen", Timestamp = DateTime.Now, Details = "Device was absent from the latest completed scan." });
        }

        events.AddRange(current.Select(d => new DeviceHistoryEntry
        {
            Identity = Identity(d), IpAddress = d.IpAddress, Event = "Seen",
            Timestamp = DateTime.Now, Details = $"Online; {d.Vendor}; {d.DeviceType}"
        }));
        if (events.Count > 5000) events = events.OrderByDescending(e => e.Timestamp).Take(5000).ToList();
        File.WriteAllText(EventsPath, JsonSerializer.Serialize(events, JsonOptions));
    }
}