# Notices

## Where this comes from

Multisim 14.2 for Mac is a modified version of
**[NI-Multisim-14-for-Linux-and-MacOS](https://github.com/ghepardoman/NI-Multisim-14-for-Linux-and-MacOS)**,
taken at commit `4b6870e` in December 2026.

- Copyright (C) 2026 Giovanni De Rosa, Lorenzo Pappalardo
- Apple silicon support: Joseph Moreno

The original and this version are licensed under the GNU General Public License,
version 3 or (at your option) any later version. The full text is in [LICENSE](LICENSE).
There is no warranty.

## What was changed

All changes were made since December 2026 by the Multisim 14.2 for Mac contributors.

`app/Resources/setup.sh` is based on the original `install.sh`:

- installs Multisim 14.2 Education Edition instead of 14.3
- only supports Macs with Apple silicon and macOS 15 or later; the Linux and Intel Mac parts were removed
- needs no Homebrew, Terminal, Python, git, Winetricks or cabextract to be installed first
- downloads and sets up Wine itself: the arm64 build on macOS 27, the x86_64 build and, if it is missing, Apple's Rosetta on macOS 15 and 26
- downloads over several connections, replaces slow ones and continues interrupted downloads
- checks the size and SHA-256 checksum of every download, and Wine's code signature
- reads NI's disc without mounting it, because its files are marked as unreadable
- installs Multisim with NI's `nipkg` instead of the graphical installer and the script that watched it
- no longer installs .NET 3.5, Microsoft Office assemblies, MDAC, WebView2, native GDI+ and MSXML, or separate Visual C++ packages
- installs .NET 4.8 without .NET 4.0 before it, from which it only takes the file `mscoree.dll`
- takes the Jet 4.0 files from Microsoft's last updates for it, because Microsoft no longer offers Jet's own setup
- creates stand-ins for the Segoe UI fonts
- gives Multisim its own name in the Dock instead of Wine's; on macOS 15 and 26 this is done by `wine-fixes.c`, which also keeps Wine from checking the signature of all its files at every start
- installs Wine's web engine on macOS 15 and 26, where Wine does not bring it along
- installs the HI-TECH C compilers without anyone having to click through their setup
- turns off the network services that NI installs for lab hardware
- leaves out Wine's driver for game controllers, which made macOS ask whether Multisim may receive keystrokes
- keeps Cmd+click from locking the mouse inside a window, which this Wine does for games
- corrects what Wine gets wrong about Multisim's windows, menus and texts, with `multisim-fixes.cs`
- keeps the memory of a circuit for a moment after it is closed, also with `multisim-fixes.cs`; Multisim still uses it then, and in Wine that could end Multisim with an error
- has Multisim update its buttons and windows only a few times a second while a circuit runs, also with `multisim-fixes.cs`; in Wine these updates took so long that no time was left for the circuit
- has Multisim's circuit engine calculate with the math functions that .NET brings along, also with `multisim-fixes.cs`; Wine's own are slow, especially with Rosetta
- sets the engine's tolerance ABSTOL to 1e-10 instead of 1e-12 for interactive simulations of circuits without their own value, also with `multisim-fixes.cs`; otherwise a circuit with several LEDs can freeze when a switch is flipped
- lets the engine take steps of up to 0.01 seconds in interactive simulations of 8051 and PIC circuits without signal sources, unless TMAX is set, also with `multisim-fixes.cs`; with Multisim's default of 0.00001 seconds they run about 200 times too slowly
- keeps NI's licence check from searching the local network for licence dongles, which cannot be used here and made every start six seconds longer
- scales the two pictures behind NI's licence window once instead of forty times, also with `multisim-fixes.cs`; in Wine that made the window appear up to 12 seconds later
- starts over by itself if a Windows installer hangs
- has Wine write down where a crash happened, for the app's report
- deletes the copies that NI's and Microsoft's installers keep of themselves, and has macOS keep Wine and the Windows environment compressed
- can uninstall everything it installed except Rosetta, which other programs may use, and deletes nothing else
- reports its progress to the app

Removed from the original: the scripts for Multisim 14.0, including a download of a
licence activator, and the app icon.

Everything else (the app, `hitech.cs`, `multisim-fixes.cs`, `wine-fixes.c`,
`standin-font.pl`, `build.sh`, the tools, the icon and the documentation) is new and
under the same licence.

## What the app downloads

None of this is part of this repository or of the disk image. Each program comes from
the address in `setup.sh` and has its own licence:

| Program | From | Licence |
|---|---|---|
| NI Multisim 14.2 Education Edition, with the HI-TECH C compilers | ni.com | [NI](https://www.ni.com/en/about-ni/legal/software-license-agreement.html), Microchip and HI-TECH |
| .NET Framework 4 and 4.8 | microsoft.com | [Microsoft](https://dotnet.microsoft.com/en-us/dotnet_library_license.htm) |
| Jet 4.0, from its updates KB950749 and KB837001 | windowsupdate.com (Microsoft) | Microsoft |
| Wine Gecko 2.47.4, only on macOS 15 and 26 | winehq.org | [MPL-2.0](https://www.mozilla.org/en-US/MPL/2.0/) |
| Rosetta, only on macOS 15 and 26 and if it is missing | Apple, through macOS | [Apple](https://www.apple.com/legal/sla/) |
| MetalSharp Wine 17.0 | github.com | [AGPL-3.0, LGPL-2.1 and others](https://github.com/metalsharp/MetalSharp-Wine/blob/v17.0/docs/LICENSES.md) |

The stand-in fonts are made on your Mac from Wine's own Tahoma (LGPL-2.1 or later).

## Trademarks

Multisim and NI are trademarks of National Instruments Corporation. Microsoft, Windows
and .NET are trademarks of the Microsoft group of companies. Apple, Mac and macOS are
trademarks of Apple Inc. This project is not affiliated with, endorsed or sponsored by
any of them.
