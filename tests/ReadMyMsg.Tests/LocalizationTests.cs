using System.Text.RegularExpressions;
using ReadMyMsg.Core;
using ReadMyMsg.Core.Localization;
using ReadMyMsg.Tools;

namespace ReadMyMsg.Tests;

public class LocalizationTests : IDisposable
{
    public void Dispose() => L.SetLanguage("en");

    [Theory]
    [InlineData("nplurals=2; plural=(n != 1);", new long[] { 0, 1, 2, 5 }, new[] { 1, 0, 1, 1 })]
    [InlineData("nplurals=2; plural=(n > 1);", new long[] { 0, 1, 2, 5 }, new[] { 0, 0, 1, 1 })]
    [InlineData("nplurals=3; plural=(n==1 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);",
        new long[] { 1, 2, 4, 5, 12, 22, 25, 101 }, new[] { 0, 1, 1, 2, 2, 1, 2, 2 })]
    [InlineData("nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);",
        new long[] { 1, 21, 11, 2, 3, 12, 5, 111 }, new[] { 0, 0, 2, 1, 1, 2, 2, 2 })]
    [InlineData("nplurals=6; plural=(n==0 ? 0 : n==1 ? 1 : n==2 ? 2 : n%100>=3 && n%100<=10 ? 3 : n%100>=11 ? 4 : 5);",
        new long[] { 0, 1, 2, 3, 11, 100 }, new[] { 0, 1, 2, 3, 4, 5 })]
    [InlineData("nplurals=1; plural=0;", new long[] { 0, 1, 7 }, new[] { 0, 0, 0 })]
    public void Plural_rules_match_gettext(string header, long[] numbers, int[] expected)
    {
        var rule = PluralRule.Parse(header);
        Assert.Equal(expected, numbers.Select(rule.IndexFor));
    }

    [Theory]
    [InlineData("nplurals=2; plural=n !=;")]
    [InlineData("plural=(n != 1);")]
    [InlineData("nplurals=2; plural=(n != 1;")]
    public void Invalid_plural_rules_are_rejected(string header) => Assert.Throws<FormatException>(() => PluralRule.Parse(header));

    [Fact]
    public void Po_parser_reads_context_plurals_escapes_and_comments()
    {
        var po = PoCatalog.Parse("""
            # Translator note
            msgid ""
            msgstr ""
            "Language: xx\n"
            "Plural-Forms: nplurals=2; plural=(n > 1);\n"

            #. Extracted note
            #: src/File.cs
            #, fuzzy
            msgctxt "message field"
            msgid "To"
            msgstr "À"

            msgid "{count} file"
            msgid_plural "{count} files"
            msgstr[0] "{count} fichier"
            msgstr[1] "{count} fichiers"

            msgid ""
            "Two\n"
            "lines \"quoted\""
            msgstr "Deux\nlignes « citées »"
            msgid "Untranslated"
            msgstr ""

            #~ msgid "Old"
            #~ msgstr "Ancien"
            """);
        Assert.Equal("xx", po.HeaderValue("Language"));
        Assert.Equal("À", po.Find("message field", "To"));
        Assert.Null(po.Find(null, "To"));
        Assert.Equal("{count} fichier", po.Find(null, "{count} file", 1));
        Assert.Equal("{count} fichier", po.Find(null, "{count} file", 0));
        Assert.Equal("{count} fichiers", po.Find(null, "{count} file", 2));
        Assert.Equal("Deux\nlignes « citées »", po.Find(null, "Two\nlines \"quoted\""));
        Assert.Null(po.Find(null, "Untranslated"));
        Assert.Null(po.Find(null, "Old"));
        var to = po.Entries.Single(e => e.Id == "To");
        Assert.True(to.IsFuzzy);
        Assert.Equal(["Extracted note"], to.ExtractedComments);
        Assert.Equal(["src/File.cs"], to.References);
    }

    [Fact]
    public void Named_placeholders_and_numbers_follow_the_language()
    {
        L.SetLanguage("it");
        Assert.Equal("1.234 messaggi", L.N("{count} message", "{count} messages", 1234));
        Assert.Equal("1 messaggio", L.N("{count} message", "{count} messages", 1));
        Assert.Equal("Apri file…", L.T("Open file…"));
        Assert.Equal("A", L.TC("message field", "To"));
        Assert.Equal("Allegato: a.pdf", L.T("Attachment: {name}", ("name", "a.pdf")));
        Assert.Equal("{unknown} stays", L.Format("{unknown} stays", ("name", "x")));
        L.SetLanguage("en");
        Assert.Equal("1,234 messages", L.N("{count} message", "{count} messages", 1234));
        Assert.Equal("Text not in the catalog", L.T("Text not in the catalog"));
    }

