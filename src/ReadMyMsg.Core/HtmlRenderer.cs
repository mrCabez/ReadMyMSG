using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using ReadMyMsg.Core.Localization;

namespace ReadMyMsg.Core;

public static partial class HtmlRenderer
{
    [GeneratedRegex("""cid:([^"'\s<>)&]+)""", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking)]
    private static partial Regex CidRegex();

    [GeneratedRegex("""(?:\b(?:src|srcset|background|poster)\s*=\s*["']?\s*|url\(\s*["']?|url\(\s*&quot;)(?:https?:)?//""", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking)]
    private static partial Regex RemoteRegex();

    [GeneratedRegex("""<script\b[^>]*>.*?(?:</script\s*>|\z)""", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking)]
    private static partial Regex ScriptRegex();

    [GeneratedRegex("""<\s*/?\s*(?:link|base|meta|script|iframe|frame|frameset|object|embed|applet|portal|fencedframe)\b(?:"[^"]*"?|'[^']*'?|[^>"'])*>?""", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking)]
    private static partial Regex ActiveTagRegex();

    [GeneratedRegex("""<style\b[^>]*>.*?(?:</style\s*>|\z)""", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking)]
    private static partial Regex StyleRegex();

    [GeneratedRegex("""@(page\b|[\w-]*\\)""", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking)]
    private static partial Regex PageRuleRegex();

    [GeneratedRegex("""\bhttps?://[^\s<>"']+[^\s<>"'.,;:!?)\]]""", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking)]
    private static partial Regex UrlRegex();

    public static string ContentSecurityPolicy(bool allowRemoteImages) =>
        $"default-src 'none'; img-src data:{(allowRemoteImages ? " https: http:" : "")}; " +
        "style-src 'unsafe-inline'; font-src data:; form-action 'none'; base-uri 'none'";

    public static bool HasRemoteImages(MailDocument doc) => doc.BodyHtml != null && RemoteRegex().IsMatch(doc.BodyHtml);

    public static string Render(MailDocument doc, bool allowRemoteImages = false)
    {
        var content = "m" + Guid.NewGuid().ToString("N") + "-body";
        var sb = new StringBuilder("<!DOCTYPE html><html style=\"\"><head>")
            .Append("<meta http-equiv=\"Content-Security-Policy\" content=\"").Append(ContentSecurityPolicy(allowRemoteImages)).Append("\">")
            .Append("<meta http-equiv=\"x-dns-prefetch-control\" content=\"off\">")
            .Append("<meta name=\"referrer\" content=\"no-referrer\">")
            .Append("<meta charset=\"utf-8\"><title>").Append(Enc(doc.Subject))
            .Append("</title><style>").Append(PrintProtection(content)).Append("</style>")
            .Append("<style>html{background:#fff;color-scheme:light}body{font-family:Calibri,Carlito,'Segoe UI',system-ui,sans-serif;font-size:11pt;margin:16px;overflow-wrap:break-word}")
            .Append(content).Append("{display:block}</style></head><body style=\"\">");

        sb.Append("<div style=\"all:initial!important;display:flex!important;flex-direction:column!important;position:relative!important;z-index:1!important;background:#fff!important\"><template shadowrootmode=\"closed\"><style>@media screen{table,hr,h1{display:none}}h1{font:600 16pt system-ui,sans-serif}td{font:10pt system-ui,sans-serif;padding:1px 12px 1px 0;vertical-align:top}</style><div lang=\"").Append(Enc(LanguageFonts.HtmlLanguage(L.Language))).Append("\"><h1>")
            .Append(Enc(doc.Subject)).Append("</h1><table>");
        Row(sb, MailText.FromLabel, MailText.From(doc));
        Row(sb, MailText.DateLabel, MailText.LongDate(doc.Date));
        Row(sb, MailText.ToLabel, doc.To);
        Row(sb, MailText.CcLabel, doc.Cc);
        Row(sb, MailText.BccLabel, doc.Bcc);
        Row(sb, MailText.AttachmentsLabel, string.Join("; ", doc.VisibleAttachments.Select(a => a.FileName)));
        sb.Append("</table><hr></div></template></div>");

        if (doc.Details.Count > 0)
        {
            sb.Append("<table lang=\"").Append(Enc(LanguageFonts.HtmlLanguage(L.Language))).Append("\" style=\"border-collapse:collapse;margin-bottom:16px\">");
            foreach (var d in doc.Details)
                sb.Append("<tr><td style=\"color:#666;padding:3px 16px 3px 0;vertical-align:top\">").Append(Enc(MailText.Label(d.Field)))
                  .Append("</td><td style=\"padding:3px 0;white-space:pre-wrap\">").Append(Enc(MailText.Value(d))).Append("</td></tr>");
            sb.Append("</table>");
        }

        sb.Append('<').Append(content).Append('>');
        if (!string.IsNullOrWhiteSpace(doc.BodyHtml)) sb.Append(PrepareHtml(doc));
        else if (!string.IsNullOrWhiteSpace(doc.BodyText))
            sb.Append("<div style=\"white-space:pre-wrap\">").Append(Linkify(doc.BodyText)).Append("</div>");
        else if (doc.Details.Count == 0) sb.Append("<p style=\"color:#777\">").Append(Enc(L.T("(No text)"))).Append("</p>");
        return sb.Append("</").Append(content).Append("></body></html>").ToString();
    }

