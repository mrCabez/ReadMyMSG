using System.Text;
using MsgReader.Outlook;
using ReadMyMsg.Core.Localization;
using Eml = MsgReader.Mime.Message;
using RfcAddress = MsgReader.Mime.Header.RfcMailAddress;

namespace ReadMyMsg.Core;

public static partial class MailLoader
{
    private const int MaxDepth = 20;
    private const int MaxMimeNesting = 10;
    private const string NotValid = "Not a valid .msg or .eml message.";
    public const long MaxMsgSize = 500L << 20;
    public const long MaxEmlSize = 200L << 20;
    private static ReadOnlySpan<byte> MsgSignature => [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    static MailLoader() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static bool IsSupported(string path) => IsSupported(path.AsSpan());

    public static bool IsSupported(ReadOnlySpan<char> path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(".msg", StringComparison.OrdinalIgnoreCase) || extension.Equals(".eml", StringComparison.OrdinalIgnoreCase);
    }

    public static MailDocument Load(string path)
    {
        byte[] data;
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            if (fs.Length > MaxMsgSize) throw new FileTooLargeException();
            if (fs.Length > MaxEmlSize)
            {
                Span<byte> head = stackalloc byte[MsgSignature.Length];
                fs.ReadExactly(head);
                if (!head.SequenceEqual(MsgSignature)) throw new FileTooLargeException();
                fs.Position = 0;
            }
            data = new byte[fs.Length];
            fs.ReadExactly(data);
        }
        return Load(data);
    }

    public static MailDocument Load(byte[] data)
    {
        try
        {
            if (data.AsSpan().StartsWith(MsgSignature))
            {
                if (data.Length > MaxMsgSize) throw new FileTooLargeException();
                using var ms = new MemoryStream(data, writable: false);
                using var msg = new Storage.Message(ms, FileAccess.Read);
                return FromMsg(msg, 0);
            }
            if (!LooksLikeEml(data)) throw new InvalidDataException(NotValid);
            if (data.Length > MaxEmlSize) throw new FileTooLargeException();
            if (MimeNesting(data, MaxMimeNesting) > MaxMimeNesting) throw new MessageTooComplexException();
            return FromEml(new Eml(WithCrLf(data)));
        }
        catch (Exception e) when (e is not (InvalidDataException or MessageTooComplexException or FileTooLargeException or OutOfMemoryException))
        {
            throw new InvalidDataException(NotValid, e);
        }
    }

    internal static byte[] WithCrLf(byte[] data)
    {
        var first = Array.IndexOf(data, (byte)'\n');
        if (first < 0 || (first > 0 && data[first - 1] == '\r')) return data;
        var lone = 0;
        for (var i = 0; i < data.Length; i++)
            if (data[i] == '\n' && (i == 0 || data[i - 1] != '\r')) lone++;
        var result = new byte[data.Length + lone];
        var j = 0;
        for (var i = 0; i < data.Length; i++)
        {
            if (data[i] == '\n' && (i == 0 || data[i - 1] != '\r')) result[j++] = (byte)'\r';
            result[j++] = data[i];
        }
        return result;
    }

    private static bool LooksLikeEml(byte[] data)
    {
        var head = Encoding.Latin1.GetString(data, 0, Math.Min(data.Length, 4096)).TrimStart('ï', '»', '¿', '\r', '\n');
        return System.Text.RegularExpressions.Regex.IsMatch(head, @"\A(?:From [^\r\n]*\r?\n)?[A-Za-z][A-Za-z0-9-]*:");
    }

    [System.Text.RegularExpressions.GeneratedRegex("""boundary\s*=\s*(?:"([^"]*)"|([^\s;"]+))""",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.NonBacktracking)]
    private static partial System.Text.RegularExpressions.Regex BoundaryRegex();

    internal static int MimeNesting(ReadOnlySpan<byte> data, int stopAbove)
    {
        var open = new List<string>();
        var deepest = 0;
        while (data.Length > 0 && deepest <= stopAbove)
        {
            var end = data.IndexOf((byte)'\n');
            var line = end < 0 ? data : data[..end];
            data = end < 0 ? [] : data[(end + 1)..];
            if (line.StartsWith("--"u8))
            {
                if (open.Count == 0) continue;
                var text = Encoding.Latin1.GetString(line).TrimEnd();
                for (var i = open.Count - 1; i >= 0; i--)
                {
                    if (text.Length != open[i].Length + 4 || !text.EndsWith("--", StringComparison.Ordinal) ||
                        string.CompareOrdinal(text, 2, open[i], 0, open[i].Length) != 0) continue;
                    open.RemoveRange(i, open.Count - i);
                    break;
                }
            }
            else if (line.Contains((byte)'=') && BoundaryRegex().Match(Encoding.Latin1.GetString(line)) is { Success: true } m)
            {
                var boundary = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                if (!open.Contains(boundary)) open.Add(boundary);
                deepest = Math.Max(deepest, open.Count);
            }
        }
        return deepest;
    }

