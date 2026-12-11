# Contributing to ReadMyMSG

Thank you for helping! Every contribution is welcome: bug reports, ideas, translations, documentation
and code.

## Ground rules

- **Never attach real e-mails** to issues or pull requests: they contain personal data. If a message is not
  shown correctly, describe the problem or create a similar test message with invented content.
- All code must be **written from scratch** or come from libraries with a license compatible with the
  GPL-3.0. Do not copy code, icons or texts from commercial programs.
- The program must keep working **offline**: no feature may send data over the network.
- Be kind and patient: this project is run by volunteers.

## Reporting a bug

For a **security problem**, do not open an issue: follow [SECURITY.md](SECURITY.md).
For other bugs, open an issue and include:

- operating system and version (for example Windows 11, Ubuntu 24.04);
- ReadMyMSG version;
- what you did, what you expected and what happened instead;
- for display problems, a screenshot **with personal data hidden**.

## Translations

The interface is translated with standard **gettext** files, the format used by Poedit, Lokalize
and most translation tools.

| File | Content |
| --- | --- |
| `src/ReadMyMsg.Core/Locales/readmymsg.pot` | Template with all the English texts, generated from the code. Only the notes for translators (`#.` lines) are written by hand. |
| `src/ReadMyMsg.Core/Locales/<code>.po` | One file per language, for example `it.po`, `de.po`, `pt_BR.po`. |

English is the source language. A language appears in the 🌐 menu as soon as its `.po` file exists.

### Asking for a language or reporting a translation error

Use the [translation issue form](../../issues/new?template=translation.yml). You do not need to know
anything about PO files: write the text as you see it, where it appears and what it should say.
A request for a new language is welcome even if you cannot translate it yourself.

### Translating with a PO editor

1. Copy the `.po` file of your language (or create it as described below) and open it with Poedit or a
   similar editor.
2. Translate the texts and send the file in a pull request or attach it to an issue.

### Things to know

- **Placeholders** such as `{count}`, `{name}`, `{path}` are replaced by the program. Keep them exactly as
  they are (you may move them in the sentence). The automatic tests check that no placeholder is lost
  or invented.
- **Plurals**: texts with `msgid_plural` have one form for each plural form of your language, as defined
  by the `Plural-Forms` line of the file header (for example 3 forms in Polish).
  In plural forms you may leave out `{count}` if your language says "one message" instead of "1 message".
- **Context** (`msgctxt`): short words such as "To" or "Date" have a context ("message field") that tells
  where they appear.
- **Notes for translators** (`#.` lines) explain ambiguous texts.
- **`fuzzy` entries** are drafts that need review. The program shows them anyway (a draft is better than
  English for most users), but a translator should check them and remove the `fuzzy` mark.
  The German, Spanish and French translations started as drafts and need review by native speakers.
  The Japanese and Simplified Chinese translations have not yet been reviewed by native speakers.
- Use the typographic conventions of your language (quotation marks, spaces before punctuation, …).
- The texts `…` at the end of a command mean that a window will open: keep them.
- **Chinese, Japanese and Korean** share many characters that are drawn differently in each language, so
  the program must use fonts made for your language. The list of fonts for each of these languages is in
  `src/ReadMyMsg.Core/Localization/LanguageFonts.cs`: a new language of this group needs its own line there.

### Adding a language

1. Copy `readmymsg.pot` to `<code>.po` in the same folder, where `<code>` is the language code
   (`pt`, `pt_BR`, `nl`, …).
2. In the header set `Language: <code>`, the correct `Plural-Forms` line for your language (Poedit fills
   it in automatically) and `X-Language-Name:` with the name of the language written in the language
   itself, as it should appear in the menu (for example `X-Language-Name: Nederlands`).
3. Translate, then run `dotnet test ReadMyMSG.slnx` to check the file.

The name in the menu comes from `X-Language-Name`, so it is the same on every system.

## Code

Requirements: [.NET SDK 10](https://dotnet.microsoft.com/download). On Linux, also WebKitGTK
(`libwebkit2gtk-4.1-0`).

```bash
dotnet test ReadMyMSG.slnx           # automatic tests
dotnet run --project src/ReadMyMsg   # start the program
```

### Project structure

| Folder | Content |
| --- | --- |
| `src/ReadMyMsg.Core` | Reading messages, building the message page, file safety, translations. No user interface: works on every system. |
| `src/ReadMyMsg` | The window (Avalonia), with the same layout on Windows, Linux and macOS. |
| `tests/ReadMyMsg.Tests` | Automatic tests. Test messages are generated in memory: no real e-mail is stored. |
| `tools/UpdatePot` | Extracts the texts to translate from the code. |

### Texts in the code

- Never write user-visible text directly: use `L.T("Text")`, `L.TC("context", "Text")` for short words,
  or `L.N("{count} file", "{count} files", n)` for plurals.
- Use **named placeholders**: `L.T("Saved: {path}", ("path", path))`, never string concatenation inside
  a sentence (word order differs between languages).
- After adding or changing texts, run:

  ```bash
  dotnet run --project tools/UpdatePot
  ```

  It updates `readmymsg.pot` and adds the new texts to every `.po` file. The tests fail if you forget it.
- When a text is ambiguous, add a note for translators in `readmymsg.pot`: a `#.` line just above
  its `msgid`. The tool keeps these notes and copies them into every `.po` file.
- The source code has no comments: names of classes, methods and variables should explain the code.

### Security of the message view

The message page is protected in two ways: the HTML is cleaned (`HtmlRenderer`), and a Content Security
Policy written in the page blocks scripts and network access. Changes to these parts need a test.

### Pull requests

- One topic per pull request, with a short description of why.
- Code and names in English, no comments in the code.
- `dotnet test ReadMyMSG.slnx` must pass.
- Do not change the layout of the window without discussing it in an issue first.

By contributing you agree that your contribution is distributed under the GPL-3.0-or-later license of
the project.