    private static string PrintProtection(string content) =>
        $"@layer {content}{{@media print{{" +
        "html,body{display:block!important;position:static!important;float:none!important;transform:none!important;" +
        "translate:none!important;scale:none!important;rotate:none!important;filter:none!important;backdrop-filter:none!important;" +
        "opacity:1!important;visibility:visible!important;clip-path:none!important;mask:none!important;-webkit-mask:none!important;" +
        "zoom:1!important;content-visibility:visible!important;contain:none!important;overflow:visible!important;" +
        "width:auto!important;min-width:0!important;max-width:none!important;height:auto!important;min-height:0!important;" +
        "max-height:none!important;columns:auto!important;writing-mode:horizontal-tb!important;padding:0!important;" +
        "border:0!important;margin:0!important}" +
        "body{margin:16px!important}" +
        "html::before,html::after,body::before,body::after{content:none!important;display:none!important}" +
        $"{content}{{display:block!important;position:relative!important;z-index:0!important;isolation:isolate!important;contain:paint!important}}" +
        "}}";

    internal static void MarkInline(MailDocument doc)
    {
        if (doc.BodyHtml == null) return;
        var images = InlineImages(doc);
        if (images.Count == 0) return;
        foreach (Match m in CidRegex().Matches(doc.BodyHtml))
            if (images.GetValueOrDefault(ContentId(m)) is { } a) a.ShownInBody = true;
    }

    private static string PrepareHtml(MailDocument doc)
    {
        var html = ActiveTagRegex().Replace(ScriptRegex().Replace(doc.BodyHtml!, " "), " ");
        html = StyleRegex().Replace(html, m => PageRuleRegex().Replace(m.Value, "@x-$1"));
        var images = InlineImages(doc);
        if (images.Count == 0) return html;
        var uris = new Dictionary<MailAttachment, string>();
        return CidRegex().Replace(html, m =>
        {
            if (images.GetValueOrDefault(ContentId(m)) is not { } a) return m.Value;
            if (!uris.TryGetValue(a, out var uri)) uris[a] = uri = $"data:{ImageType(a)};base64,{Convert.ToBase64String(a.Data)}";
            return uri;
        });
    }

    private static Dictionary<string, MailAttachment> InlineImages(MailDocument doc)
    {
        var images = new Dictionary<string, MailAttachment>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in doc.Attachments)
            if (a.ContentId.Length > 0 && ImageType(a) != null) images.TryAdd(a.ContentId, a);
        return images;
    }

    private static string ContentId(Match m) => Uri.UnescapeDataString(WebUtility.HtmlDecode(m.Groups[1].Value)).Trim('<', '>');

    public static string? ImageType(MailAttachment a)
    {
        if (a.Data.Length == 0) return null;
        if (Regex.IsMatch(a.MimeType, "^image/[a-z0-9.+-]+$", RegexOptions.IgnoreCase)) return a.MimeType.ToLowerInvariant();
        return Path.GetExtension(a.FileName).ToLowerInvariant() switch
        {
            ".png" => "image/png", ".jpg" or ".jpeg" or ".jfif" => "image/jpeg", ".gif" => "image/gif", ".bmp" => "image/bmp",
            ".webp" => "image/webp", ".svg" => "image/svg+xml", ".ico" => "image/x-icon", _ => null,
        };
    }

    private static string Linkify(string text)
    {
        var sb = new StringBuilder();
        var pos = 0;
        foreach (Match m in UrlRegex().Matches(text))
        {
            sb.Append(Enc(text[pos..m.Index])).Append("<a href=\"").Append(Enc(m.Value)).Append("\">").Append(Enc(m.Value)).Append("</a>");
            pos = m.Index + m.Length;
        }
        return sb.Append(Enc(text[pos..])).ToString();
    }

    private static string Enc(string s) => WebUtility.HtmlEncode(s);

    private static void Row(StringBuilder sb, string label, string value)
    {
        if (value.Length > 0) sb.Append("<tr><td>").Append(Enc(label)).Append("</td><td>").Append(Enc(value)).Append("</td></tr>");
    }
}
