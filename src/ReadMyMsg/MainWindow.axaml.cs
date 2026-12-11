using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO.Enumeration;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ReadMyMsg.Core;
using ReadMyMsg.Core.Localization;

namespace ReadMyMsg;

public partial class MainWindow : Window
{
    private const string AppName = "ReadMyMSG";

    private const int MaxInlinePageBytes = 1_500_000;

    private readonly List<MailItem> _all = [];
    private readonly ObservableCollection<MailItem> _shown = [];
    private string[] _words = [];
    private CancellationTokenSource? _scan;
    private NativeWebView? _web;
    private MailDocument? _doc;
    private string _source = "";
    private Uri? _pageUri;
    private string? _pageHtml;
    private int _pageId;
    private int _loadId;
    private int _renderId;
    private bool _allowRemote;
    private bool _scanning;
    private bool _opening;
    private bool _linkDialogOpen;
    private Func<string> _statusText = () => "";
    private Func<string> _emptyText = () => "";

    public MainWindow()
    {
        InitializeComponent();
        Items.ItemsSource = _shown;
        Items.SelectionChanged += async (_, _) =>
        {
            if (Items.SelectedItem is MailItem item) await LoadFileAsync(item.Path);
        };
        Search.TextChanged += (_, _) => OnSearch();
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
        KeyDown += OnKeyDown;
        AssociateButton.IsVisible = FileAssociation.IsSupported;
        L.Changed += OnLanguageChanged;
        Closed += (_, _) =>
        {
            L.Changed -= OnLanguageChanged;
            _scan?.Cancel();
        };
        BuildLanguageMenu();
        ApplyTexts();
        ClearViewer();
        CreateWebView();
    }

    private void ApplyTexts()
    {
        var command = OperatingSystem.IsMacOS() ? "⌘" : L.T("Ctrl");
        OpenFileButton.Content = L.T("Open file…");
        ToolTip.SetTip(OpenFileButton, command + "+O");
        OpenFolderButton.Content = L.T("Open folder…");
        Subfolders.Content = L.T("Include subfolders");
        SaveAllButton.Content = L.T("Save attachments…");
        PrintButton.Content = L.T("Print…");
        ToolTip.SetTip(PrintButton, command + "+P");
        PdfButton.Content = L.T("Export PDF…");
        HeadersButton.Content = L.T("Headers…");
        AssociateButton.Content = L.T("Open with…");
        ToolTip.SetTip(LanguageButton, L.T("Language"));
        AutomationProperties.SetName(LanguageButton, L.T("Language"));
        LanguageName.Text = L.Available.FirstOrDefault(l => l.Code == L.Language)?.NativeName ?? L.Language;
        SearchLabel.Text = L.T("Search");
        ToolTip.SetTip(Search, L.T("Search in subject, sender, recipients, text and attachment names ({key})", ("key", command + "+F")));
        AutomationProperties.SetName(Search, L.T("Search"));
        RemoteButton.Content = L.T("Show images");
        RemoteText.Text = L.T("External images blocked: downloading them can tell the sender that you have read the message.");
    }

    private void BuildLanguageMenu()
    {
        LanguageMenu.Items.Clear();
        foreach (var language in L.Available)
        {
            var item = new MenuItem
            {
                Header = language.NativeName,
                ToggleType = MenuItemToggleType.Radio,
                IsChecked = language.Code == L.Language,
            };
            item.Click += (_, _) =>
            {
                Settings.Current.Language = language.Code;
                Settings.Current.Save();
                L.SetLanguage(language.Code);
            };
            LanguageMenu.Items.Add(item);
        }
    }

    private async void OnLanguageChanged()
    {
        BuildLanguageMenu();
        ApplyTexts();
        foreach (var item in _all) item.RefreshTexts();
        if (_doc != null) await ShowAsync(_doc, _source);
        else Empty.Text = _emptyText();
        Status.Text = _statusText();
    }

    public bool IsEmpty => _doc == null && _all.Count == 0 && !_scanning && !_opening;

    public async Task OpenPathsAsync(string[] paths)
    {
        if (paths.Length == 0) return;
        _opening = true;
        try
        {
            await OpenAsync(paths);
        }
        finally
        {
            _opening = false;
        }
    }