    [Theory]
    [InlineData("it_IT", "it")]
    [InlineData("de-AT", "de")]
    [InlineData("fr_CA", "fr")]
    [InlineData("xx", "en")]
    [InlineData(null, "en")]
    [InlineData("", "en")]
    public void Unknown_languages_fall_back_sensibly(string? code, string expected) => Assert.Equal(expected, L.Resolve(code));

    [Fact]
    public void Language_menu_shows_native_names_with_english_first()
    {
        Assert.Equal("en", L.Available[0].Code);
        var names = L.Available.ToDictionary(l => l.Code, l => l.NativeName);
        Assert.Equal("English", names["en"]);
        Assert.Equal("Italiano", names["it"]);
        Assert.Equal("Deutsch", names["de"]);
        Assert.Equal("Español", names["es"]);
        Assert.Equal("Français", names["fr"]);
        Assert.Equal("日本語", names["ja"]);
        Assert.Equal("简体中文", names["zh_Hans"]);
    }

    [Theory]
    [InlineData("ja", "Yu Gothic UI")]
    [InlineData("zh_Hans", "Microsoft YaHei UI")]
    public void Chinese_and_japanese_use_fonts_of_their_own_language(string language, string windowsFont)
    {
        Assert.StartsWith(windowsFont, LanguageFonts.For(language));
        L.SetLanguage(language);
        Assert.Contains($"lang=\"{language.Replace('_', '-')}\"", HtmlRenderer.Render(MailLoader.Load(Samples.Rich())));
    }

    [Fact]
    public void Other_languages_keep_the_default_font()
    {
        foreach (var language in L.Available.Select(l => l.Code).Where(c => c is not "ja" and not "zh_Hans"))
            Assert.Null(LanguageFonts.For(language));
    }

    [Fact]
    public void Every_translation_declares_the_name_of_its_language()
    {
        var files = Directory.GetFiles(Locales, "*.po");
        Assert.NotEmpty(files);
        foreach (var file in files)
            Assert.Matches(@"(?m)^""X-Language-Name: [^\\""]+\\n""$", File.ReadAllText(file));
    }

    [Fact]
    public void Dates_follow_the_language()
    {
        var date = new DateTimeOffset(2026, 3, 15, 9, 30, 0, TimeSpan.Zero);
        L.SetLanguage("it");
        Assert.Contains("marzo", MailText.LongDate(date));
        L.SetLanguage("de");
        Assert.Contains("März", MailText.LongDate(date));
        L.SetLanguage("en");
        Assert.Contains("March", MailText.LongDate(date));
    }

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "ReadMyMSG.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repository root not found");
    }

    private static string Locales => Path.Combine(RepositoryRoot(), "src", "ReadMyMsg.Core", "Locales");

    public static TheoryData<string> PoFiles()
    {
        var data = new TheoryData<string>();
        foreach (var f in Directory.GetFiles(Locales, "*.po").Order(StringComparer.Ordinal)) data.Add(Path.GetFileName(f));
        return data;
    }

    [Fact]
    public void Template_is_up_to_date_with_the_code()
    {
        var actual = File.ReadAllText(Path.Combine(Locales, "readmymsg.pot")).Replace("\r\n", "\n");
        var entries = StringExtractor.Extract(Path.Combine(RepositoryRoot(), "src"));
        PoWriter.KeepNotes(entries, actual);
        var expected = PoWriter.WritePot(entries);
        Assert.True(expected == actual, "The translation template is out of date: run  dotnet run --project tools/UpdatePot");
    }

    [Theory]
    [MemberData(nameof(PoFiles))]
    public void Translation_file_is_complete_and_keeps_placeholders(string file)
    {
        var pot = PoCatalog.Parse(File.ReadAllText(Path.Combine(Locales, "readmymsg.pot")));
        var po = PoCatalog.Parse(File.ReadAllText(Path.Combine(Locales, file)));
        Assert.NotNull(po.HeaderValue("Plural-Forms"));
        var problems = new List<string>();
        foreach (var t in pot.Entries)
        {
            var e = po.Entries.FirstOrDefault(x => !x.IsObsolete && x.Key == t.Key);
            if (e == null) { problems.Add($"missing: {t.Id}"); continue; }
            if (t.IdPlural != null && e.Translations.Count != po.PluralRule.Count)
                problems.Add($"{e.Translations.Count} plural forms instead of {po.PluralRule.Count}: {t.Id}");
            var source = Placeholders(t.Id + t.IdPlural);
            foreach (var translation in e.Translations.Where(s => s.Length > 0))
            {
                var used = Placeholders(translation);
                if (!used.SetEquals(source) && !(t.IdPlural != null && source.Except(used).All(p => p == "{count}") && used.IsSubsetOf(source)))
                    problems.Add($"placeholders {string.Join(",", used)} instead of {string.Join(",", source)}: {t.Id}");
            }
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    private static HashSet<string> Placeholders(string s) =>
        StringExtractor.PlaceholderRegex().Matches(s).Select(m => m.Value).ToHashSet();
}
