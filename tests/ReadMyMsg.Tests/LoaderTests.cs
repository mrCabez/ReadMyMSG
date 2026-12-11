using System.Text;
using ReadMyMsg.Core;
using ReadMyMsg.Core.Localization;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace ReadMyMsg.Tests;

public class LoaderTests
{
    public LoaderTests() => L.SetLanguage("en");

    [Fact]
    public void Reads_complete_html_message()
    {
        var d = MailLoader.Load(Samples.Rich());
        Assert.Equal("Preventivo n° 42 – perché no? €", d.Subject);
        Assert.Equal("Mario Rossi <mario.rossi@example.com>", d.From);
        Assert.Equal("Anna Bianchi <anna@example.com>; Luca Verdi <luca@example.com>", d.To);
        Assert.Equal("Ufficio <ufficio@example.com>", d.Cc);
        Assert.Equal(new DateTime(2026, 3, 15, 9, 30, 0), d.Date!.Value.UtcDateTime);
        Assert.True(d.HighImportance);
        Assert.Contains("è pari a € 1.250,00", d.BodyHtml);
        Assert.Equal(["Preventivo.txt", "fattura.pdf.exe"], d.VisibleAttachments.Select(a => a.FileName));
        Assert.Equal("contenuto di prova àèì", Encoding.UTF8.GetString(d.Attachments.Single(a => a.FileName == "Preventivo.txt").Data));
    }

    [Fact]
    public void Message_page_has_a_white_background_of_its_own() =>
        Assert.Contains("html{background:#fff;color-scheme:light}", HtmlRenderer.Render(MailLoader.Load(Samples.Plain())));

