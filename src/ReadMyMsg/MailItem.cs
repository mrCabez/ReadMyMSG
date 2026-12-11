using System.ComponentModel;
using Avalonia.Media;
using ReadMyMsg.Core;
using ReadMyMsg.Core.Localization;

namespace ReadMyMsg;

public sealed class MailItem : INotifyPropertyChanged
{
    private static readonly IBrush ErrorBrush = new SolidColorBrush(Color.Parse("#B3261E"));
    private static readonly IBrush NormalBrush = new SolidColorBrush(Color.Parse("#1A1A1A"));

    public required string Path { get; init; }
    public string Subject { get; init; } = "";
    public string From { get; init; } = "";
    public DateTimeOffset? Date { get; init; }
    public bool HasAttachments { get; init; }
    public bool IsError { get; init; }
    public Exception? Error { get; init; }
    private string SearchText { get; init; } = "";

    public string FileName => System.IO.Path.GetFileName(Path);
    public string DisplaySubject => IsError ? FileName : MailText.Subject(Subject);
    public string DisplayFrom => IsError ? L.T("Unreadable: {error}", ("error", ErrorText(Error))) : From;
    public string DateText => MailText.ShortDate(Date);
    public DateTimeOffset SortDate => Date ?? DateTimeOffset.MinValue;
    public IBrush SubjectBrush => IsError ? ErrorBrush : NormalBrush;

    public event PropertyChangedEventHandler? PropertyChanged;

    public void RefreshTexts()
    {
        foreach (var name in new[] { nameof(DisplaySubject), nameof(DisplayFrom), nameof(DateText) })
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public static string ErrorText(Exception? e) => e switch
    {
        MessageTooComplexException => L.T("too many nested parts"),
        InvalidDataException => L.T("not a valid .msg or .eml message"),
        FileTooLargeException => L.T("the file is too large to be an e-mail message"),
        null => "",
        _ => e.Message,
    };

    public static MailItem FromFile(string path)
    {
        try
        {
            var d = MailLoader.Load(path);
            var body = d.BodyText ?? TextSearch.HtmlToText(d.BodyHtml ?? "");
            if (body.Length > TextSearch.MaxLength) body = body[..TextSearch.MaxLength];
            return new MailItem
            {
                Path = path,
                Subject = d.Subject,
                From = MailText.From(d),
                Date = d.Date,
                HasAttachments = d.VisibleAttachments.Any(),
                SearchText = TextSearch.Fold(string.Join("\n", d.Subject, d.From, d.OnBehalfOf, d.To, d.Cc, d.Bcc,
                    System.IO.Path.GetFileName(path), string.Join("\n", d.Attachments.Select(a => a.FileName)), body)),
            };
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return new MailItem
            {
                Path = path,
                IsError = true,
                Error = e,
                SearchText = TextSearch.Fold(System.IO.Path.GetFileName(path)),
            };
        }
    }

    public bool Matches(string[] words) => TextSearch.Matches(SearchText, words);
}
