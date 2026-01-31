using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

internal class Program
{
    private static void Main()
    {
        Console.WriteLine("=== File Renamer (V1) ===");
        Console.WriteLine("Renames files in ONE folder (non-recursive).");
        Console.WriteLine("Tip: test on a copy folder first.\n");

        string targetFolderPath = ReadExistingFolderPath();

        while (true)
        {
            PrintMenu();

            Console.Write("Select (1-6): ");
            string? selection = Console.ReadLine();

            switch (selection)
            {
                case "1":
                case "2":
                case "3":
                case "4":
                    RunRenameFlow(targetFolderPath, selection);
                    break;

                case "5":
                    RunUndoFlow(targetFolderPath);
                    break;

                case "6":
                    return;

                default:
                    Console.WriteLine("Invalid selection. Choose a number from 1 to 6.");
                    break;
            }
        }
    }

    // ----------------------------
    // Menu + High-level flows
    // ----------------------------

    private static void PrintMenu()
    {
        Console.WriteLine("\nChoose a mode:");
        Console.WriteLine("1) Add Prefix");
        Console.WriteLine("2) Add Suffix");
        Console.WriteLine("3) Replace Text");
        Console.WriteLine("4) Numbering (001_name)");
        Console.WriteLine("5) Undo last rename");
        Console.WriteLine("6) Exit");
    }

    private static void RunRenameFlow(string targetFolderPath, string mode)
    {
        // Create a rename rule based on the chosen mode (prefix/suffix/replace/numbering).
        if (!TryCreateRenameRule(mode, out Func<string, string>? renameRule))
        {
            Console.WriteLine("Could not create a rename rule. Try again.");
            return;
        }

        // Build a plan (list of old path -> new path), then validate before applying.
        List<RenamePlan> plan = Renamer.BuildPlan(targetFolderPath, renameRule!);

        if (plan.Count == 0)
        {
            Console.WriteLine("\nNothing to rename (no files, or rule caused no changes).");
            return;
        }

        PrintPreview(plan);

        List<string> errors = Renamer.ValidatePlan(plan);
        if (errors.Count > 0)
        {
            PrintErrors("Safety check failed", errors);
            return;
        }

        if (!ConfirmYes("\nType YES to apply these changes: "))
        {
            Console.WriteLine("Cancelled.");
            return;
        }

        try
        {
            Renamer.ApplyPlan(plan);

            // Save undo log AFTER successful rename
            string logPath = UndoLog.Save(targetFolderPath, plan);

            Console.WriteLine("Done! Files renamed successfully.");
            Console.WriteLine($"Undo log saved: {logPath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error while renaming: {ex.Message}");
        }
    }

    private static void RunUndoFlow(string targetFolderPath)
    {
        string? logPath = UndoLog.GetMostRecentLogPath(targetFolderPath);

        if (logPath == null)
        {
            Console.WriteLine("No undo logs found for this folder.");
            return;
        }

        List<RenamePlan> originalPlans = UndoLog.Load(logPath);

        if (originalPlans.Count == 0)
        {
            Console.WriteLine("Undo log was empty.");
            return;
        }

        // Reverse: New -> Old
        List<RenamePlan> undoPlans = originalPlans
            .Select(p => new RenamePlan(p.NewFullPath, p.OldFullPath))
            .ToList();

        Console.WriteLine($"\n--- Undo Preview ---");
        Console.WriteLine($"Log: {logPath}\n");
        foreach (var plan in undoPlans)
        {
            Console.WriteLine($"{plan.OldName}  ->  {plan.NewName}");
        }

        List<string> errors = Renamer.ValidatePlan(undoPlans);
        if (errors.Count > 0)
        {
            PrintErrors("Undo safety check failed", errors);
            return;
        }

        if (!ConfirmYes("\nType YES to undo these changes: "))
        {
            Console.WriteLine("Cancelled.");
            return;
        }

        try
        {
            Renamer.ApplyPlan(undoPlans);
            Console.WriteLine("Undo complete.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error while undoing: {ex.Message}");
        }
    }

    // ----------------------------
    // Rule creation
    // ----------------------------

    private static bool TryCreateRenameRule(string mode, out Func<string, string>? renameRule)
    {
        renameRule = null;

        switch (mode)
        {
            case "1":
                {
                    Console.Write("Prefix to add: ");
                    string prefix = Console.ReadLine() ?? string.Empty;

                    renameRule = fileName => Rules.AddPrefix(fileName, prefix);
                    return true;
                }

            case "2":
                {
                    Console.Write("Suffix to add: ");
                    string suffix = Console.ReadLine() ?? string.Empty;

                    renameRule = fileName => Rules.AddSuffix(fileName, suffix);
                    return true;
                }

            case "3":
                {
                    Console.Write("Text to find: ");
                    string find = Console.ReadLine() ?? string.Empty;

                    Console.Write("Replace with: ");
                    string replace = Console.ReadLine() ?? string.Empty;

                    renameRule = fileName => Rules.ReplaceText(fileName, find, replace);
                    return true;
                }

            case "4":
                {
                    int startNumber = ReadPositiveInt("Start number (default 1): ", defaultValue: 1);
                    int padding = ReadPositiveInt("Padding (default 3 for 001): ", defaultValue: 3);

                    Console.Write("Separator (default '_'): ");
                    string? separator = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(separator))
                        separator = "_";

                    // Counter captured by the lambda, incremented once per file in BuildPlan's sorted order.
                    int counter = startNumber - 1;

                    renameRule = fileName =>
                    {
                        counter++;
                        return Rules.AddNumberPrefix(fileName, counter, padding, separator!);
                    };

                    return true;
                }

            default:
                return false;
        }
    }

    // ----------------------------
    // Console helpers
    // ----------------------------

    private static string ReadExistingFolderPath()
    {
        while (true)
        {
            Console.Write("Enter folder path: ");
            string? path = Console.ReadLine();

            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
                return path;

            Console.WriteLine("Folder not found. Try again.");
        }
    }

    private static int ReadPositiveInt(string prompt, int defaultValue)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
                return defaultValue;

            if (int.TryParse(input, out int value) && value > 0)
                return value;

            Console.WriteLine("Please enter a positive number.");
        }
    }

    private static bool ConfirmYes(string prompt)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();
        return string.Equals(input, "YES", StringComparison.OrdinalIgnoreCase);
    }

    private static void PrintPreview(List<RenamePlan> plan)
    {
        Console.WriteLine("\n--- Preview ---");
        foreach (var p in plan)
        {
            Console.WriteLine($"{p.OldName}  ->  {p.NewName}");
        }
    }

    private static void PrintErrors(string title, List<string> errors)
    {
        Console.WriteLine($"\n--- {title} ---");
        foreach (string error in errors)
        {
            Console.WriteLine($"- {error}");
        }
    }
}