    private static MailDocument FromMsg(Storage.Message m, int depth)
    {
        var attachments = new List<MailAttachment>();
        foreach (var item in m.Attachments)
        {
            if (item is Storage.Message child)
            {
                if (depth >= MaxDepth) continue;
                var name = string.IsNullOrWhiteSpace(child.Subject) ? L.T("Message") : child.Subject;
                attachments.Add(new MailAttachment
                {
                    FileName = FileSafety.CleanFileName(name.Replace('/', '_').Replace('\\', '_') + ".msg"),
                    Data = SaveMessage(child),
                    Embedded = FromMsg(child, depth + 1),
                });
            }
            else if (item is Storage.Attachment a)
            {
                attachments.Add(new MailAttachment
                {
                    FileName = FileSafety.CleanFileName(a.FileName),
                    Data = a.IsExternalReference ? [] : a.Data ?? [],
                    ContentId = (a.ContentId ?? "").Trim('<', '>', ' '),
                    MimeType = a.MimeType ?? "",
                    ExternalPath = a.IsExternalReference ? a.ExternalReferencePath ?? "" : null,
                });
            }
        }

        var html = m.BodyHtml;
        if (string.IsNullOrWhiteSpace(html) && !string.IsNullOrWhiteSpace(m.BodyRtf) && m.BodyRtf.TrimStart().StartsWith("{\\rtf"))
        {
            try { html = RtfPipe.Rtf.ToHtml(m.BodyRtf); }
            catch (Exception) { html = null; }
        }

        var from = Address(m.Sender?.DisplayName, m.Sender?.Email);
        if (!from.Contains('@') && m.Headers?.From is { } h) from = Address(h.DisplayName, h.Address);
        var representing = Address(m.SenderRepresenting?.DisplayName, m.SenderRepresenting?.Email);
        var onBehalfOf = "";
        if (representing.Contains('@') && from.Contains('@') &&
            !string.Equals(m.SenderRepresenting!.Email, m.Sender?.Email, StringComparison.OrdinalIgnoreCase))
            onBehalfOf = representing;
        if (from.Length == 0) from = representing;

        string Recipients(RecipientType type) => string.Join("; ",
            m.Recipients.Where(r => r.Type == type).Select(r => Address(r.DisplayName, r.Email)));

        var kind = KindOf(m.Type.ToString());
        var doc = new MailDocument
        {
            Subject = m.Subject ?? "",
            From = from,
            OnBehalfOf = onBehalfOf,
            To = Recipients(RecipientType.To),
            Cc = Recipients(RecipientType.Cc),
            Bcc = Recipients(RecipientType.Bcc),
            Date = m.SentOn ?? m.ReceivedOn ?? m.CreationTime,
            ReceivedOn = m.ReceivedOn,
            Kind = kind,
            InternetHeaders = m.TransportMessageHeaders ?? "",
            BodyHtml = string.IsNullOrWhiteSpace(html) ? null : html,
            BodyText = m.BodyText,
            HighImportance = m.Importance == MessageImportance.High,
            Notice = NoticeOf(m.IsEncrypted, m.SignatureIsValid),
            SignedBy = m.SignedBy ?? "",
            Details = Details(m, kind),
            Attachments = attachments,
        };
        HtmlRenderer.MarkInline(doc);
        return doc;
    }

    private static MailDocument FromEml(Eml m)
    {
        var h = m.Headers;
        static string List(IEnumerable<RfcAddress>? items) =>
            string.Join("; ", (items ?? []).Select(r => Address(r.DisplayName, r.Address)));

        var attachments = (m.Attachments ?? []).Select(p => new MailAttachment
        {
            FileName = FileSafety.CleanFileName(p.FileName),
            Data = p.Body ?? [],
            ContentId = (p.ContentId ?? "").Trim('<', '>', ' '),
            MimeType = p.ContentType?.MediaType ?? "",
        }).ToList();

        var raw = (m.RawMessage ?? []).AsSpan();
        var end = raw.IndexOf("\r\n\r\n"u8);
        if (end < 0) end = raw.IndexOf("\n\n"u8);

        var doc = new MailDocument
        {
            Subject = h?.Subject ?? "",
            From = h?.From is { } f ? Address(f.DisplayName, f.Address) : "",
            To = List(h?.To),
            Cc = List(h?.Cc),
            Bcc = List(h?.Bcc),
            Date = h == null || h.DateSent.Year < 1971 ? null : h.DateSent,
            InternetHeaders = end > 0 ? Encoding.Latin1.GetString(raw[..end]) : "",
            BodyHtml = m.HtmlBody?.Body is { } hb ? Decode(m.HtmlBody, hb) : null,
            BodyText = m.TextBody?.Body is { } tb ? Decode(m.TextBody, tb) : null,
            HighImportance = h?.Importance == System.Net.Mail.MailPriority.High,
            Notice = NoticeOf(false, m.SignatureIsValid),
            SignedBy = m.SignedBy ?? "",
            Attachments = attachments,
        };
        HtmlRenderer.MarkInline(doc);
        return doc;
    }

