using System;
using System.IO;

public static class Rules
{
    // Keeps file extension unchanged.
    public static string AddPrefix(string fileName, string prefix)
    {
        string nameOnly = Path.GetFileNameWithoutExtension(fileName);
        string ext = Path.GetExtension(fileName);
        return $"{prefix}{nameOnly}{ext}";
    }

    public static string AddSuffix(string fileName, string suffix)
    {
        string nameOnly = Path.GetFileNameWithoutExtension(fileName);
        string ext = Path.GetExtension(fileName);
        return $"{nameOnly}{suffix}{ext}";
    }

    public static string ReplaceText(string fileName, string find, string replace)
    {
        string nameOnly = Path.GetFileNameWithoutExtension(fileName);
        string ext = Path.GetExtension(fileName);

        // Replace in the name only (not extension)
        string updated = nameOnly.Replace(find, replace, StringComparison.OrdinalIgnoreCase);
        return $"{updated}{ext}";
    }
}
