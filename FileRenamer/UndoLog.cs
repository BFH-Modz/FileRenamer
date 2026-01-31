using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

public static class UndoLog
{
    public static string GetLogFolder(string targetFolder)
    {
        string logFolder = Path.Combine(targetFolder, ".renamer_logs");
        Directory.CreateDirectory(logFolder);
        return logFolder;
    }

    public static string Save(string targetFolder, List<RenamePlan> plans)
    {
        string logFolder = GetLogFolder(targetFolder);

        string fileName = $"rename_{DateTime.UtcNow:yyyy-MM-dd_HHmmss}.json";
        string path = Path.Combine(logFolder, fileName);

        var options = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(path, JsonSerializer.Serialize(plans, options));

        return path;
    }

    public static string? GetMostRecentLogPath(string targetFolder)
    {
        string logFolder = GetLogFolder(targetFolder);

        var newest = Directory.GetFiles(logFolder, "rename_*.json")
                              .OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase)
                              .FirstOrDefault();

        return newest;
    }

    public static List<RenamePlan> Load(string logPath)
    {
        string json = File.ReadAllText(logPath);
        return JsonSerializer.Deserialize<List<RenamePlan>>(json) ?? new List<RenamePlan>();
    }
}
