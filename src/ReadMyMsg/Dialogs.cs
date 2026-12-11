using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ReadMyMsg.Core.Localization;

namespace ReadMyMsg;

internal static class Dialogs
{
    public static Task WarnAsync(Window owner, string text) => ShowAsync(owner, text, question: false);

    public static Task<bool> ConfirmAsync(Window owner, string text) => ShowAsync(owner, text, question: true);

    private static async Task<bool> ShowAsync(Window owner, string text, bool question)
    {
        var dialog = new Window
        {
            Title = "ReadMyMSG",
            SizeToContent = SizeToContent.WidthAndHeight,
            MinWidth = 320,
            MaxWidth = 620,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Icon = owner.Icon,
        };
        var yes = new Button { Content = question ? L.T("Yes") : L.T("OK"), MinWidth = 80, HorizontalContentAlignment = HorizontalAlignment.Center };
        var no = new Button { Content = L.T("No"), MinWidth = 80, HorizontalContentAlignment = HorizontalAlignment.Center, IsVisible = question };
        yes.Click += (_, _) => dialog.Close(true);
        no.Click += (_, _) => dialog.Close(false);
        dialog.Content = new DockPanel
        {
            Margin = new Thickness(20, 16),
            Children =
            {
                new StackPanel
                {
                    [DockPanel.DockProperty] = Dock.Bottom,
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Margin = new Thickness(0, 16, 0, 0),
                    Children = { yes, no },
                },
                new SelectableTextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 560 },
            },
        };
        dialog.Opened += (_, _) => (question ? no : yes).Focus();
        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Escape) dialog.Close(false);
        };
        return await dialog.ShowDialog<bool?>(owner) == true;
    }
}
