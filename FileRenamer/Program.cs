using System;
using System.Collections.Generic;
using System.IO;

class Program
{
    static void Main()
    {
        Console.WriteLine("=== File Renamer (V1) ===");
        Console.WriteLine("Renames files in ONE folder (non-recursive).");
        Console.WriteLine("Tip: test on a copy folder first.\n");

        string folderPath = ReadFolderPath();

        while (true)
        {
            Console.WriteLine("\nChoose a rename mode:");
            Console.WriteLine("1) Add Prefix");
            Console.WriteLine("2) Add Suffix");
            Console.WriteLine("3) Replace Text");
            Console.WriteLine("4) Exit");

            Console.Write("Select (1-4): ");
            string? choice = Console.ReadLine();

            if (choice == "4") return;

            Func<string, string>? rule = BuildRule(choice);
            if (rule == null)
            {
                Console.WriteLine("Invalid selection.");
                continue;
            }

            List<RenamePlan> plan = Renamer.BuildPlan(folderPath, rule);

            if (plan.Count == 0)
            {
                Console.WriteLine("\nNothing to rename (rule made no changes, or folder has no files).");
                continue;
            }

            Console.WriteLine("\n--- Preview ---");
            foreach (var p in plan)
                Console.WriteLine($"{p.OldName}  ->  {p.NewName}");

            var errors = Renamer.ValidatePlan(plan);
            if (errors.Count > 0)
            {
                Console.WriteLine("\n--- Safety check failed ---");
                foreach (var err in errors)
                    Console.WriteLine($"- {err}");
                Console.WriteLine("Fix the rule/folder and try again.");
                continue;
            }

            Console.Write("\nType YES to apply these changes: ");
            string? confirm = Console.ReadLine();

            if (!string.Equals(confirm, "YES", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Cancelled.");
                continue;
            }

            try
            {
                Renamer.ApplyPlan(plan);
                Console.WriteLine("Done! Files renamed successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error while renaming: {ex.Message}");
            }
        }
    }

    static string ReadFolderPath()
    {
        while (true)
        {
            Console.Write("Enter folder path: ");
            string? folderPath = Console.ReadLine();

            if (!string.IsNullOrWhiteSpace(folderPath) && Directory.Exists(folderPath))
                return folderPath;

            Console.WriteLine("Folder not found. Try again.");
        }
    }

    static Func<string, string>? BuildRule(string? choice)
    {
        if (choice == "1")
        {
            Console.Write("Prefix to add: ");
            string prefix = Console.ReadLine() ?? "";
            return fileName => Rules.AddPrefix(fileName, prefix);
        }

        if (choice == "2")
        {
            Console.Write("Suffix to add: ");
            string suffix = Console.ReadLine() ?? "";
            return fileName => Rules.AddSuffix(fileName, suffix);
        }

        if (choice == "3")
        {
            Console.Write("Text to find: ");
            string find = Console.ReadLine() ?? "";
            Console.Write("Replace with: ");
            string replace = Console.ReadLine() ?? "";
            return fileName => Rules.ReplaceText(fileName, find, replace);
        }

        return null;
    }
}
