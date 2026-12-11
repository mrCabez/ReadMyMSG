namespace ReadMyMsg.Core;

public enum MailKind { Message, Appointment, Contact, Task, StickyNote }

public enum SecurityNotice { None, Encrypted, Signed }

public enum DetailField
{
    Start, End, Location, Recurrence, Attendees,
    DueDate, Status, PercentComplete, Owner,
    Name, Company, Department, JobTitle, Email, Email2, Email3,
    MobilePhone, BusinessPhone, HomePhone, Fax, BusinessAddress, HomeAddress, Website,
}

public sealed record MailDetail(DetailField Field, object Value);

public sealed class MailDocument
{
    public string Subject { get; init; } = "";
    public string From { get; init; } = "";

    public string OnBehalfOf { get; init; } = "";

    public string To { get; init; } = "";
    public string Cc { get; init; } = "";
    public string Bcc { get; init; } = "";
    public DateTimeOffset? Date { get; init; }
    public DateTimeOffset? ReceivedOn { get; init; }
    public MailKind Kind { get; init; } = MailKind.Message;
    public string InternetHeaders { get; init; } = "";
    public string? BodyHtml { get; init; }
    public string? BodyText { get; init; }
    public bool HighImportance { get; init; }
    public SecurityNotice Notice { get; init; }
    public string SignedBy { get; init; } = "";

    public IReadOnlyList<MailDetail> Details { get; init; } = [];
    public IReadOnlyList<MailAttachment> Attachments { get; init; } = [];

    public IEnumerable<MailAttachment> VisibleAttachments => Attachments.Where(a => !a.ShownInBody);
}

public sealed class MailAttachment
{
    public required string FileName { get; init; }
    public byte[] Data { get; init; } = [];
    public string ContentId { get; init; } = "";
    public string MimeType { get; init; } = "";

    public MailDocument? Embedded { get; init; }

    public string? ExternalPath { get; init; }

    public bool ShownInBody { get; internal set; }

    public bool IsMessage => Embedded != null || HasExtension(".msg", ".eml");

    private bool HasExtension(params string[] values) =>
        values.Contains(Path.GetExtension(FileName), StringComparer.OrdinalIgnoreCase);
}