    private static string Decode(MsgReader.Mime.MessagePart part, byte[] body) => (part.BodyEncoding ?? Encoding.UTF8).GetString(body);

    private static byte[] SaveMessage(Storage.Message m)
    {
        try
        {
            using var ms = new MemoryStream();
            m.Save(ms);
            return ms.ToArray();
        }
        catch (Exception) { return []; }
    }

    private static string Address(string? name, string? email)
    {
        name = (name ?? "").Trim().Trim('\'', '"').Trim();
        email = (email ?? "").Trim();
        if (email.Length == 0 || email.StartsWith("/o=", StringComparison.OrdinalIgnoreCase)) return name.Length > 0 ? name : email;
        return name.Length == 0 || name.Equals(email, StringComparison.OrdinalIgnoreCase) ? email : $"{name} <{email}>";
    }

    private static SecurityNotice NoticeOf(bool encrypted, bool? signatureValid) =>
        encrypted ? SecurityNotice.Encrypted : signatureValid == true ? SecurityNotice.Signed : SecurityNotice.None;

    private static MailKind KindOf(string type) =>
        type.StartsWith("Appointment") ? MailKind.Appointment
        : type.StartsWith("Contact") ? MailKind.Contact
        : type.StartsWith("Task") ? MailKind.Task
        : type.StartsWith("StickyNote") ? MailKind.StickyNote
        : MailKind.Message;

    private static List<MailDetail> Details(Storage.Message m, MailKind kind)
    {
        var list = new List<MailDetail>();
        void Add(DetailField field, object? value)
        {
            switch (value)
            {
                case null: return;
                case DateTime d when d.TimeOfDay == TimeSpan.Zero && field is DetailField.DueDate or DetailField.Start && kind == MailKind.Task:
                    list.Add(new(field, DateOnly.FromDateTime(d)));
                    return;
                case DateTime d:
                    list.Add(new(field, new DateTimeOffset(d.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(d, DateTimeKind.Local) : d)));
                    return;
                case DateTimeOffset or double:
                    list.Add(new(field, value));
                    return;
                default:
                    var text = value.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(text)) list.Add(new(field, text));
                    return;
            }
        }
        if (kind == MailKind.Appointment && m.Appointment is { } a)
        {
            Add(DetailField.Start, a.Start);
            Add(DetailField.End, a.End);
            Add(DetailField.Location, a.Location);
            Add(DetailField.Recurrence, a.RecurrencePattern);
            Add(DetailField.Attendees, a.AllAttendees);
        }
        else if (kind == MailKind.Task && m.Task is { } t)
        {
            Add(DetailField.Start, t.StartDate);
            Add(DetailField.DueDate, t.DueDate);
            Add(DetailField.Status, t.StatusText);
            Add(DetailField.PercentComplete, t.PercentageComplete);
            Add(DetailField.Owner, t.Owner);
        }
        else if (kind == MailKind.Contact && m.Contact is { } c)
        {
            Add(DetailField.Name, c.DisplayName);
            Add(DetailField.Company, c.Company);
            Add(DetailField.Department, c.Department);
            Add(DetailField.JobTitle, c.Function);
            Add(DetailField.Email, c.Email1EmailAddress);
            Add(DetailField.Email2, c.Email2EmailAddress);
            Add(DetailField.Email3, c.Email3EmailAddress);
            Add(DetailField.MobilePhone, c.CellularTelephoneNumber);
            Add(DetailField.BusinessPhone, c.BusinessTelephoneNumber);
            Add(DetailField.HomePhone, c.HomeTelephoneNumber);
            Add(DetailField.Fax, c.BusinessFaxNumber);
            Add(DetailField.BusinessAddress, c.WorkAddress);
            Add(DetailField.HomeAddress, c.HomeAddress);
            Add(DetailField.Website, c.BusinessHomePage);
        }
        return list;
    }
}

public sealed class FileTooLargeException() : IOException("The file is too large to be an e-mail message.");

public sealed class MessageTooComplexException() : IOException("The message contains too many nested parts.");
