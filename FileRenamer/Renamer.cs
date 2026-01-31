using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class Renamer
{
    public static List<RenamePlan> BuildPlan(string folderPath, Func<string, string> renameRule)
    {
        var plans = new List<RenamePlan>();

        // Folder only (non-recursive) + stable ordering
        var files = Directory.GetFiles(folderPath)
                             .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase);

        foreach (var oldFullPath in files)
        {
            string oldFileName = Path.GetFileName(oldFullPath);
            string newFileName = renameRule(oldFileName);

            // If rule makes no change, skip
            if (string.Equals(oldFileName, newFileName, StringComparison.OrdinalIgnoreCase))
                continue;

            // Basic invalid checks
            if (!IsValidFileName(newFileName))
                continue;

            string newFullPath = Path.Combine(folderPath, newFileName);
            plans.Add(new RenamePlan(oldFullPath, newFullPath));
        }

        return plans;
    }


    public static List<string> ValidatePlan(List<RenamePlan> plans)
    {
        var errors = new List<string>();

        // 1) Prevent collisions within the plan (two files -> same destination)
        var duplicates = plans
            .GroupBy(p => p.NewFullPath, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        foreach (var dup in duplicates)
            errors.Add($"Collision: multiple files would rename to the same target: {Path.GetFileName(dup)}");

        // 2) Prevent overwriting existing files on disk
        foreach (var plan in plans)
        {
            // Allow rename if target is literally the same file
            if (string.Equals(plan.OldFullPath, plan.NewFullPath, StringComparison.OrdinalIgnoreCase))
                continue;

            if (File.Exists(plan.NewFullPath))
                errors.Add($"Target already exists: {Path.GetFileName(plan.NewFullPath)}");
        }

        return errors;
    }

    public static void ApplyPlan(List<RenamePlan> plans)
    {
        // Safety: apply with File.Move
        foreach (var plan in plans)
        {
            File.Move(plan.OldFullPath, plan.NewFullPath);
        }
    }

    private static bool IsValidFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return false;
        if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
        return true;
    }
}
