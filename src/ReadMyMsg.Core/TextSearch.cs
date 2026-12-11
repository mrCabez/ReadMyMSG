using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace ReadMyMsg.Core;

public static partial class TextSearch
{
    public const int MaxLength = 100_000;

    [GeneratedRegex("""<(?:style|script)\b[^>]*>.*?(?:</(?:style|script)\s*>|\z)|<[^>]*>""", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking)]
    private static partial Regex MarkupRegex();

    [GeneratedRegex("""\s+""")]
    private static partial Regex SpaceRegex();

    public static string HtmlToText(string html) =>
        SpaceRegex().Replace(WebUtility.HtmlDecode(MarkupRegex().Replace(html, " ")), " ").Trim();

    public static string Fold(string text)
    {
        string decomposed;
        try { decomposed = text.Normalize(NormalizationForm.FormD); }
        catch (ArgumentException) { decomposed = text; }
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    public static string[] Words(string? query) => Fold(query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    public static bool Matches(string foldedText, string[] words)
    {
        foreach (var w in words)
            if (!foldedText.Contains(w, StringComparison.Ordinal)) return false;
        return true;
    }
}
