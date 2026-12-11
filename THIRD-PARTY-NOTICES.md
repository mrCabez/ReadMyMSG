# Third-party components

ReadMyMSG is distributed under the GNU General Public License, version 3 or later (see `LICENSE`).
It uses the following libraries, whose licenses are all compatible with the GPL-3.0.
Versions are those used by version 1.0.0.

## Included in the program

| Library | Version | License | Use |
| --- | --- | --- | --- |
| [MsgReader](https://github.com/Sicos1977/MSGReader) | 6.2.1 | MIT | Reading .msg and .eml files |
| [OpenMcdf](https://github.com/ironfede/openmcdf) | 3.4.0 | MPL-2.0 | Compound file format of .msg files (used by MsgReader) |
| [RtfPipe](https://github.com/erdomke/RtfPipe) | 2.0.7677.4303 | MIT | Converting RTF message bodies to HTML (used by MsgReader) |
| [UTF.Unknown](https://github.com/CharsetDetector/UTF-unknown) | 2.8.0 | MPL-1.1 or GPL-2.0-or-later or LGPL-2.1-or-later (used under the GPL/LGPL option) | Detecting text encodings (used by MsgReader) |
| [Microsoft.IO.RecyclableMemoryStream](https://github.com/Microsoft/Microsoft.IO.RecyclableMemoryStream) | 4.0.1 | MIT | Memory streams (used by MsgReader) |
| [Microsoft.Maui.Graphics](https://github.com/dotnet/maui) | 10.0.120 | MIT | Graphics helpers (used by MsgReader) |
| [System.Security.Cryptography.Pkcs](https://dot.net/) | 10.0.14 | MIT | Signed and encrypted messages (used by MsgReader) |
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) (Avalonia, Desktop, Themes.Fluent, Skia, Win32, X11, Native, FreeDesktop, HarfBuzz…) | 12.2.1 | MIT | User interface |
| [Avalonia.Controls.WebView](https://avaloniaui.net/) | 12.1.2 | MIT | Showing the message with the system web engine |
| Avalonia.Angle.Windows.Natives (ANGLE) | 2.1.27548 | BSD-3-Clause | Graphics on Windows |
| [SkiaSharp](https://github.com/mono/SkiaSharp) | 3.119.4 | MIT | Drawing |
| [HarfBuzzSharp](https://github.com/mono/SkiaSharp) | 8.3.1.3 | MIT | Text shaping |
| MicroCom.Runtime | 0.11.7 | MIT | Platform interop (used by Avalonia) |
| Tmds.DBus.Protocol | 0.94.1 | MIT | Desktop integration on Linux (used by Avalonia) |
| [.NET runtime](https://github.com/dotnet/runtime) | 10 | MIT | Included in the self-contained builds |

## Used only by the automatic tests (not distributed)

| Library | License |
| --- | --- |
| [MsgKit](https://github.com/Sicos1977/MsgKit) | MIT |
| [xUnit](https://github.com/xunit/xunit) | Apache-2.0 |
| [coverlet](https://github.com/coverlet-coverage/coverlet) | MIT |
| Microsoft.NET.Test.Sdk | MIT |

## Provided by the operating system (not distributed)

The message is shown by the web engine already present in the system:
Microsoft Edge WebView2 on Windows, WebKit (WKWebView) on macOS, WebKitGTK on Linux.

## How to check

The list is produced from the packages restored by `dotnet restore` (file `obj/project.assets.json`).
When a dependency is added or updated, check its license and update this file.