    private async Task OpenAsync(string[] paths)
    {
        if (paths.Length == 1 && !Directory.Exists(paths[0]))
        {
            if (!MailLoader.IsSupported(paths[0]))
            {
                await Dialogs.WarnAsync(this, L.T("Only .msg and .eml files are supported."));
                return;
            }
            StopScan();
            ShowList(false);
            await LoadFileAsync(paths[0]);
            return;
        }
        await ScanAsync(paths);
    }

    private async Task ScanAsync(string[] paths)
    {
        StopScan();
        var cts = _scan = new CancellationTokenSource();
        _all.Clear();
        _shown.Clear();
        Search.Text = "";
        _words = [];
        ClearViewer();
        ShowList(true);
        var recurse = Subfolders.IsChecked == true;
        _scanning = true;
        void Report(List<MailItem> batch) => Dispatcher.UIThread.Post(() =>
        {
            if (cts.IsCancellationRequested) return;
            foreach (var item in batch) Add(item);
            SetStatus(() => L.N("Reading… {count} message", "Reading… {count} messages", _all.Count));
        });
        try
        {
            await Task.Run(() => Scan(paths, recurse, Report, cts.Token), cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception e)
        {
            if (!cts.IsCancellationRequested) await Dialogs.WarnAsync(this, L.T("The folder cannot be read.") + "\n\n" + e.Message);
        }
        finally
        {
            if (_scan == cts) _scanning = false;
        }
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        if (cts.IsCancellationRequested) return;
        UpdateCount();
        if (Items.SelectedItem == null && _shown.Count > 0) Items.SelectedIndex = 0;
        if (_all.Count == 0) SetEmpty(() => L.T("No .msg or .eml files found"));
    }

    private static void Scan(string[] paths, bool recurse, Action<List<MailItem>> report, CancellationToken token)
    {
        var files = paths.SelectMany(p => Directory.Exists(p) ? MessageFiles(p, recurse)
            : MailLoader.IsSupported(p) ? [p] : Enumerable.Empty<string>());
        var batch = new List<MailItem>();
        var clock = Stopwatch.StartNew();
        foreach (var file in files)
        {
            token.ThrowIfCancellationRequested();
            batch.Add(MailItem.FromFile(file));
            if (clock.ElapsedMilliseconds < 200) continue;
            report(batch);
            batch = [];
            clock.Restart();
        }
        if (batch.Count > 0) report(batch);
    }

    private static FileSystemEnumerable<string> MessageFiles(string folder, bool recurse) =>
        new(folder, (ref FileSystemEntry entry) => entry.ToFullPath(),
            new EnumerationOptions { RecurseSubdirectories = recurse, IgnoreInaccessible = true })
        {
            ShouldIncludePredicate = (ref FileSystemEntry entry) => !entry.IsDirectory && MailLoader.IsSupported(entry.FileName),
            ShouldRecursePredicate = (ref FileSystemEntry entry) => (entry.Attributes & FileAttributes.ReparsePoint) == 0,
        };

    private void Add(MailItem item)
    {
        _all.Insert(InsertIndex(_all, item), item);
        if (item.Matches(_words)) _shown.Insert(InsertIndex(_shown, item), item);
    }

    private static int InsertIndex(IList<MailItem> list, MailItem item)
    {
        int lo = 0, hi = list.Count;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (list[mid].SortDate >= item.SortDate) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    private void StopScan()
    {
        _scan?.Cancel();
        _scan = null;
        _scanning = false;
    }

    private void ShowList(bool visible)
    {
        var columns = MainGrid.ColumnDefinitions;
        if (!visible)
        {
            _all.Clear();
            _shown.Clear();
            columns[0].Width = new GridLength(0);
        }
        else if (columns[0].Width.Value < 100) columns[0].Width = new GridLength(340);
        Splitter.IsVisible = visible;
    }

    private async Task LoadFileAsync(string path)
    {
        var id = ++_loadId;
        try
        {
            var doc = await Task.Run(() => MailLoader.Load(path));
            if (id == _loadId) await ShowAsync(doc, path);
        }
        catch (Exception e)
        {
            if (id != _loadId) return;
            ClearViewer();
            SetEmpty(() => L.T("Cannot read “{file}”.", ("file", Path.GetFileName(path))) + "\n" + LoadErrorText(e));
        }
    }

    private static string LoadErrorText(Exception e) => e switch
    {
        MessageTooComplexException => L.T("The message contains too many nested parts."),
        InvalidDataException => L.T("The file is not a valid .msg or .eml message."),
        FileTooLargeException => L.T("The file is too large to be an e-mail message."),
        _ => e.Message,
    };

    public async Task ShowAsync(MailDocument doc, string source)
    {
        if (!ReferenceEquals(doc, _doc)) _allowRemote = false;
        _doc = doc;
        _source = source;
        var subject = MailText.Subject(doc);
        Title = $"{subject} – {AppName}";
        SubjectBox.Text = subject;
        ImportantMark.IsVisible = doc.HighImportance;
        ToolTip.SetTip(ImportantMark, L.T("High importance"));
        Fields.Children.Clear();
        Fields.RowDefinitions.Clear();
        AddField(MailText.FromLabel, MailText.From(doc));
        AddField(MailText.ToLabel, doc.To);
        AddField(MailText.CcLabel, doc.Cc);
        AddField(MailText.BccLabel, doc.Bcc);
        AddField(MailText.DateLabel, MailText.LongDate(doc.Date));
        var notice = MailText.Notice(doc);
        Notice.Text = notice;
        NoticeBar.IsVisible = notice.Length > 0;
        BuildAttachments(doc);
        RemoteBar.IsVisible = !_allowRemote && HtmlRenderer.HasRemoteImages(doc);
        Empty.IsVisible = false;
        Viewer.IsVisible = true;
        SaveAllButton.IsEnabled = doc.VisibleAttachments.Any(CanSave);
        HeadersButton.IsEnabled = doc.InternetHeaders.Length > 0;
        if (_all.Count == 0) SetStatus(() => source);
        await NavigateAsync();
    }

    private async Task NavigateAsync()
    {
        var id = ++_renderId;
        PrintButton.IsEnabled = PdfButton.IsEnabled = false;
        var doc = _doc;
        var web = _web;
        if (doc == null || web == null) return;
        var allowRemote = _allowRemote;
        var (html, page) = await Task.Run<(string? Html, string? Page)>(() =>
        {
            var html = HtmlRenderer.Render(doc, allowRemote);
            return System.Text.Encoding.UTF8.GetByteCount(html) <= MaxInlinePageBytes ? (html, null) : (null, TempFiles.CreatePage(html));
        });
        if (id != _renderId || !ReferenceEquals(doc, _doc)) return;
        _pageHtml = html;
        if (html != null)
        {
            _pageUri = new Uri($"https://readmymsg.invalid/message/{++_pageId}");
            web.NavigateToString(html, _pageUri);
        }
        else
        {
            _pageUri = new Uri(page!);
            web.Navigate(_pageUri);
        }
        PrintButton.IsEnabled = PdfButton.IsEnabled = true;
    }

    private void CreateWebView()
    {
        if (OperatingSystem.IsLinux() && !IsInstalled(WebViewAdapterType.WebKitGtk))
        {
            WebHost.Children.Add(new SelectableTextBlock
            {
                Text = L.T("To show messages, install the WebKitGTK package (on Ubuntu and Debian: libwebkit2gtk-4.1-0)."),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(16),
            });
            return;
        }
        var web = new NativeWebView
        {
            AdapterPreference = [WebViewAdapterType.WebView2, WebViewAdapterType.WkWebView, WebViewAdapterType.WebKitGtk],
        };
        web.EnvironmentRequested += (_, e) =>
        {
            switch (e)
            {
                case WindowsWebView2EnvironmentRequestedEventArgs w:
                    w.UserDataFolder = Path.Combine(Settings.Folder, "WebView2");
                    w.IsInPrivateModeEnabled = true;
                    w.Language = L.Language.Replace('_', '-');
                    break;
                case GtkWebViewEnvironmentRequestedEventArgs g:
                    g.EphemeralDataManager = true;
                    g.ExperimentalOffscreen = true;
                    break;
                case AppleWKWebViewEnvironmentRequestedEventArgs a:
                    a.NonPersistentDataStore = true;
                    break;
            }
        };
        web.NavigationStarted += (_, e) =>
        {
            if (e.Request != null && IsOwnPage(e.Request)) return;
            e.Cancel = true;
            if (e.Request is { IsAbsoluteUri: true, Scheme: not ("about" or "data") }) OpenLinkLater(e.Request);
        };
        web.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            if (e.Request != null) OpenLinkLater(e.Request);
        };
        _web = web;
        WebHost.Children.Add(web);
    }

    private bool IsOwnPage(Uri request)
    {
        if (request == _pageUri) return true;
        if (_pageHtml == null || !request.IsAbsoluteUri || request.Scheme != "data") return false;
        var text = request.OriginalString;
        var comma = text.IndexOf(',');
        if (comma < 0 || !text.AsSpan(0, comma).EndsWith(";base64", StringComparison.OrdinalIgnoreCase)) return false;
        var end = text.IndexOf('#', comma);
        try
        {
            var content = Convert.FromBase64String(Uri.UnescapeDataString(text[(comma + 1)..(end < 0 ? text.Length : end)]));
            return content.AsSpan().SequenceEqual(System.Text.Encoding.UTF8.GetBytes(_pageHtml));
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsInstalled(WebViewAdapterType type)
    {
        try { return WebViewAdapterInfo.GetAdapterInfo(type).IsInstalled; }
        catch (Exception) { return false; }
    }

    private void OpenLinkLater(Uri uri) => Dispatcher.UIThread.Post(async () => await OpenLinkAsync(uri));

    private async Task OpenLinkAsync(Uri link)
    {
        if (_linkDialogOpen) return;
        _linkDialogOpen = true;
        try { await AskOpenLinkAsync(link); }
        finally { _linkDialogOpen = false; }
    }

    private async Task AskOpenLinkAsync(Uri link)
    {
        if (LinkSafety.SafeLink(link) is not { } u)
        {
            await Dialogs.WarnAsync(this, L.T("Unsupported or unsafe link:") + "\n\n" + Shorten(link.OriginalString));
            return;
        }
        var site = u.Scheme == "mailto" ? "" : "\n\n" + L.T("Website: {host}", ("host", u.IdnHost));
        if (!await Dialogs.ConfirmAsync(this, L.T("Open this link?") + "\n\n" + Shorten(u.AbsoluteUri) + site)) return;
        if (!await Launcher.LaunchUriAsync(u)) await Dialogs.WarnAsync(this, L.T("The link cannot be opened."));
    }

    private void AddField(string label, string value)
    {
        if (value.Length == 0) return;
        var row = Fields.RowDefinitions.Count;
        Fields.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var l = new TextBlock { Text = label, Foreground = Brushes.DimGray, Margin = new Thickness(2, 1, 14, 1) };
        var v = new TextBox { Text = value, MaxHeight = 56, Classes = { "field" } };
        ScrollViewer.SetVerticalScrollBarVisibility(v, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        Grid.SetRow(l, row);
        Grid.SetRow(v, row);
        Grid.SetColumn(v, 1);
        Fields.Children.Add(l);
        Fields.Children.Add(v);
    }

    private void ClearViewer()
    {
        _loadId++;
        _doc = null;
        _source = "";
        Title = AppName;
        Viewer.IsVisible = false;
        Empty.IsVisible = true;
        SetEmpty(() => L.T("Drag a .msg or .eml file, or a folder, here"));
        SaveAllButton.IsEnabled = PrintButton.IsEnabled = PdfButton.IsEnabled = HeadersButton.IsEnabled = false;
        if (_all.Count == 0) SetStatus(() => L.T("Ready"));
    }

    private static bool CanSave(MailAttachment a) => a.ExternalPath == null && (a.Embedded == null || a.Data.Length > 0);

    private void BuildAttachments(MailDocument doc)
    {
        AttachmentPanel.Children.Clear();
        foreach (var a in doc.VisibleAttachments)
        {
            var button = new Button
            {
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    Children =
                    {
                        new Avalonia.Controls.Shapes.Path { Classes = { "icon" }, Data = (Geometry)this.FindResource(a.IsMessage ? "MailIcon" : "ClipIcon")! },
                        new TextBlock { Text = $"{a.FileName}  ({MailText.AttachmentSize(a)})" },
                    },
                },
                Classes = { "bar" },
                Margin = new Thickness(0, 2, 6, 2),
            };
            ToolTip.SetTip(button, a.ExternalPath != null
                ? L.T("External file not included in the message: {path}", ("path", a.ExternalPath))
                : L.T("Click to open, right-click to save"));
            AutomationProperties.SetName(button, a.FileName);
            button.Click += async (_, _) => await OpenAttachmentAsync(a);
            var open = new MenuItem { Header = L.T("Open") };
            open.Click += async (_, _) => await OpenAttachmentAsync(a);
            var save = new MenuItem { Header = L.T("Save as…"), IsEnabled = CanSave(a) };
            save.Click += async (_, _) => await SaveAttachmentAsync(a);
            button.ContextMenu = new ContextMenu { Items = { open, save } };
            AttachmentPanel.Children.Add(button);
        }
    }

    private async Task OpenAttachmentAsync(MailAttachment a)
    {
        if (a.ExternalPath != null)
        {
            await Dialogs.WarnAsync(this, L.T("The attachment is not contained in the message, which only points to an external file.\nFor safety it is not opened:") + "\n\n" + Shorten(a.ExternalPath));
            return;
        }
        if (a.IsMessage)
        {
            try
            {
                var doc = a.Embedded ?? await Task.Run(() => MailLoader.Load(a.Data));
                var window = new MainWindow
                {
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Position = new PixelPoint(Position.X + 40, Position.Y + 40),
                    Width = 900,
                    Height = 650,
                };
                window.Show();
                await window.ShowAsync(doc, L.T("Attachment: {name}", ("name", a.FileName)));
            }
            catch (Exception e)
            {
                await Dialogs.WarnAsync(this, L.T("The attached message cannot be read.") + "\n\n" + LoadErrorText(e));
            }
            return;
        }
        switch (FileSafety.RiskOf(a.FileName))
        {
            case OpenRisk.Blocked:
                await Dialogs.WarnAsync(this, L.T("“{name}” is a type of file that can contain programs or harmful code and is not opened directly.\n\nIf you trust the sender you can save it with a right-click.", ("name", a.FileName)));
                return;
            case OpenRisk.Confirm when !await Dialogs.ConfirmAsync(this, L.T("Open “{name}”?\n\nThis type of file can be dangerous: open it only if you trust the sender.", ("name", a.FileName))):
                return;
        }
        try
        {
            var path = TempFiles.Create(a.FileName, a.Data);
            if (!await Launcher.LaunchFileInfoAsync(new FileInfo(path)))
                await Dialogs.WarnAsync(this, L.T("The attachment cannot be opened."));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await Dialogs.WarnAsync(this, L.T("The attachment cannot be opened.") + "\n\n" + e.Message);
        }
    }

    private async Task SaveAttachmentAsync(MailAttachment a)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = a.FileName,
            ShowOverwritePrompt = true,
        });
        if (file == null) return;
        await SaveToAsync(file, a.Data);
    }