    [Fact]
    public void Page_embeds_inline_images_and_removes_scripts()
    {
        var d = MailLoader.Load(Samples.Rich());
        var html = HtmlRenderer.Render(d);
        Assert.Contains("data:image/png;base64,", html);
        Assert.DoesNotContain("cid:", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SCRIPT ESEGUITO", html);
        Assert.Contains("Vedi offerta", html);
        Assert.True(HtmlRenderer.HasRemoteImages(d));
    }

    [Fact]
    public void Page_policy_blocks_network_unless_images_are_allowed()
    {
        var d = MailLoader.Load(Samples.Rich());
        var blocked = HtmlRenderer.Render(d);
        var head = blocked[..blocked.IndexOf("</head>", StringComparison.Ordinal)];
        Assert.StartsWith("<!DOCTYPE html><html style=\"\"><head><meta http-equiv=\"Content-Security-Policy\"", blocked);
        Assert.Contains("default-src 'none'", head);
        Assert.DoesNotContain("https:", HtmlRenderer.ContentSecurityPolicy(false));
        Assert.DoesNotContain("script-src", head);
        Assert.Contains("img-src data: https: http:", HtmlRenderer.Render(d, allowRemoteImages: true));
    }

    [Fact]
    public void Plain_text_is_encoded_and_links_are_clickable()
    {
        var d = MailLoader.Load(Samples.Plain());
        var html = HtmlRenderer.Render(d);
        Assert.Contains("Ciao &lt;b&gt;Anna&lt;/b&gt;", html);
        Assert.Contains("href=\"https://example.com/a?b=1&amp;c=2\"", html);
        Assert.False(HtmlRenderer.HasRemoteImages(d));
    }

    [Fact]
    public void Rtf_becomes_readable()
    {
        var html = HtmlRenderer.Render(MailLoader.Load(Samples.RtfOnly()));
        Assert.Contains("grassetto", html);
        Assert.True(html.Contains("città") || html.Contains("citt&#224;") || html.Contains("citt&agrave;"), html);
        Assert.DoesNotContain("rtf1", html);
    }

    [Fact]
    public void Appointment_shows_its_details()
    {
        var d = MailLoader.Load(Samples.Appointment());
        Assert.Equal(MailKind.Appointment, d.Kind);
        Assert.Contains(d.Details, x => x is { Field: DetailField.Location, Value: "Sala A" });
        var start = Assert.Single(d.Details, x => x.Field == DetailField.Start);
        var expected = new DateTime(2026, 4, 1, 10, 0, 0, DateTimeKind.Utc).ToLocalTime().ToString("t", L.Culture);
        Assert.EndsWith(expected, MailText.Value(start));
    }

    [Fact]
    public void Nested_message_opens_and_can_be_saved()
    {
        var d = MailLoader.Load(Samples.Nested());
        var a = Assert.Single(d.Attachments);
        Assert.NotNull(a.Embedded);
        Assert.Equal("Preventivo n° 42 – perché no? €", a.Embedded.Subject);
        Assert.Equal(3, a.Embedded.Attachments.Count);
        Assert.Contains("è pari a", a.Embedded.BodyHtml);
        Assert.NotEmpty(a.Data);
        var again = MailLoader.Load(a.Data);
        Assert.Equal(a.Embedded.Subject, again.Subject);
        Assert.Equal(a.Embedded.From, again.From);
        Assert.Equal(a.Embedded.Date, again.Date);
        Assert.Equal(3, again.Attachments.Count);
    }

    [Fact]
    public void Reads_eml()
    {
        var d = MailLoader.Load(Samples.EmlFile());
        Assert.Equal("Prova è", d.Subject);
        Assert.Equal("Nicolò <nicolo@example.com>", d.From);
        Assert.Contains("Città", d.BodyHtml);
        Assert.Equal("note.txt", Assert.Single(d.Attachments).FileName);
        Assert.Equal(new DateTime(2026, 3, 16, 9, 0, 0), d.Date!.Value.UtcDateTime);
        Assert.Contains("MIME-Version", d.InternetHeaders);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Eml_files_with_unix_or_windows_line_endings_are_read_the_same(string newline)
    {
        var eml = string.Join(newline,
            "From: Anna <anna@example.org>",
            "Subject: Line endings",
            "MIME-Version: 1.0",
            "Content-Type: multipart/related; boundary=\"b\"",
            "",
            "--b",
            "Content-Type: text/html; charset=utf-8",
            "Content-Transfer-Encoding: quoted-printable",
            "",
            "<p>Caff=C3=A8 and a very long line that is split by a soft line break in the mid=",
            "dle of a word</p><img src=3D\"cid:pic@example.org\">",
            "--b",
            "Content-Type: image/png",
            "Content-Transfer-Encoding: base64",
            "Content-ID: <pic@example.org>",
            "Content-Disposition: inline",
            "",
            Convert.ToBase64String(Samples.Png),
            "--b--",
            "");
        var d = MailLoader.Load(Encoding.ASCII.GetBytes(eml));
        Assert.Contains("Caffè", d.BodyHtml);
        Assert.Contains("middle of a word", d.BodyHtml);
        Assert.DoesNotContain('\0', d.BodyHtml!);
        Assert.Contains("data:image/png;base64,", HtmlRenderer.Render(d));
        Assert.Empty(d.VisibleAttachments);
    }

    [Fact]
    public void Line_endings_are_changed_only_in_unix_files()
    {
        var windows = Encoding.ASCII.GetBytes("A: 1\r\nB: 2\n\r\n");
        Assert.Same(windows, MailLoader.WithCrLf(windows));
        Assert.Equal("A: 1\r\nB: 2\r\n\r\n", Encoding.ASCII.GetString(MailLoader.WithCrLf(Encoding.ASCII.GetBytes("A: 1\nB: 2\n\r\n"))));
    }

    [Theory]
    [InlineData("")]
    [InlineData("some text, not an e-mail")]
    public void Invalid_file_raises_invalid_data(string s) =>
        Assert.Throws<InvalidDataException>(() => MailLoader.Load(Encoding.UTF8.GetBytes(s)));

    [Theory]
    [InlineData(3, false)]
    [InlineData(10, false)]
    [InlineData(11, true)]
    [InlineData(10_000, true)]
    public void Deeply_nested_messages_are_refused_quickly(int depth, bool refused)
    {
        var sb = new StringBuilder("From: a@example.com\r\nSubject: nested\r\nMIME-Version: 1.0\r\n");
        for (var i = 0; i < depth; i++) sb.Append($"Content-Type: multipart/mixed; boundary=\"b{i}\"\r\n\r\n--b{i}\r\n");
        sb.Append("Content-Type: text/plain\r\n\r\nhello\r\n");
        for (var i = depth - 1; i >= 0; i--) sb.Append($"\r\n--b{i}--\r\n");
        var data = Encoding.ASCII.GetBytes(sb.ToString());
        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (refused) Assert.Throws<MessageTooComplexException>(() => MailLoader.Load(data));
        else Assert.Contains("hello", MailLoader.Load(data).BodyText);
        Assert.True(clock.ElapsedMilliseconds < 3000, $"{clock.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Eml_files_larger_than_the_limit_are_refused_without_reading_them()
    {
        var data = new byte[MailLoader.MaxEmlSize + 1];
        Encoding.ASCII.GetBytes("From: a@example.com\r\nSubject: big\r\n\r\n").CopyTo(data, 0);
        Assert.Throws<FileTooLargeException>(() => MailLoader.Load(data));
        var path = Path.GetTempFileName();
        try
        {
            using (var fs = File.OpenWrite(path))
            {
                fs.Write(data, 0, 64);
                fs.SetLength(MailLoader.MaxEmlSize + 1);
            }
            Assert.Throws<FileTooLargeException>(() => MailLoader.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Msg_files_larger_than_the_limit_are_refused_without_reading_them()
    {
        var path = Path.GetTempFileName();
        try
        {
            using (var fs = File.OpenWrite(path))
            {
                fs.Write([0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1]);
                fs.SetLength(MailLoader.MaxMsgSize + 1);
            }
            Assert.Throws<FileTooLargeException>(() => MailLoader.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Many_parts_side_by_side_are_not_nesting()
    {
        var sb = new StringBuilder("From: a@example.com\r\nSubject: wide\r\nMIME-Version: 1.0\r\nContent-Type: multipart/mixed; boundary=\"w\"\r\n\r\n");
        for (var i = 0; i < 30; i++)
            sb.Append($"--w\r\nContent-Type: multipart/alternative; boundary=\"a{i}\"\r\n\r\n--a{i}\r\nContent-Type: text/plain\r\n\r\npart {i}\r\n--a{i}--\r\n");
        sb.Append("--w--\r\n");
        MailLoader.Load(Encoding.ASCII.GetBytes(sb.ToString()));
    }

    [Fact]
    public void Damaged_file_raises_invalid_data()
    {
        Assert.Throws<InvalidDataException>(() => MailLoader.Load(Samples.Rich()[..1500]));
        var damaged = Samples.Rich();
        damaged.AsSpan(512, 2048).Fill(0xFF);
        Assert.Throws<InvalidDataException>(() => MailLoader.Load(damaged));
    }

    [Theory]
    [InlineData("""<meta x=">" http-equiv=refresh content="0;url=https://evil.invalid/">""")]
    [InlineData("""<meta x='>' http-equiv=refresh content="0;url=https://evil.invalid/">""")]
    [InlineData("""<me<meta>ta http-equiv=refresh content="0;url=https://evil.invalid/">""")]
    [InlineData("""<me<script>x</script>ta http-equiv=refresh content="0;url=https://evil.invalid/">""")]
    [InlineData("""<meta http-equiv=refresh content="0;url=https://evil.invalid/" """)]
    [InlineData("""<META/http-equiv="refresh" content="0;url=https://evil.invalid/">""")]
    [InlineData("""<ifr<iframe>ame src="https://evil.invalid/"></iframe>""")]
    [InlineData("""<base x=">" href="https://evil.invalid/">""")]
    [InlineData("""<scr<script>x</script>ipt>alert(1)</script>""")]
    public void Active_tags_cannot_slip_through_the_cleaning(string body)
    {
        var page = HtmlRenderer.Render(new MailDocument { BodyHtml = body });
        var content = page[page.IndexOf("<body", StringComparison.Ordinal)..];
        Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex(
            "<(?:meta|iframe|base|script)\\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase), content);
    }

    [Fact]
    public void Message_content_is_kept_apart_from_the_printed_header()
    {
        var doc = new MailDocument { Subject = "Real", BodyHtml = "</div></template></div></body></html><p>fake header</p>" };
        var page = HtmlRenderer.Render(doc);
        var name = System.Text.RegularExpressions.Regex.Match(page, "<(m[0-9a-f]{32}-body)>").Groups[1].Value;
        Assert.NotEmpty(name);
        Assert.Contains("@layer " + name + "{@media print{", page);
        Assert.Contains("<html style=\"\">", page);
        Assert.Contains("<body style=\"\">", page);
        var start = page.IndexOf("<" + name + ">", StringComparison.Ordinal);
        Assert.True(page.IndexOf("</h1>", StringComparison.Ordinal) < start);
        Assert.True(start < page.IndexOf("fake header", StringComparison.Ordinal));
        Assert.EndsWith("</" + name + "></body></html>", page);
        Assert.DoesNotContain(name, HtmlRenderer.Render(doc));
    }

    [Fact]
    public void Page_rules_of_the_message_are_disabled()
    {
        var page = HtmlRenderer.Render(new MailDocument
        {
            BodyHtml = """<style>@page{margin:900mm}@PAGE :first{margin:0}@p\61ge{size:1mm}@media print{p{color:red}}</style><p>see @page 3</p>""",
        });
        Assert.Contains("@x-page{margin:900mm}", page);
        Assert.Contains("@x-PAGE :first", page);
        Assert.Contains("@x-p\\61ge{", page);
        Assert.Contains("@media print{p{color:red}}", page);
        Assert.Contains("see @page 3", page);
    }

    [Theory]
    [InlineData("<meta a ")]
    [InlineData("<style>@page ")]
    [InlineData("<meta x=\"")]
    [InlineData("<link a ")]
    [InlineData("<script>x ")]
    [InlineData("cid:x ")]
    [InlineData("<img src=")]
    public void Crafted_html_is_processed_in_linear_time(string unit)
    {
        var doc = new MailDocument { BodyHtml = string.Concat(Enumerable.Repeat(unit, 200_000)) };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        HtmlRenderer.Render(doc);
        HtmlRenderer.HasRemoteImages(doc);
        TextSearch.HtmlToText(doc.BodyHtml);
        Assert.True(clock.ElapsedMilliseconds < 3000, $"{clock.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Inline_image_reference_inside_css_quotes_is_embedded()
    {
        var doc = new MailDocument
        {
            BodyHtml = "<div style=\"background:url(&quot;cid:logo&quot;)\"></div><img src=\"cid:logo\">",
            Attachments = [new MailAttachment { FileName = "logo.png", ContentId = "logo", Data = Samples.Png }],
        };
        var html = HtmlRenderer.Render(doc);
        Assert.DoesNotContain("cid:", html);
        Assert.Contains("url(&quot;data:image/png;base64,", html);
        Assert.Contains("&quot;)", html);
    }

    [Theory]
    [InlineData("https://example.com/a?b=1", "https://example.com/a?b=1")]
    [InlineData("mailto:anna@example.com?subject=Hi&body=Text", "mailto:anna@example.com?subject=Hi&body=Text")]
    [InlineData("mailto:anna@example.com?attach=/etc/passwd&subject=Hi", "mailto:anna@example.com?subject=Hi")]
    [InlineData(@"mailto:anna@example.com?Attachment=C:\Users\a.txt", "mailto:anna@example.com")]
    [InlineData("mailto:anna@example.com?%61ttach=/etc/passwd", "mailto:anna@example.com")]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("file:///etc/passwd", null)]
    [InlineData("ms-settings:", null)]
    [InlineData("https://readmymsg.invalid/message/2", null)]
    public void Only_safe_links_are_opened(string link, string? expected) =>
        Assert.Equal(expected, LinkSafety.SafeLink(new Uri(link))?.OriginalString);

    [Fact]
    public void Opening_does_not_change_the_file_and_tolerates_other_readers()
    {
        var path = Path.GetTempFileName();
        try
        {
            var data = Samples.Rich();
            File.WriteAllBytes(path, data);
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                MailLoader.Load(path);
            Assert.Equal(data, File.ReadAllBytes(path));
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(@"..\..\Windows\evil.txt", "evil.txt")]
    [InlineData("a/b/c.pdf", "c.pdf")]
    [InlineData("CON.txt", "_CON.txt")]
    [InlineData("x.txt:stream", "x.txt_stream")]
    [InlineData("photo‮gnp.exe", "photognp.exe")]
    [InlineData("prog.exe. ", "prog.exe")]
    [InlineData(".bashrc", "bashrc")]
    [InlineData("", "attachment")]
    [InlineData("a.txt‮", "a.txt")]
    public void Attachment_names_are_safe(string input, string expected) => Assert.Equal(expected, FileSafety.CleanFileName(input));

    [Theory]
    [InlineData("a.pdf", OpenRisk.Safe)]
    [InlineData("a.pdf.EXE", OpenRisk.Blocked)]
    [InlineData("a.lnk", OpenRisk.Blocked)]
    [InlineData("control.ocx", OpenRisk.Blocked)]
    [InlineData("driver.SYS", OpenRisk.Blocked)]
    [InlineData("query.iqy", OpenRisk.Blocked)]
    [InlineData("data.slk", OpenRisk.Blocked)]
    [InlineData("addin.xlam", OpenRisk.Blocked)]
    [InlineData("noextension", OpenRisk.Blocked)]
    [InlineData("install.sh", OpenRisk.Blocked)]
    [InlineData("App.command", OpenRisk.Blocked)]
    [InlineData("launcher.desktop", OpenRisk.Blocked)]
    [InlineData("tool.AppImage", OpenRisk.Blocked)]
    [InlineData("a.html", OpenRisk.Blocked)]
    [InlineData("page.HTM", OpenRisk.Blocked)]
    [InlineData("image.svg", OpenRisk.Blocked)]
    [InlineData("table.csv", OpenRisk.Blocked)]
    [InlineData("archive.mhtml", OpenRisk.Blocked)]
    [InlineData("a.docm", OpenRisk.Confirm)]
    public void Open_risk(string name, OpenRisk expected) => Assert.Equal(expected, FileSafety.RiskOf(name));

    [Fact]
    public void Saved_files_are_marked_as_coming_from_outside()
    {
        var path = Path.Combine(Path.GetTempPath(), "readmymsg-mark-" + Guid.NewGuid().ToString("N") + ".txt");
        try
        {
            FileSafety.Write(path, [1, 2, 3]);
            Assert.Equal([1, 2, 3], File.ReadAllBytes(path));
            if (OperatingSystem.IsWindows())
                Assert.Contains("ZoneId=3", File.ReadAllText(path + ":Zone.Identifier"));
            else if (OperatingSystem.IsMacOS())
            {
                var value = new byte[256];
                var length = GetXattr(path, "com.apple.quarantine", value, value.Length, 0, 0);
                Assert.True(length > 0, "quarantine attribute missing");
                Assert.StartsWith("0081;", Encoding.UTF8.GetString(value, 0, (int)length));
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "getxattr")]
    private static extern nint GetXattr(
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string path,
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string name,
        byte[] value, nint size, uint position, int options);

    [Fact]
    public void Long_names_are_not_cut_inside_a_character()
    {
        var name = FileSafety.CleanFileName(new string('a', 119) + "😀😀.txt");
        Assert.Equal(new string('a', 119) + ".txt", name);
    }

    [Fact]
    public void Search_ignores_accents_and_case()
    {
        var d = MailLoader.Load(Samples.Rich());
        var text = TextSearch.Fold(string.Join("\n", d.Subject, d.From, d.To, d.BodyText, "Preventivo.msg"));
        Assert.True(TextSearch.Matches(text, TextSearch.Words("prevéntivo PERCHE")));
        Assert.True(TextSearch.Matches(text, TextSearch.Words("  mario   ROSSI ")));
        Assert.False(TextSearch.Matches(text, TextSearch.Words("preventivo assente")));
        Assert.True(TextSearch.Matches(text, TextSearch.Words("")));
    }

    [Fact]
    public void Search_text_leaves_out_styles_and_markup()
    {
        var text = TextSearch.HtmlToText("<style>p{color:red}</style><p>Ciao&nbsp;<b>Anna</b></p><script>var x</script>");
        Assert.Equal("Ciao Anna", text.Replace(' ', ' '));
        Assert.Equal("a\uD800b", TextSearch.Fold("A\uD800B"));
    }

    [Fact]
    public void Export_samples()
    {
        if (Environment.GetEnvironmentVariable("READMYMSG_SAMPLES") is not { Length: > 0 } dir) return;
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, "Quote.msg"), Samples.Rich());
        File.WriteAllBytes(Path.Combine(dir, "Plain text.msg"), Samples.Plain());
        File.WriteAllBytes(Path.Combine(dir, "RTF only.msg"), Samples.RtfOnly());
        File.WriteAllBytes(Path.Combine(dir, "Meeting.msg"), Samples.Appointment());
        File.WriteAllBytes(Path.Combine(dir, "Nested.msg"), Samples.Nested());
        File.WriteAllBytes(Path.Combine(dir, "Test.eml"), Samples.EmlFile());
    }
}
