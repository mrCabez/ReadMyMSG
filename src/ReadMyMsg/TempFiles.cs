using ReadMyMsg.Core;

namespace ReadMyMsg;

internal static class TempFiles
{
    private const string Prefix = "ReadMyMSG-";
    private static readonly Lazy<string> Session = new(() => Directory.CreateTempSubdirectory(Prefix).FullName);

    public static string Create(string fileName, byte[] data)
    {
        var path = Path.Combine(NewFolder(), FileSafety.CleanFileName(fileName));
        FileSafety.Write(path, data);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        return path;
    }

    public static string CreatePage(string html)
    {
        var path = Path.Combine(NewFolder(), "message.html");
        File.WriteAllText(path, html, new System.Text.UTF8Encoding(false));
        return path;
    }

    private static string NewFolder() => Directory.CreateDirectory(Path.Combine(Session.Value, Guid.NewGuid().ToString("N"))).FullName;

    public static void Clean()
    {
        if (Session.IsValueCreated) Delete(new DirectoryInfo(Session.Value));
    }

    public static void CleanOld()
    {
        try
        {
            var limit = DateTime.UtcNow.AddDays(-2);
            foreach (var dir in new DirectoryInfo(Path.GetTempPath()).EnumerateDirectories(Prefix + "*"))
                if (dir.LinkTarget == null && dir.LastWriteTimeUtc < limit) Delete(dir);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private static void Delete(DirectoryInfo dir)
    {
        List<FileSystemInfo> entries;
        try { entries = [.. dir.EnumerateFileSystemInfos()]; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return; }
        foreach (var entry in entries)
        {
            try
            {
                var isLink = entry.LinkTarget != null;
                if (!isLink && entry is DirectoryInfo sub)
                {
                    Delete(sub);
                    continue;
                }
                if (!isLink) entry.Attributes = FileAttributes.Normal;
                entry.Delete();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        try { dir.Delete(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
