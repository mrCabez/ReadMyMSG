using System.Text;
using System.Text.RegularExpressions;
using ReadMyMsg.Core.Localization;

namespace ReadMyMsg.Tools;

public static partial class StringExtractor
{
    [GeneratedRegex(@"\bL\.(?<fn>TC|T|N)\(")]
    private static partial Regex CallRegex();

    public static List<PoEntry> Extract(string sourceRoot)
    {
        var entries = new List<PoEntry>();
        var byKey = new Dictionary<string, PoEntry>(StringComparer.Ordinal);
        var files = Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                        !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .OrderBy(f => f, StringComparer.Ordinal);
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            var relative = Path.GetRelativePath(Path.GetDirectoryName(sourceRoot.TrimEnd(Path.DirectorySeparatorChar))!, file).Replace('\\', '/');
            foreach (Match m in CallRegex().Matches(text))
            {
                var lineStart = text.LastIndexOf('\n', m.Index) + 1;
                var before = text[lineStart..m.Index];
                if (before.Contains("//") || before.TrimStart().StartsWith('*')) continue;
                var args = ReadLiterals(text, m.Index + m.Length, m.Groups["fn"].Value == "T" ? 1 : 2);
                if (args == null) continue;
                var lineNumber = text.AsSpan(0, m.Index).Count('\n') + 1;
                var entry = m.Groups["fn"].Value switch
                {
                    "TC" => new PoEntry { Context = args[0], Id = args[1] },
                    "N" => new PoEntry { Id = args[0], IdPlural = args[1] },
                    _ => new PoEntry { Id = args[0] },
                };
                if (byKey.TryGetValue(entry.Key, out var existing))
                {
                    if (!existing.References.Contains(relative)) existing.References.Add(relative);
                    if (entry.IdPlural != null && existing.IdPlural != null && entry.IdPlural != existing.IdPlural)
                        throw new InvalidOperationException($"Different plural forms for \"{entry.Id}\" at {relative}:{lineNumber}");
                    continue;
                }
                entry.References.Add(relative);
                byKey[entry.Key] = entry;
                entries.Add(entry);
            }
        }
        return entries;
    }

    [GeneratedRegex(@"\{[A-Za-z_][A-Za-z0-9_]*\}")]
    public static partial Regex PlaceholderRegex();

    private static List<string>? ReadLiterals(string text, int pos, int count)
    {
        var result = new List<string>();
        for (var n = 0; n < count; n++)
        {
            pos = SkipSpaces(text, pos);
            if (n > 0)
            {
                if (pos >= text.Length || text[pos] != ',') return null;
                pos = SkipSpaces(text, pos + 1);
            }
            var literal = ReadLiteral(text, ref pos);
            if (literal == null) return null;
            while (true)
            {
                var p = SkipSpaces(text, pos);
                if (p >= text.Length || text[p] != '+') break;
                p = SkipSpaces(text, p + 1);
                var next = ReadLiteral(text, ref p);
                if (next == null) break;
                literal += next;
                pos = p;
            }
            result.Add(literal);
        }
        return result;
    }

    private static int SkipSpaces(string text, int pos)
    {
        while (pos < text.Length && char.IsWhiteSpace(text[pos])) pos++;
        return pos;
    }

    private static string? ReadLiteral(string text, ref int pos)
    {
        if (pos >= text.Length) return null;
        var verbatim = text[pos] == '@';
        if (verbatim) pos++;
        if (pos >= text.Length || text[pos] != '"') return null;
        pos++;
        var sb = new StringBuilder();
        while (pos < text.Length)
        {
            var c = text[pos++];
            if (verbatim)
            {
                if (c == '"')
                {
                    if (pos < text.Length && text[pos] == '"') { sb.Append('"'); pos++; continue; }
                    return sb.ToString();
                }
                sb.Append(c);
                continue;
            }
            if (c == '"') return sb.ToString();
            if (c != '\\') { sb.Append(c); continue; }
            var e = text[pos++];
            sb.Append(e switch
            {
                'n' => "\n", 't' => "\t", 'r' => "\r", '"' => "\"", '\\' => "\\", '\'' => "'", '0' => "\0",
                'u' => ((char)Convert.ToInt32(text.Substring(pos, 4), 16)).ToString(),
                _ => throw new FormatException($"Unsupported escape \\{e}"),
            });
            if (e == 'u') pos += 4;
        }
        return null;
    }
}
