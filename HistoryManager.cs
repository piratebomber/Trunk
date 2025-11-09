using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace trunk;

public static class HistoryManager
{
    private static readonly string HistoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "trunk", "history.json");

    public static IEnumerable<string> Load()
    {
        try
        {
            if (!File.Exists(HistoryPath)) return Enumerable.Empty<string>();
            var json = File.ReadAllText(HistoryPath);
            var list = JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            return list;
        }
        catch
        {
            return Enumerable.Empty<string>();
        }
    }

    public static void Save(List<string> items)
    {
        try
        {
            var dir = Path.GetDirectoryName(HistoryPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(items, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(HistoryPath, json);
        }
        catch
        {
            // ignore
        }
    }
}
