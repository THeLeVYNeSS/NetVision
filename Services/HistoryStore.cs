using System.Text.Json;
using NetVision.Models;

namespace NetVision.Services;

public sealed class HistoryStore
{
    private readonly string _folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetVision");
    private string HistoryPath => Path.Combine(_folder, "history.json");
    private string TargetPath => Path.Combine(_folder, "last-target.txt");

    public List<NetworkDevice> Load()
    {
        try { return JsonSerializer.Deserialize<List<NetworkDevice>>(File.ReadAllText(HistoryPath)) ?? []; }
        catch { return []; }
    }

    public void Save(IEnumerable<NetworkDevice> devices)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(HistoryPath, JsonSerializer.Serialize(devices, new JsonSerializerOptions { WriteIndented = true }));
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
}