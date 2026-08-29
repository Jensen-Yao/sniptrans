using System.Collections.ObjectModel;
using System.Text.Json;
using SnipTrans.Models;

namespace SnipTrans.Services;

public sealed class HistoryService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public ObservableCollection<CaptureHistoryItem> Load()
    {
        AppPaths.EnsureCreated();
        if (!File.Exists(AppPaths.HistoryFile))
        {
            return [];
        }

        try
        {
            var items = JsonSerializer.Deserialize<List<CaptureHistoryItem>>(
                File.ReadAllText(AppPaths.HistoryFile), JsonOptions) ?? [];
            return new ObservableCollection<CaptureHistoryItem>(items.OrderByDescending(item => item.CreatedAt));
        }
        catch
        {
            return [];
        }
    }

    public void Save(IEnumerable<CaptureHistoryItem> history, int limit)
    {
        AppPaths.EnsureCreated();
        var items = history.OrderByDescending(item => item.CreatedAt).Take(Math.Max(10, limit)).ToList();
        File.WriteAllText(AppPaths.HistoryFile, JsonSerializer.Serialize(items, JsonOptions));
    }

    public static string SaveCapture(byte[] data, string suffix)
    {
        AppPaths.EnsureCreated();
        var name = $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{suffix}.png";
        var path = Path.Combine(AppPaths.CaptureDirectory, name);
        File.WriteAllBytes(path, data);
        return path;
    }
}
