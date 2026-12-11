using System.Text;

namespace ReadMyMsg.Core;

public enum OpenRisk { Safe, Confirm, Blocked }

public static class FileSafety
{
    private static readonly HashSet<string> Blocked = new(StringComparer.OrdinalIgnoreCase)
    {
        "", ".ade", ".adp", ".app", ".appinstaller", ".application", ".appref-ms", ".appx", ".appxbundle", ".asp", ".aspx",
        ".bas", ".bat", ".bin", ".cer", ".chm", ".cmd", ".cnt", ".com", ".cpl", ".crt", ".csh", ".der", ".diagcab", ".dll",
        ".exe", ".fxp", ".gadget", ".grp", ".hlp", ".hpj", ".hta", ".htc", ".img", ".inf", ".ins", ".iso", ".isp", ".its",
        ".jar", ".jnlp", ".js", ".jse", ".ksh", ".library-ms", ".lnk", ".mad", ".maf", ".mam", ".maq", ".mas", ".mau", ".mav",
        ".maw", ".mcf", ".mda", ".mde", ".mdt", ".mdw", ".mdz", ".msc", ".msh", ".msh1", ".msh1xml", ".msh2", ".msh2xml", ".mshxml", ".msi", ".msix", ".msixbundle", ".msp",
        ".mst", ".msu", ".ocx", ".one", ".ops", ".osd", ".pcd", ".pif", ".pl", ".plg", ".prf", ".prg", ".printerexport", ".ps1",
        ".ps1xml", ".ps2", ".ps2xml", ".psc1", ".psc2", ".psd1", ".psdm1", ".psm1", ".pst", ".py", ".pyc", ".pyo", ".pyw",
        ".pyz", ".pyzw", ".rdp", ".reg", ".scf", ".scr", ".sct", ".search-ms", ".searchconnector-ms", ".settingcontent-ms",
        ".shb", ".shs", ".sys", ".drv", ".theme", ".themepack", ".tmp", ".url", ".vb", ".vbe", ".vbp", ".vbs", ".vhd", ".vhdx", ".vsmacros",
        ".vsw", ".vsix", ".webpnp", ".website", ".ws", ".wsb", ".wsc", ".wsf", ".wsh", ".xbap", ".xll", ".xnk",
        ".command", ".dmg", ".pkg", ".mpkg", ".terminal", ".tool", ".workflow", ".action", ".scpt", ".scptd", ".applescript",
        ".webloc", ".inetloc", ".fileloc", ".kext", ".prefpane", ".dylib", ".mobileconfig",
        ".sh", ".bash", ".zsh", ".fish", ".run", ".desktop", ".appimage", ".deb", ".rpm", ".snap", ".flatpak", ".flatpakref",
        ".so", ".elf", ".out", ".rb", ".php", ".lua", ".tcl",
        ".asx", ".bgi", ".iqy", ".slk", ".appcontent-ms", ".cdxml", ".xlam", ".ppam",
        ".htm", ".html", ".shtml", ".xht", ".xhtml", ".mht", ".mhtml", ".svg", ".svgz", ".csv",
    };

    private static readonly HashSet<string> Safe = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".txt", ".log",".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tif", ".tiff", ".webp", ".heic",
        ".docx", ".xlsx", ".pptx", ".odt", ".ods", ".odp", ".rtf", ".ics", ".vcf", ".mp3", ".wav", ".mp4", ".mov",
        ".zip", ".7z", ".rar",
    };

    public static OpenRisk RiskOf(string fileName)
    {
        var ext = Path.GetExtension(CleanFileName(fileName));
        return Blocked.Contains(ext) ? OpenRisk.Blocked : Safe.Contains(ext) ? OpenRisk.Safe : OpenRisk.Confirm;
    }

    public static string CleanFileName(string? name)
    {
        name = (name ?? "").Replace('/', '\\');
        name = name[(name.LastIndexOf('\\') + 1)..];
        var sb = new StringBuilder(name.Length);
        foreach (var c in name)
        {
            if (char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format) continue;
            sb.Append(c < 32 || "<>:\"|?*".Contains(c) ? '_' : c);
        }
        name = sb.ToString().Trim().TrimEnd('.', ' ').TrimStart('.');
        if (name.Length == 0) name = "attachment";
        var stem = Path.GetFileNameWithoutExtension(name);
        var ext = Path.GetExtension(name);
        if (ext.Length > 20) { stem = name; ext = ""; }
        var device = stem.Split('.')[0].TrimEnd();
        if (System.Text.RegularExpressions.Regex.IsMatch(device, "^(CON|PRN|AUX|NUL|COM[0-9¹²³]|LPT[0-9¹²³]|CONIN\\$|CONOUT\\$)$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            stem = "_" + stem;
        if (stem.Length > 120) stem = stem[..(char.IsHighSurrogate(stem[119]) ? 119 : 120)].TrimEnd();
        return stem + ext;
    }

    public static string UniquePath(string folder, string fileName)
    {
        var clean = CleanFileName(fileName);
        var path = Path.Combine(folder, clean);
        for (var i = 2; File.Exists(path) || Directory.Exists(path); i++)
            path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(clean)} ({i}){Path.GetExtension(clean)}");
        return path;
    }

    private const string QuarantineAttribute = "com.apple.quarantine";

    public static void Write(string path, byte[] data)
    {
        File.WriteAllBytes(path, data);
        if (OperatingSystem.IsWindows()) MarkWindowsDownload(path);
        else if (OperatingSystem.IsMacOS()) MarkMacDownload(path);
    }

    private static void MarkWindowsDownload(string path)
    {
        try { File.WriteAllText(path + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n"); }
        catch (Exception e) when (e is IOException or NotSupportedException or ArgumentException or UnauthorizedAccessException)
        {
        }
    }

    private static void MarkMacDownload(string path)
    {
        var value = Encoding.UTF8.GetBytes($"0081;{DateTimeOffset.UtcNow.ToUnixTimeSeconds():x8};ReadMyMSG;");
        try { SetXattr(path, QuarantineAttribute, value, value.Length, 0, 0); }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
        }
    }

    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "setxattr")]
    private static extern int SetXattr(
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string path,
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string name,
        byte[] value, nint size, uint position, int options);
}