    private async Task SaveToAsync(IStorageFile file, byte[] data)
    {
        try
        {
            if (file.TryGetLocalPath() is { } path) await Task.Run(() => FileSafety.Write(path, data));
            else
            {
                await using var stream = await file.OpenWriteAsync();
                await stream.WriteAsync(data);
            }
            SetStatus(() => L.T("Saved: {path}", ("path", file.TryGetLocalPath() ?? file.Name)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await Dialogs.WarnAsync(this, L.T("Saving failed.") + "\n\n" + e.Message);
        }
        finally
        {
            file.Dispose();
        }
    }

    private async void OnSaveAll(object? sender, RoutedEventArgs e)
    {
        if (_doc == null) return;
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = L.T("Choose where to save the attachments") });
        if (folders.Count == 0 || folders[0].TryGetLocalPath() is not { } folder) return;
        try
        {
            var list = _doc.VisibleAttachments.ToList();
            var saved = await Task.Run(() =>
            {
                var count = 0;
                foreach (var a in list.Where(CanSave))
                {
                    FileSafety.Write(FileSafety.UniquePath(folder, a.FileName), a.Data);
                    count++;
                }
                return count;
            });
            SetStatus(() => L.N("Saved {count} of {total} attachments in {folder}", "Saved {count} of {total} attachments in {folder}",
                saved, ("total", list.Count), ("folder", folder)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await Dialogs.WarnAsync(this, L.T("Saving failed.") + "\n\n" + ex.Message);
        }
    }

    private async void OnOpenFile(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = true,
            FileTypeFilter =
            [
                new FilePickerFileType(L.T("E-mail messages")) { Patterns = ["*.msg", "*.eml"] },
                new FilePickerFileType(L.T("All files")) { Patterns = ["*"] },
            ],
        });
        var paths = files.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
        await OpenPathsAsync(paths);
    }

