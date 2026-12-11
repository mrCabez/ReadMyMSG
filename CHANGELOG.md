# Changelog

All notable changes to ReadMyMSG are listed here.
The format follows [Keep a Changelog](https://keepachangelog.com/) and versions follow
[Semantic Versioning](https://semver.org/).

## [1.0.0] - 2026-12-11

### Added
- First public version, based on a private Windows program by the same author.
- Runs on Windows and Linux, and on macOS as a beta, with the same window layout everywhere.
- Interface in English, Italian, German, Spanish, French, Japanese and Simplified Chinese, with a language menu in the toolbar.
  Translations use standard gettext `.po` files.
- Linux: "Open with" entry for `.msg` and `.eml` files.
- Only one copy of the program runs at a time: messages opened later go to a new window of the running
  program (or to its window, if still empty), which is faster and uses less memory. Several files opened
  together appear in one list. The two copies talk through a local channel reserved to the current user.
- Attachments that can run programs on macOS and Linux (`.sh`, `.command`, `.desktop`, `.AppImage`, …)
  are blocked like Windows programs.

### Changed
- The message page is protected by a Content Security Policy written in the page itself, in addition
  to the HTML cleaning; images included in the message are embedded in the page.
- The web engine runs in private mode: no browsing data is kept between sessions.
- Messages larger than about 1.5 MB are shown through a temporary file, deleted when the program closes.
- New program icon: an open book whose pages are envelopes, one of them open with a letter.
  The source drawings are `src/ReadMyMsg/Assets/ReadMyMsg.svg` and, without the letter for the 16 and 20 px
  sizes, `ReadMyMsg-small.svg`.
- Small drawn icons replace emoji symbols, which are missing on some Linux systems.
- Faster search in the message list; styles and scripts of HTML messages are no longer searched.
- The message page is prepared in the background, so the window stays responsive with large messages.
- Damaged messages show a clear "not a valid message" text instead of technical errors.
- The message area has a white background: before, messages without a background colour of their own
  were shown on black.
- `.eml` files saved with Linux and macOS line endings are read correctly: before, their text could
  appear garbled and their images missing.

### Security
- HTML cleaning runs in linear time: a crafted message can no longer freeze the program.
- The message view only accepts the page created by the program; any other navigation is blocked
  and links open only after confirmation.
- `mailto:` links keep only recipients, subject and text: parameters that could attach local files
  are removed.
- Temporary files are kept in a private folder with a random name, readable only by the user
  (important on Linux and macOS, where `/tmp` is shared).
- Folder scanning no longer follows links to other folders, which could make it loop.
- Every `<meta>` tag in a message is removed, and the cleaning can no longer be bypassed with
  quoted `>` characters or with tags split in two: a crafted message could ask to open a website
  as soon as it was shown.
- Only one "Open this link?" question is shown at a time.
- More Windows program types are blocked as attachments (`.ocx`, `.sys`, `.drv`, `.msh1`, `.iqy`,
  `.slk`, `.xlam`, …). Web pages (`.html`, `.mht`, …), SVG images and `.csv` files are no longer
  opened directly either: they can contain fake login pages, scripts or spreadsheet formulas.
  They can still be saved.
- Files that are too large are refused instead of being loaded into memory: more than 200 MB for
  .eml files (no mail service sends messages this large, and reading them needs about ten times their
  size in memory) and more than 500 MB for .msg files.
- .eml messages with more than 10 nested parts are refused at once with a clear
  message: a small crafted file could keep the program busy for minutes and use gigabytes of memory.
- In printouts and PDF files, the styles of a message can no longer hide, move or cover the header
  with subject, sender and date, nor replace it with a fake one. Page settings (`@page`) written in
  messages are ignored: some of them could block the PDF export on Linux.
- On macOS, saved and opened attachments are marked as coming from outside (`com.apple.quarantine`),
  so that macOS checks them before running them, as it does on Windows.
