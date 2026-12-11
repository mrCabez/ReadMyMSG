using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ReadMyMsg.Core.Localization;

public sealed record LanguageInfo(string Code, string NativeName);

public static partial class L
{
    public const string SourceLanguage = "en";
    private const string ResourcePrefix = "ReadMyMsg.Locales.";

    private static PoCatalog? _catalog;

    static L()
    {
        Available = DiscoverLanguages();
        Culture = CultureInfo.GetCultureInfo(SourceLanguage);
    }

    public static IReadOnlyList<LanguageInfo> Available { get; }

    public static string Language { get; private set; } = SourceLanguage;

    public static CultureInfo Culture { get; private set; }

    public static event Action? Changed;

    public static string T(string text) => _catalog?.Find(null, text) ?? text;

    public static string T(string text, params (string Name, object? Value)[] args) => Format(T(text), args);

    public static string TC(string context, string text) => _catalog?.Find(context, text) ?? text;

    public static string N(string singular, string plural, long count, params (string Name, object? Value)[] args)
    {
        var text = _catalog?.Find(null, singular, count) ?? (count == 1 ? singular : plural);
        return Format(text, [("count", count), .. args]);
    }

    public static void SetLanguage(string? code)
    {
        var chosen = Resolve(code);
        _catalog = chosen == SourceLanguage ? null : LoadCatalog(chosen);
        Language = chosen;
        Culture = TryCulture(chosen.Replace('_', '-')) ?? CultureInfo.InvariantCulture;
        Changed?.Invoke();
    }

    public static string SystemLanguage() => Resolve(CultureInfo.CurrentUICulture.Name.Replace('-', '_'));

    public static string Resolve(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return SourceLanguage;
        code = code.Replace('-', '_');
        var exact = Available.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (exact != null) return exact.Code;
        var baseCode = code.Split('_')[0];
        var sameLanguage = Available.FirstOrDefault(l => l.Code.Split('_')[0].Equals(baseCode, StringComparison.OrdinalIgnoreCase));
        return sameLanguage?.Code ?? SourceLanguage;
    }

    public static string Format(string text, params (string Name, object? Value)[] args)
    {
        if (args.Length == 0) return text;
        return PlaceholderRegex().Replace(text, m =>
        {
            foreach (var (name, value) in args)
            {
                if (name != m.Groups[1].Value) continue;
                return value switch
                {
                    int or long or short => Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString("N0", Culture),
                    IFormattable f => f.ToString(null, Culture),
                    _ => value?.ToString() ?? "",
                };
            }
            return m.Value;
        });
    }

    [GeneratedRegex(@"\{([A-Za-z_][A-Za-z0-9_]*)\}")]
    private static partial Regex PlaceholderRegex();

    private static PoCatalog? LoadCatalog(string code)
    {
        using var stream = typeof(L).Assembly.GetManifestResourceStream(ResourcePrefix + code + ".po");
        return stream == null ? null : PoCatalog.Load(stream);
    }

    private static List<LanguageInfo> DiscoverLanguages()
    {
        var codes = typeof(L).Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal) && n.EndsWith(".po", StringComparison.Ordinal))
            .Select(n => n[ResourcePrefix.Length..^3]);
        var others = codes.Where(c => c != SourceLanguage)
            .Select(c => new LanguageInfo(c, LoadCatalog(c)?.HeaderValue("X-Language-Name") is { Length: > 0 } declared ? declared : NativeName(c)))
            .OrderBy(l => l.NativeName, StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreCase));
        return [new LanguageInfo(SourceLanguage, NativeName(SourceLanguage)), .. others];
    }

    private static string NativeName(string code)
    {
        var culture = TryCulture(code.Replace('_', '-'));
        var name = culture?.NativeName ?? code;
        if (culture != null && !code.Contains('_')) name = culture.Parent.Name.Length > 0 && culture.Name.Contains('-') ? culture.Parent.NativeName : culture.NativeName;
        return name.Length == 0 ? code : char.ToUpper(name[0], culture ?? CultureInfo.InvariantCulture) + name[1..];
    }

    private static CultureInfo? TryCulture(string name)
    {
        try { return CultureInfo.GetCultureInfo(name); }
        catch (CultureNotFoundException) { return null; }
    }

    internal static Assembly ResourceAssembly => typeof(L).Assembly;
}