    private async void OnOpenFolder(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = L.T("Choose the folder with the messages") });
        if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } path) await OpenPathsAsync([path]);
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        var paths = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray() ?? [];
        await OpenPathsAsync(paths);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var command = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
        if (e.KeyModifiers != command) return;
        switch (e.Key)
        {
            case Key.O: OnOpenFile(this, e); e.Handled = true; break;
            case Key.P: OnPrint(this, e); e.Handled = true; break;
            case Key.F when Splitter.IsVisible: Search.Focus(); e.Handled = true; break;
        }
    }

    private void OnSearch()
    {
        _words = TextSearch.Words(Search.Text);
        var selected = Items.SelectedItem;
        _shown.Clear();
        foreach (var item in _all.Where(i => i.Matches(_words))) _shown.Add(item);
        if (selected != null && _shown.Contains(selected)) Items.SelectedItem = selected;
        UpdateCount();
    }

    private void UpdateCount() => SetStatus(CountText);

    private string CountText()
    {
        var errors = _all.Count(i => i.IsError);
        var text = _shown.Count == _all.Count
            ? L.N("{count} message", "{count} messages", _all.Count)
            : L.N("{shown} of {count} message", "{shown} of {count} messages", _all.Count, ("shown", _shown.Count));
        if (errors > 0) text += " " + L.N("({count} unreadable)", "({count} unreadable)", errors);
        return text;
    }

    private void OnPrint(object? sender, RoutedEventArgs e)
    {
        if (PrintButton.IsEnabled) _web?.ShowPrintUI();
    }

    private async void OnPdf(object? sender, RoutedEventArgs e)
    {
        if (_doc == null || _web == null) return;
        var name = (_doc.Subject.Length > 0 ? _doc.Subject : L.T("Message")).Replace('/', '_').Replace('\\', '_');
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = FileSafety.CleanFileName(name + ".pdf"),
            DefaultExtension = "pdf",
            FileTypeChoices = [new FilePickerFileType("PDF") { Patterns = ["*.pdf"] }],
            ShowOverwritePrompt = true,
        });
        if (file == null) return;
        try
        {
            await using var pdf = await _web.PrintToPdfStreamAsync().WaitAsync(TimeSpan.FromMinutes(2));
            await using (var output = await file.OpenWriteAsync())
                await pdf.CopyToAsync(output);
            SetStatus(() => L.T("PDF created: {path}", ("path", file.TryGetLocalPath() ?? file.Name)));
        }
        catch (Exception ex)
        {
            await Dialogs.WarnAsync(this, L.T("The PDF could not be created. Check that the file is not open in another program.") + "\n\n" + ex.Message);
        }
        finally
        {
            file.Dispose();
        }
    }

    private void OnHeaders(object? sender, RoutedEventArgs e)
    {
        if (_doc == null) return;
        var box = new TextBox
        {
            Text = _doc.InternetHeaders,
            IsReadOnly = true,
            FontFamily = new FontFamily("Consolas, Menlo, DejaVu Sans Mono, monospace"),
            Padding = new Thickness(8),
            TextWrapping = TextWrapping.NoWrap,
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(box, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(box, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        new Window
        {
            Title = L.T("Internet headers"),
            Width = 800,
            Height = 500,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Icon = Icon,
            Content = box,
        }.Show(this);
    }

    private async void OnShowRemote(object? sender, RoutedEventArgs e)
    {
        _allowRemote = true;
        RemoteBar.IsVisible = false;
        await NavigateAsync();
    }

    private async void OnAssociate(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (FileAssociation.IsRegistered)
            {
                if (!await Dialogs.ConfirmAsync(this, L.T("ReadMyMSG is already in the “Open with” menu of .msg and .eml files.\n\nDo you want to remove it?"))) return;
                FileAssociation.Unregister();
                SetStatus(() => L.T("Removed from “Open with”"));
                return;
            }
            var hint = OperatingSystem.IsWindows()
                ? L.T("To open messages with a double-click: right-click a .msg file → Open with → Choose another app → ReadMyMSG → Always.")
                : L.T("To open messages with a double-click, choose ReadMyMSG as the default application in the file properties.");
            if (!await Dialogs.ConfirmAsync(this, L.T("Add ReadMyMSG to the “Open with” menu of .msg and .eml files?\n\nThe default program does not change.") + " " + hint)) return;
            FileAssociation.Register();
            SetStatus(() => L.T("Added to “Open with”"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            await Dialogs.WarnAsync(this, ex.Message);
        }
    }

    private MenuFlyout LanguageMenu => (MenuFlyout)LanguageButton.Flyout!;

    private void SetStatus(Func<string> text)
    {
        _statusText = text;
        Status.Text = text();
    }

    private void SetEmpty(Func<string> text)
    {
        _emptyText = text;
        Empty.Text = text();
    }

    private static string Shorten(string s) => s.Length > 400 ? s[..400] + "…" : s;
}
