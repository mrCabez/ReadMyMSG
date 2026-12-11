using ReadMyMsg.Core.Localization;

namespace ReadMyMsg.Core;

public static class MailText
{
    public static string Subject(MailDocument doc) => Subject(doc.Subject);

    public static string Subject(string subject) =>
        subject.Length > 0 ? subject : L.T("(no subject)");

    public static string From(MailDocument doc) =>
        doc.OnBehalfOf.Length == 0 ? doc.From
        : L.T("{sender} on behalf of {represented}", ("sender", doc.From), ("represented", doc.OnBehalfOf));

    public static string LongDate(DateTimeOffset? date) => date?.ToLocalTime().ToString("f", L.Culture) ?? "";

    public static string ShortDate(DateTimeOffset? date) => date?.ToLocalTime().ToString("g", L.Culture) ?? "";

    public static string Size(long bytes) =>
        bytes < 1024 ? L.N("{count} byte", "{count} bytes", bytes)
        : bytes < 1024 * 1024 ? L.T("{size} KB", ("size", Math.Round(bytes / 1024.0).ToString("N0", L.Culture)))
        : L.T("{size} MB", ("size", (bytes / 1048576.0).ToString("N1", L.Culture)));

    public static string AttachmentSize(MailAttachment a) =>
        a.ExternalPath != null ? L.T("external link") : Size(a.Data.Length);

    public static string Kind(MailKind kind) => kind switch
    {
        MailKind.Appointment => L.T("Appointment"),
        MailKind.Contact => L.T("Contact"),
        MailKind.Task => L.T("Task"),
        MailKind.StickyNote => L.T("Note"),
        _ => L.T("Message"),
    };

    public static string Notice(MailDocument doc) => doc.Notice switch
    {
        SecurityNotice.Encrypted => L.T("Encrypted message: the content cannot be read without the recipient's private key."),
        SecurityNotice.Signed when doc.SignedBy.Length > 0 => L.T("Digitally signed message from {signer}.", ("signer", doc.SignedBy)),
        SecurityNotice.Signed => L.T("Digitally signed message."),
        _ => "",
    };

    public static string FromLabel => L.TC("message field", "From");
    public static string ToLabel => L.TC("message field", "To");
    public static string CcLabel => L.TC("message field", "Cc");
    public static string BccLabel => L.TC("message field", "Bcc");
    public static string DateLabel => L.TC("message field", "Date");
    public static string AttachmentsLabel => L.TC("message field", "Attachments");

    public static string Label(DetailField field) => field switch
    {
        DetailField.Start => L.TC("item field", "Start"),
        DetailField.End => L.TC("item field", "End"),
        DetailField.Location => L.TC("item field", "Location"),
        DetailField.Recurrence => L.TC("item field", "Recurrence"),
        DetailField.Attendees => L.TC("item field", "Attendees"),
        DetailField.DueDate => L.TC("item field", "Due date"),
        DetailField.Status => L.TC("item field", "Status"),
        DetailField.PercentComplete => L.TC("item field", "% complete"),
        DetailField.Owner => L.TC("item field", "Assigned to"),
        DetailField.Name => L.TC("item field", "Name"),
        DetailField.Company => L.TC("item field", "Company"),
        DetailField.Department => L.TC("item field", "Department"),
        DetailField.JobTitle => L.TC("item field", "Job title"),
        DetailField.Email => L.TC("item field", "Email"),
        DetailField.Email2 => L.TC("item field", "Email 2"),
        DetailField.Email3 => L.TC("item field", "Email 3"),
        DetailField.MobilePhone => L.TC("item field", "Mobile phone"),
        DetailField.BusinessPhone => L.TC("item field", "Business phone"),
        DetailField.HomePhone => L.TC("item field", "Home phone"),
        DetailField.Fax => L.TC("item field", "Fax"),
        DetailField.BusinessAddress => L.TC("item field", "Business address"),
        DetailField.HomeAddress => L.TC("item field", "Home address"),
        DetailField.Website => L.TC("item field", "Website"),
        _ => field.ToString(),
    };

    public static string Value(MailDetail detail) => detail.Value switch
    {
        DateTimeOffset d => LongDate(d),
        DateOnly d => d.ToString("D", L.Culture),
        double p => p.ToString("P0", L.Culture),
        var v => v.ToString() ?? "",
    };
}
