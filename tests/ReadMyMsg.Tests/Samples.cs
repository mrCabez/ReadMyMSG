using System.Text;
using MsgKit;
using MsgKit.Enums;
using OpenMcdf;

namespace ReadMyMsg.Tests;

public static class Samples
{
    public static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    public static Email Base(string subject) => new(new Sender("mario.rossi@example.com", "Mario Rossi"), subject)
    {
        SentOn = new DateTime(2026, 3, 15, 9, 30, 0, DateTimeKind.Utc),
    };

    public static byte[] Bytes(Email e)
    {
        using (e)
        {
            using var ms = new MemoryStream();
            e.Save(ms);
            return ms.ToArray();
        }
    }

    public static byte[] Rich()
    {
        var e = Base("Preventivo n° 42 – perché no? €");
        e.Recipients.AddTo("anna@example.com", "Anna Bianchi");
        e.Recipients.AddTo("luca@example.com", "Luca Verdi");
        e.Recipients.AddCc("ufficio@example.com", "Ufficio");
        e.Importance = MessageImportance.IMPORTANCE_HIGH;
        e.BodyText = "Versione testo";
        e.BodyHtml = """
            <html><head><style>p{color:#234}</style></head><body><h2>Buongiorno Anna,</h2>
            <p>ecco il <b>preventivo</b> richiesto: è pari a € 1.250,00.</p>
            <p>Logo: <img src="cid:logo123" width="60" height="60"></p>
            <p>Remota: <img src="https://tracker.example.com/pixel.gif" width="20" height="20"></p>
            <script>document.title='SCRIPT ESEGUITO';document.body.innerHTML='SCRIPT ESEGUITO'</script>
            <p onclick="1"><a href="https://example.com/offerta">Vedi offerta</a></p></body></html>
            """;
        e.Attachments.Add(new MemoryStream(Png), "logo.png", -1, true, "logo123");
        e.Attachments.Add(new MemoryStream(Encoding.UTF8.GetBytes("contenuto di prova àèì")), "Preventivo.txt", -1, false, "");
        e.Attachments.Add(new MemoryStream(Encoding.UTF8.GetBytes("MZ")), "fattura.pdf.exe", -1, false, "");
        return Bytes(e);
    }

    public static byte[] Plain()
    {
        var e = Base("Solo testo");
        e.Recipients.AddTo("anna@example.com");
        e.BodyText = "Ciao <b>Anna</b>,\r\nvedi https://example.com/a?b=1&c=2.\r\nMario";
        return Bytes(e);
    }

    public static byte[] RtfOnly()
    {
        var e = Base("Solo RTF");
        e.BodyRtf = @"{\rtf1\ansi\ansicpg1252\deff0{\fonttbl{\f0 Calibri;}}\f0\fs22 Testo \b grassetto\b0  citt\'e0\par}";
        return Bytes(e);
    }

    public static byte[] Appointment()
    {
        using var a = new Appointment(new Sender("mario.rossi@example.com", "Mario Rossi"), "Riunione di cantiere")
        {
            Location = "Sala A", MeetingStart = new DateTime(2026, 4, 1, 10, 0, 0), MeetingEnd = new DateTime(2026, 4, 1, 11, 0, 0),
            BodyText = "Ordine del giorno", SentOn = DateTime.UtcNow,
        };
        using var ms = new MemoryStream();
        a.Save(ms);
        return ms.ToArray();
    }

    public static byte[] Nested()
    {
        var e = Base("Messaggio contenitore");
        e.BodyText = "In allegato un messaggio";
        e.Attachments.Add(new MemoryStream([1]), "segnaposto.bin", -1, false, "");
        var outer = new MemoryStream();
        outer.Write(Bytes(e));
        outer.Position = 0;
        using (var root = RootStorage.Open(outer, StorageModeFlags.LeaveOpen))
        using (var child = RootStorage.Open(new MemoryStream(Rich())))
        {
            var att = root.OpenStorage("__attach_version1.0_#00000000");
            att.Delete("__substg1.0_37010102");
            Copy(child, att.CreateStorage("__substg1.0_3701000D"), true);
            var props = Read(att, "__properties_version1.0");
            for (var i = 8; i + 16 <= props.Length; i += 16)
            {
                var tag = BitConverter.ToUInt32(props, i);
                if (tag == 0x37050003) BitConverter.GetBytes(5).CopyTo(props, i + 8);
                if (tag == 0x37010102) { BitConverter.GetBytes(0x3701000Du).CopyTo(props, i); BitConverter.GetBytes(0xFFFFFFFFu).CopyTo(props, i + 8); BitConverter.GetBytes(1).CopyTo(props, i + 12); }
            }
            using var s = att.OpenStream("__properties_version1.0");
            s.Write(props);
        }
        return outer.ToArray();
    }

    private static byte[] Read(Storage s, string name)
    {
        using var st = s.OpenStream(name);
        var b = new byte[st.Length];
        st.ReadExactly(b);
        return b;
    }

    private static void Copy(Storage from, Storage to, bool top)
    {
        foreach (var entry in from.EnumerateEntries().ToList())
        {
            if (entry.Type == EntryType.Storage)
            {
                if (entry.Name.StartsWith("__nameid")) continue;
                Copy(from.OpenStorage(entry.Name), to.CreateStorage(entry.Name), false);
                continue;
            }
            var data = Read(from, entry.Name);
            if (top && entry.Name == "__properties_version1.0") data = [.. data[..24], .. data[32..]];
            using var st = to.CreateStream(entry.Name);
            st.Write(data);
        }
    }

    public static byte[] EmlFile() => Encoding.ASCII.GetBytes(string.Join("\r\n",
        "From: =?utf-8?Q?Nicol=C3=B2?= <nicolo@example.com>", "To: anna@example.com", "Subject: =?utf-8?B?UHJvdmEgw6g=?=",
        "Date: Mon, 16 Mar 2026 10:00:00 +0100", "MIME-Version: 1.0", "Content-Type: multipart/mixed; boundary=X", "",
        "--X", "Content-Type: text/html; charset=utf-8", "Content-Transfer-Encoding: quoted-printable", "", "<p>Citt=C3=A0</p>",
        "--X", "Content-Type: text/plain; name=note.txt", "Content-Disposition: attachment; filename=note.txt", "", "nota", "--X--", ""));
}