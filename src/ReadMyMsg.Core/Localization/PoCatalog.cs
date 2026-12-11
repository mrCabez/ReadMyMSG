using System.Text;

namespace ReadMyMsg.Core.Localization;

public sealed class PoEntry
{
    public string? Context { get; set; }
    public string Id { get; set; } = "";
    public string? IdPlural { get; set; }
    public List<string> Translations { get; } = [];
    public List<string> TranslatorComments { get; } = [];
    public List<string> ExtractedComments { get; } = [];
    public List<string> References { get; } = [];
    public HashSet<string> Flags { get; } = new(StringComparer.Ordinal);
    public bool IsObsolete { get; set; }

    public bool IsFuzzy => Flags.Contains("fuzzy");
    public string Key => PoCatalog.MakeKey(Context, Id);
    public bool IsTranslated => Translations.Count > 0 && Translations.All(t => t.Length > 0);
}

public sealed class PoCatalog
{
    private readonly Dictionary<string, PoEntry> _byKey = new(StringComparer.Ordinal);

    public PoCatalog(PoEntry header, IReadOnlyList<PoEntry> entries)
    {
        Header = header;
        Entries = entries;
        foreach (var e in entries.Where(e => !e.IsObsolete)) _byKey[e.Key] = e;
        var forms = HeaderValue("Plural-Forms");
        PluralRule = forms == null || forms.Contains("INTEGER") ? PluralRule.Germanic : PluralRule.Parse(forms);
    }

    public PoEntry Header { get; }
    public IReadOnlyList<PoEntry> Entries { get; }
    public PluralRule PluralRule { get; }

    public static string MakeKey(string? context, string id) => context == null ? id : context + "\u0004" + id;

    public string? HeaderValue(string name)
    {
        var text = Header.Translations.FirstOrDefault() ?? "";
        foreach (var line in text.Split('\n'))
        {
            var colon = line.IndexOf(':');
            if (colon > 0 && line[..colon].Trim().Equals(name, StringComparison.OrdinalIgnoreCase))
                return line[(colon + 1)..].Trim();
        }
        return null;
    }

    public string? Find(string? context, string id, long? n = null)
    {
        if (!_byKey.TryGetValue(MakeKey(context, id), out var entry) || entry.Translations.Count == 0) return null;
        var index = n is { } count && entry.IdPlural != null ? PluralRule.IndexFor(count) : 0;
        if (index >= entry.Translations.Count) return null;
        var text = entry.Translations[index];
        return text.Length == 0 ? null : text;
    }

    public static PoCatalog Load(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return Parse(reader.ReadToEnd());
    }

    public static PoCatalog Parse(string text)
    {
        var entries = new List<PoEntry>();
        PoEntry? header = null;
        var current = new PoEntry();
        var hasContent = false;
        string? field = null;
        var fieldIndex = 0;

        void Finish()
        {
            if (hasContent)
            {
                if (header == null && current.Id.Length == 0 && current.Context == null) header = current;
                else entries.Add(current);
            }
            current = new PoEntry();
            hasContent = false;
            field = null;
        }

        void Append(string value)
        {
            switch (field)
            {
                case "msgctxt": current.Context = (current.Context ?? "") + value; break;
                case "msgid": current.Id += value; break;
                case "msgid_plural": current.IdPlural = (current.IdPlural ?? "") + value; break;
                case "msgstr":
                    while (current.Translations.Count <= fieldIndex) current.Translations.Add("");
                    current.Translations[fieldIndex] += value;
                    break;
                default: throw new FormatException("String without keyword: " + value);
            }
        }

        var lineNumber = 0;
        foreach (var rawLine in text.Replace("\r\n", "\n").Split('\n'))
        {
            lineNumber++;
            var line = rawLine.Trim();
            var obsolete = false;
            if (line.StartsWith("#~"))
            {
                obsolete = true;
                line = line[2..].Trim();
                if (line.Length == 0) continue;
            }
            if (line.Length == 0)
            {
                Finish();
                continue;
            }
            try
            {
                if (!obsolete && line.StartsWith('#'))
                {
                    if (field is "msgstr") Finish();
                    if (line.StartsWith("#,")) foreach (var flag in line[2..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) current.Flags.Add(flag);
                    else if (line.StartsWith("#.")) current.ExtractedComments.Add(line[2..].Trim());
                    else if (line.StartsWith("#:")) current.References.AddRange(line[2..].Split(' ', StringSplitOptions.RemoveEmptyEntries));
                    else if (!line.StartsWith("#|")) current.TranslatorComments.Add(line.Length > 1 ? line[1..].TrimStart() : "");
                    hasContent = true;
                    continue;
                }
                if (line.StartsWith('"'))
                {
                    Append(Unquote(line));
                    continue;
                }
                var space = line.IndexOf(' ');
                if (space < 0) throw new FormatException("Unexpected line");
                var keyword = line[..space];
                var value = Unquote(line[(space + 1)..].Trim());
                if (keyword is "msgctxt" && field != null || keyword is "msgid" && field is "msgstr") Finish();
                if (obsolete) current.IsObsolete = true;
                hasContent = true;
                if (keyword.StartsWith("msgstr["))
                {
                    field = "msgstr";
                    fieldIndex = int.Parse(keyword[7..^1], System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    field = keyword switch
                    {
                        "msgctxt" or "msgid" or "msgid_plural" or "msgstr" => keyword,
                        _ => throw new FormatException("Unknown keyword " + keyword),
                    };
                    fieldIndex = 0;
                }
                Append(value);
            }
            catch (FormatException e)
            {
                throw new FormatException($"PO syntax error at line {lineNumber}: {e.Message}", e);
            }
        }
        Finish();
        return new PoCatalog(header ?? new PoEntry(), entries);
    }

    private static string Unquote(string s)
    {
        if (s.Length < 2 || s[0] != '"' || s[^1] != '"') throw new FormatException("Quoted string expected: " + s);
        var sb = new StringBuilder(s.Length);
        for (var i = 1; i < s.Length - 1; i++)
        {
            var c = s[i];
            if (c != '\\') { sb.Append(c); continue; }
            if (++i >= s.Length - 1) throw new FormatException("Dangling backslash");
            sb.Append(s[i] switch
            {
                'n' => '\n', 't' => '\t', 'r' => '\r', '"' => '"', '\\' => '\\', 'a' => '\a', 'b' => '\b', 'f' => '\f', 'v' => '\v',
                _ => throw new FormatException($"Unknown escape \\{s[i]}"),
            });
        }
        return sb.ToString();
    }

    public static string Quote(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (var c in s)
        {
            sb.Append(c switch
            {
                '"' => "\\\"", '\\' => "\\\\", '\n' => "\\n", '\t' => "\\t", '\r' => "\\r",
                _ => c.ToString(),
            });
        }
        return sb.Append('"').ToString();
    }
}
