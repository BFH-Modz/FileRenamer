using System;

public record RenamePlan(string OldFullPath, string NewFullPath)
{
    public string OldName => System.IO.Path.GetFileName(OldFullPath);
    public string NewName => System.IO.Path.GetFileName(NewFullPath);
}
