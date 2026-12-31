<div align="center">

<img src="docs/icon.png" width="128" alt="">

# Multisim 14.2 for Mac

NI Multisim 14.2 on Macs with Apple silicon.<br>
The last version with the 8051, 8052 and PIC microcontrollers.

<img src="https://img.shields.io/badge/macOS-15_or_newer-2F8F95?logo=apple&logoColor=white" alt="macOS 15 or newer"> <img src="https://img.shields.io/badge/chip-M1_or_newer-2F8F95" alt="M1 or newer"> <img src="https://img.shields.io/badge/licence-GPL_v3-2F8F95" alt="GPL v3">

<a href="https://github.com/oblivion37/multisim-14.2-macos/releases/latest/download/Multisim-14.2-for-Mac.dmg"><img src="docs/download.svg" width="300" alt="Download for Mac"></a>

</div>

<p align="center"><img src="docs/multisim.png" width="860" alt="An 8051 circuit running in Multisim 14.2 on a Mac"></p>

> [!NOTE]
> Unofficial, not made or supported by NI. The app downloads Multisim from NI's website. You need your own licence from NI, or you can use their 7-day trial.

## Requirements

| Mac | macOS | Free space |
| :-: | :-: | :-: |
| M1 or newer | 15 or newer | 18 GB |

## Install

<table>
<tr>
<td width="45%">

**1. Drag it to Applications**

[Download the DMG](https://github.com/oblivion37/multisim-14.2-macos/releases/latest/download/Multisim-14.2-for-Mac.dmg), open it and drag the app to Applications.

</td>
<td><img src="docs/step-1.png" alt="The DMG window"></td>
</tr>
<tr>
<td>

**2. Allow it**

Open the app. macOS blocks it, so click Done. Then go to System Settings > Privacy & Security and click Open Anyway.

</td>
<td><img src="docs/step-2.png" alt="The Open Anyway button in System Settings"></td>
</tr>
<tr>
<td>

**3. Click Install**

Accept the licence terms first. The installation takes 10 to 20 minutes plus the download.

</td>
<td><img src="docs/step-3.png" alt="The setup window"></td>
</tr>
</table>

## Use

<p align="center"><img src="docs/start.png" width="640" alt="The start window with the Open Multisim button"></p>

Click Open Multisim. The first time, allow access to Documents and Desktop. In NI's licence window, click Activate, or Evaluate and then No for the trial.

**8051 and PIC:** in Simulate > Analyses and simulation > Interactive Simulation, tick Maximum time step (TMAX) and enter `0.01`. Otherwise the circuit runs very slowly.

**Update:** close Multisim, [download the new version](https://github.com/oblivion37/multisim-14.2-macos/releases/latest/download/Multisim-14.2-for-Mac.dmg) and replace the app in Applications. macOS asks for Open Anyway again.

**Uninstall:** click Uninstall in the start window. Your circuits in Documents stay.

**Problems:** click Create Report in the start window and add the file to a [new issue](https://github.com/oblivion37/multisim-14.2-macos/issues/new/choose). Issues are public, so read the report first.

<details>
<summary><b>How it works and how to build it</b></summary>

<br>

The app runs the Windows version of Multisim with [MetalSharp Wine](https://github.com/metalsharp/MetalSharp-Wine). [NOTICE.md](NOTICE.md) lists everything it downloads and changes. On macOS 15 and 26 it also installs Apple's Rosetta, which stays on the Mac after uninstalling.

To build it, install Apple's Command Line Tools (`xcode-select --install`) and run:

```bash
git clone https://github.com/oblivion37/multisim-14.2-macos
cd multisim-14.2-macos
./build.sh
```

</details>

## Credits

Based on [NI-Multisim-14-for-Linux-and-MacOS](https://github.com/ghepardoman/NI-Multisim-14-for-Linux-and-MacOS) by [Giovanni De Rosa](https://github.com/ghepardoman) and [Lorenzo Pappalardo](https://github.com/Lobbo4). [Joseph Moreno](https://github.com/josephmoresena) added the Apple silicon support. Their project installs Multisim 14.3 and also works on Linux and Intel Macs. What was changed here is listed in [NOTICE.md](NOTICE.md).

It also uses [Wine](https://www.winehq.org), [FEX](https://github.com/FEX-Emu/FEX) and steps from [Winetricks](https://github.com/Winetricks/winetricks).

## Licence

[GPL v3](LICENSE) or later, without any warranty. The programs that the app downloads have their own licences. Multisim is a trademark of National Instruments. This project is not affiliated with, endorsed by, or sponsored by National Instruments.
