# ReadMyMSG

**Free and open-source reader for e-mail messages saved as `.msg` (Microsoft Outlook) and `.eml` files,
for Windows, Linux and macOS.**

[Leggi in italiano](README.it.md)

🌐 Interface languages: English · Deutsch · Español · Français · Italiano · 日本語 · 中文（简体） — [ask for another language](#translations)

ReadMyMSG opens a single message or a **whole folder of messages, subfolders included**, and lets you
**search all of them at once**. It works **offline, without installation and without sending anything to
the Internet**.

![ReadMyMSG showing a folder of messages: the list on the left, the selected message with its attachments on the right](docs/screenshots/main-en.png)

![Searching "pdf" finds the three messages with a PDF attachment](docs/screenshots/search-en.png)

<sub>The messages in the screenshots are invented examples: they are in [docs/screenshots/demo](docs/screenshots/demo).</sub>

## Features

- Open `.msg` and `.eml` files one at a time, several at once, or a whole folder (optionally with subfolders).
  Drag and drop works too.
- Message list sorted by date, with **search across all the messages**: subject, sender, recipients, text
  and attachment names. The search ignores upper/lower case and accents.
- HTML, RTF and plain-text messages, with the images included in the message.
- Details of appointments, tasks and contacts saved from Outlook.
- Attachments: open, save one by one or all together. Attached messages open in a new window.
- **Print** and **export to PDF** with no limits and no watermark.
- Internet headers of the message.
- Optional entry in the "Open with" menu of `.msg` and `.eml` files (Windows and Linux).
- Interface in **English, Italian, German, Spanish, French, Japanese and Simplified Chinese**, with a language menu (🌐) in the toolbar.
  More languages can be added by anyone: see [Translations](#translations).

## Privacy and security

E-mails contain personal data. ReadMyMSG is designed to keep them private:

- **Everything happens on your computer.** The program never sends messages, statistics or any other data
  over the network. There is no telemetry and no update check.
- **External images are blocked** until you click "Show images": downloading them could tell the sender
  that you have read the message.
- **Scripts in messages are removed and blocked**, and a strict security policy prevents the message
  from connecting to the Internet.
- **Links open only after confirmation**, showing the address of the site.
- **Attachments that can contain programs or harmful code** (`.exe`, `.js`, `.sh`, `.command`, `.html`,
  `.svg`, `.csv`, …) are never opened directly; you can still save them.
- Temporary copies of opened attachments are deleted when the program closes.
- Messages are displayed with the web component of the operating system (WebView2 on Windows, WebKit on
  macOS and Linux). On Windows, WebView2 is a Microsoft component that may contact Microsoft services by
  itself, as it does in every program that uses it; ReadMyMSG never asks it to send your messages anywhere.
- The program keeps only `settings.json` with the chosen language and, on Windows, the working folder of
  the web engine, used in private mode. No list of opened files is kept.

Found a security problem? Please report it privately as explained in [SECURITY.md](SECURITY.md).

## Installation

The program is a single self-contained package: no .NET installation is needed.

### Windows 10 and 11

1. Download `ReadMyMSG-win-x64.zip` from the [Releases](../../releases) page and extract it.
2. Start `ReadMyMSG.exe`. No installation is needed; you can also keep it on a USB stick.
3. The first time, Windows may show "Windows protected your PC", because the program does not have a paid
   digital signature. Click **More info**, then **Run anyway**. Windows does not ask again for the same file.

Messages are shown with Microsoft Edge WebView2, which is already part of Windows 11 and of updated
Windows 10 systems. If it is missing, install the free
[WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/).

### Linux (x64)

1. Install WebKitGTK, which is used to show messages:
   - Ubuntu, Debian, Linux Mint: `sudo apt install libwebkit2gtk-4.1-0`
   - Fedora: `sudo dnf install webkit2gtk4.1`
   - Arch Linux: `sudo pacman -S webkit2gtk-4.1`
   - For the Japanese or Chinese interface you also need fonts for these languages, which most desktop systems already have
     (Ubuntu and Debian: `fonts-noto-cjk`; Fedora: `google-noto-sans-cjk-fonts`; Arch Linux: `noto-fonts-cjk`).
2. Download `ReadMyMSG-linux-x64.tar.gz` from the [Releases](../../releases) page and extract it.
3. Start `ReadMyMSG` from the extracted folder.

### macOS

The macOS version is a **beta**: it is built and tested automatically, but it has not been tried yet on a real
Mac. Please [report any problem](../../issues). It needs macOS 14 (Sonoma) or later.

1. Download from the [Releases](../../releases) page `ReadMyMSG-macos-arm64.zip` (Mac with Apple processor,
   M1 or later) or `ReadMyMSG-macos-x64.zip` (Mac with Intel processor), and open it.
2. Move `ReadMyMSG.app` to the Applications folder.
3. The program is not signed by Apple, so the first time macOS refuses to open it. Open **System Settings →
   Privacy & Security**, scroll down and click **Open Anyway** next to the message about ReadMyMSG.

### Building from source

Requirements: [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
git clone <repository address>
cd ReadMyMSG
dotnet test ReadMyMSG.slnx           # run the automatic tests
dotnet run --project src/ReadMyMsg   # start the program
```

Self-contained packages: `scripts/publish-windows.cmd`, `scripts/publish-linux.sh` or, on a Mac,
`scripts/publish-macos.sh`. Published versions are built by GitHub Actions (`.github/workflows/release.yml`).

## Usage

- **Open file…** (Ctrl+O) or **Open folder…**, or drag files and folders onto the window.
  Tick **Include subfolders** before opening a folder to read its subfolders too.
- Type in **Search** (Ctrl+F) to filter the list; all the words must be present.
- Click an attachment to open it, right-click to save it. **Save attachments…** saves them all.
- **Print…** (Ctrl+P) and **Export PDF…** work on the message on screen.
- Change the language with the 🌐 button at the right of the toolbar.
- Opening more messages while ReadMyMSG is running (for example with a double-click) does not start
  the program again: they open in a new window of the program already running, or in its window if it is
  still empty. Several files opened together appear in one list.

## Translations

The interface texts are in standard gettext files (`src/ReadMyMsg.Core/Locales/*.po`), easy to translate
with Poedit or any PO editor. See the [translators' guide](CONTRIBUTING.md#translations).

Would you like ReadMyMSG in another language, or did you find a wrong or unclear text?
[Open a translation issue](../../issues/new?template=translation.yml): every request and report is read.

## Contributing

Bug reports, ideas, translations and code are welcome: see [CONTRIBUTING.md](CONTRIBUTING.md).

## Donations

ReadMyMSG is free and every feature is available to everyone. If you find it useful, you can support its
development with a voluntary donation: it does not unlock anything, and the program stays the same for
everyone.

- [Ko-fi](https://ko-fi.com/mrcabez): a one-time contribution, by card or PayPal, without registering.
- [Liberapay](https://liberapay.com/mrCabez/): a regular contribution (weekly, monthly or yearly), through a
  non-profit platform.

Contributing translations, bug reports and ideas helps just as much.

## License

ReadMyMSG is free software: you can redistribute it and/or modify it under the terms of the
[GNU General Public License](LICENSE), version 3 or (at your option) any later version.
Modified versions must remain free under the same license.

The libraries used and their licenses are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

"Microsoft" and "Outlook" are trademarks of Microsoft Corporation. ReadMyMSG is an independent project,
not affiliated with or endorsed by Microsoft; it reads `.msg` files following the publicly documented
file format.
