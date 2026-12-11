using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ReadMyMsg.Core.Localization;

namespace ReadMyMsg;

public partial class App : Application
{
    private readonly List<string> _incoming = [];
    private DispatcherTimer? _incomingTimer;
    private IClassicDesktopStyleApplicationLifetime? _desktop;
    private bool _exiting;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    private void ApplyLanguageFonts()
    {
        const string key = "ContentControlThemeFontFamily";
        if (LanguageFonts.For(L.Language) is { } fonts) Resources[key] = new FontFamily(fonts + ", $Default");
        else Resources.Remove(key);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        L.SetLanguage(Settings.Current.Language ?? L.SystemLanguage());
        ApplyLanguageFonts();
        L.Changed += ApplyLanguageFonts;
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _desktop = desktop;
            desktop.ShutdownMode = ShutdownMode.OnLastWindowClose;
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                e.Handled = true;
                if (ActiveWindow() is { } w) _ = Dialogs.WarnAsync(w, e.Exception.Message);
            };
            TempFiles.CleanOld();
            desktop.ShutdownRequested += (_, _) => _exiting = true;
            desktop.Exit += (_, _) =>
            {
                _exiting = true;
                TempFiles.Clean();
            };
            var window = new MainWindow();
            desktop.MainWindow = window;
            var args = Program.FullPaths(desktop.Args ?? []);
            if (args.Length > 0) window.Opened += async (_, _) => await window.OpenPathsAsync(args);
            SingleInstance.Listen(paths => Dispatcher.UIThread.InvokeAsync(() => Receive(paths, fromOtherProcess: true)).GetTask());
            if (TryGetFeature(typeof(IActivatableLifetime)) is IActivatableLifetime activatable)
                activatable.Activated += (_, e) =>
                {
                    if (e is FileActivatedEventArgs files)
                        Receive(files.Files.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray(), fromOtherProcess: false);
                };
#if DEBUG
            if (Environment.GetEnvironmentVariable("READMYMSG_LANG") is { Length: > 0 } lang) L.SetLanguage(lang);
            if (Environment.GetEnvironmentVariable("READMYMSG_SEARCH") is { Length: > 0 } search)
                window.Opened += async (_, _) =>
                {
                    await Task.Delay(3000);
                    window.FindControl<TextBox>("Search")!.Text = search;
                };
            if (Environment.GetEnvironmentVariable("READMYMSG_SNAPSHOT") is { Length: > 0 } snapshot)
                window.Opened += async (_, _) =>
                {
                    await Task.Delay(6000);
                    var size = new PixelSize((int)window.Bounds.Width, (int)window.Bounds.Height);
                    using (var bitmap = new Avalonia.Media.Imaging.RenderTargetBitmap(size))
                    {
                        bitmap.Render(window);
                        bitmap.Save(snapshot, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                    }
                    desktop.Shutdown();
                };
#endif
        }
        base.OnFrameworkInitializationCompleted();
    }

    private bool Receive(string[] paths, bool fromOtherProcess)
    {
        if (_exiting || _desktop == null || fromOtherProcess && _desktop.Windows.Count == 0) return false;
        _incoming.AddRange(paths);
        if (_incomingTimer == null)
        {
            _incomingTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _incomingTimer.Tick += async (_, _) =>
            {
                _incomingTimer.Stop();
                string[] batch = [.. _incoming.Distinct(StringComparer.Ordinal)];
                _incoming.Clear();
                await OpenReceivedAsync(batch);
            };
        }
        _incomingTimer.Stop();
        _incomingTimer.Start();
        return true;
    }

    private async Task OpenReceivedAsync(string[] paths)
    {
        if (_desktop == null || _exiting) return;
        var target = _desktop.Windows.OfType<MainWindow>().FirstOrDefault(w => w.IsEmpty);
        if (target == null)
        {
            var last = ActiveWindow();
            target = new MainWindow();
            if (last != null)
            {
                target.WindowStartupLocation = WindowStartupLocation.Manual;
                target.Position = new PixelPoint(last.Position.X + 40, last.Position.Y + 40);
            }
            target.Show();
        }
        if (target.WindowState == WindowState.Minimized) target.WindowState = WindowState.Normal;
        target.Activate();
        if (paths.Length > 0) await target.OpenPathsAsync(paths);
    }

    private Window? ActiveWindow() =>
        _desktop?.Windows.FirstOrDefault(w => w.IsActive) ?? _desktop?.Windows.LastOrDefault() ?? _desktop?.MainWindow;
}
