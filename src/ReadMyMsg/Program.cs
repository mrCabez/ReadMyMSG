using Avalonia;

namespace ReadMyMsg;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (!SingleInstance.TryBecomePrimary(out var otherIsRunning) && otherIsRunning
            && SingleInstance.ForwardAsync(FullPaths(args)).GetAwaiter().GetResult())
            return;
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();

    public static string[] FullPaths(IEnumerable<string> args)
    {
        var paths = new List<string>();
        foreach (var arg in args)
        {
            try { paths.Add(Path.GetFullPath(arg)); }
            catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { }
        }
        return [.. paths];
    }
}
