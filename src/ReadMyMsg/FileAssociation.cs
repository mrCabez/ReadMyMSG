using System.Runtime.Versioning;
using Microsoft.Win32;
using ReadMyMsg.Core.Localization;

namespace ReadMyMsg;

internal static class FileAssociation
{
    public static bool IsSupported => OperatingSystem.IsWindows() || OperatingSystem.IsLinux();

    public static bool IsRegistered =>
        OperatingSystem.IsWindows() ? Windows.IsRegistered : OperatingSystem.IsLinux() && Linux.IsRegistered;

    public static void Register()
    {
        if (OperatingSystem.IsWindows()) Windows.Register();
        else if (OperatingSystem.IsLinux()) Linux.Register();
    }

    public static void Unregister()
    {
        if (OperatingSystem.IsWindows()) Windows.Unregister();
        else if (OperatingSystem.IsLinux()) Linux.Unregister();
    }

    private static string ExecutablePath =>
        Environment.GetEnvironmentVariable("APPIMAGE") is { Length: > 0 } appImage ? appImage : Environment.ProcessPath ?? "";

    [SupportedOSPlatform("windows")]
    private static class Windows
    {
        private const string ProgId = "ReadMyMSG.Message";
        private static readonly string[] Extensions = [".msg", ".eml"];
        private static string Command => $"\"{ExecutablePath}\" \"%1\"";

        public static bool IsRegistered
        {
            get
            {
                using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ProgId}\shell\open\command");
                return key?.GetValue("") is string s && s == Command;
            }
        }

        public static void Register()
        {
            using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}"))
            {
                key.SetValue("", L.T("E-mail message"));
                using var app = key.CreateSubKey("Application");
                app.SetValue("ApplicationName", "ReadMyMSG");
                using var cmd = key.CreateSubKey(@"shell\open\command");
                cmd.SetValue("", Command);
            }
            foreach (var ext in Extensions)
            {
                using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ext}\OpenWithProgids");
                key.SetValue(ProgId, "");
            }
            Notify();
        }

        public static void Unregister()
        {
            Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{ProgId}", false);
            foreach (var ext in Extensions)
            {
                using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ext}\OpenWithProgids", true);
                key?.DeleteValue(ProgId, false);
            }
            Notify();
        }

        private static void Notify() => SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);

        [System.Runtime.InteropServices.DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int eventId, int flags, IntPtr a, IntPtr b);
    }

    private static class Linux
    {
        private static string Folder =>
            Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data
                ? data
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share"), "applications");

        private static string DesktopFile => Path.Combine(Folder, "readmymsg.desktop");

        private static string ExecLine
        {
            get
            {
                var path = ExecutablePath;
                if (path.Length == 0 || path.Any(char.IsControl)) throw new IOException("The program path cannot be used in a desktop entry.");
                var quoted = new System.Text.StringBuilder();
                foreach (var c in path)
                {
                    if (c is '"' or '`' or '$' or '\\') quoted.Append('\\');
                    quoted.Append(c);
                }
                return $"Exec=\"{quoted.Replace("%", "%%").Replace("\\", "\\\\")}\" %F";
            }
        }

        public static bool IsRegistered => File.Exists(DesktopFile) && File.ReadAllLines(DesktopFile).Contains(ExecLine);

        public static void Register()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(DesktopFile, string.Join("\n",
                "[Desktop Entry]",
                "Type=Application",
                "Name=ReadMyMSG",
                "Comment=" + L.T("Read saved e-mail messages (.msg and .eml)").ReplaceLineEndings(" "),
                ExecLine,
                "Terminal=false",
                "NoDisplay=false",
                "Categories=Office;Email;Viewer;",
                "MimeType=application/vnd.ms-outlook;message/rfc822;",
                "") );
            RefreshDatabase();
        }

        public static void Unregister()
        {
            if (File.Exists(DesktopFile)) File.Delete(DesktopFile);
            RefreshDatabase();
        }

        private static void RefreshDatabase()
        {
            try
            {
                using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("update-desktop-database", $"\"{Folder}\"")
                {
                    UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true,
                });
                p?.WaitForExit(5000);
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
        }
    }
}
