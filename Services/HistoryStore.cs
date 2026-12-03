using System.Text.Json;
using NetVision.Models;

namespace NetVision.Services;

public sealed class HistoryStore
{
    private readonly string _path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetVision", "history.json");
    public List<NetworkDevice> Load()
    {
        try { return JsonSerializer.Deserialize<List<NetworkDevice>>(File.ReadAllText(_path)) ?? []; }
        catch { return []; }
    }
    public void Save(IEnumerable<NetworkDevice> devices)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(devices, new JsonSerializerOptions { WriteIndented = true }));
    }
}