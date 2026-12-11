namespace ReadMyMsg.Core;

public static class LinkSafety
{
    private static readonly HashSet<string> MailtoFields = new(StringComparer.OrdinalIgnoreCase) { "to", "cc", "bcc", "subject", "body" };

    public static Uri? SafeLink(Uri link)
    {
        if (!link.IsAbsoluteUri) return null;
        if (link.Scheme == Uri.UriSchemeMailto) return SafeMailto(link.OriginalString);
        if (link.Scheme != Uri.UriSchemeHttp && link.Scheme != Uri.UriSchemeHttps) return null;
        return link.Host.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase) ? null : link;
    }

    private static Uri? SafeMailto(string link)
    {
        var text = link[(link.IndexOf(':') + 1)..];
        var query = text.IndexOf('?');
        var address = query < 0 ? text : text[..query];
        var fields = query < 0 ? [] : text[(query + 1)..].Split('&')
            .Where(p => MailtoFields.Contains(Uri.UnescapeDataString(p.Split('=')[0]).Trim())).ToArray();
        var safe = "mailto:" + address + (fields.Length > 0 ? "?" + string.Join('&', fields) : "");
        return Uri.TryCreate(safe, UriKind.Absolute, out var uri) ? uri : null;
    }
}
