# Edifier MR Volume

English · [简体中文](README.zh-CN.md)

A small Windows app that shows the volume of Edifier MR studio monitors as a number in the
taskbar, and changes it together with their sound mode, equalizer and acoustic tuning.

![The speaker volume, 3, as a number in the taskbar](docs/images/tray.png)

![The panel: sound mode, volume and mute](docs/images/flyout.png)

It talks to the speakers over Bluetooth LE, like Edifier's ConneX phone app. So it works with any
audio input, and it doesn't touch the Windows volume.

> [!IMPORTANT]
> This is an independent project. It is made for Edifier speakers, but it is not affiliated
> with, endorsed by or supported by Edifier.

## Install

You need Windows 10 2004 or later, on x64 or Arm. The speakers don't have to be paired with the PC.

### Installer

Download `edifier-mr-volume-vX.Y.Z-win-x64-setup.exe` (on Arm: `-win-arm64-setup.exe`) from
[Releases](https://github.com/tomcoolpxl/edifier-mr-volume/releases) and run it. It needs no admin
rights. To remove the app, use Installed apps in Windows' settings.

### Scoop

```powershell
scoop bucket add tomcoolpxl https://github.com/tomcoolpxl/scoop-bucket
scoop install edifier-mr-volume
```

### Portable

Download `edifier-mr-volume-vX.Y.Z-win-x64.zip` (on Arm: `-win-arm64.zip`) from the same page,
unpack it anywhere and run `EdifierMrVolume.exe`. To remove it, turn off **Start with Windows**,
choose **Exit**, and delete its folder and `%LOCALAPPDATA%\EdifierMrVolume`, where the app keeps
its settings and log.

## Use

### The number in the taskbar

The number is the volume, from 0 to 30. It follows the knob on the speaker. Scroll over it to change
the volume, and click it to open the panel. Right-click it for the menu: **Open**, **Turn off
speakers**, **Connect to speaker**, **Start with Windows** and **Exit**.

With the keyboard, press Win+B, go to the number with the arrow keys, and press Enter for the panel
or Shift+F10 for the menu.

### The panel

The panel has the sound modes **Monitor**, **Music** and **Custom**, the volume, mute, and a button
that turns the speakers off. The light next to the modes has the colour of the light on the speaker:
red for Monitor, green for Music, white for Custom. Click it for the next mode. The arrow keys change
the volume, and Esc closes the panel.

After the speakers were off, or the PC was asleep, the app connects again by itself.

### Settings

The gear in the panel opens the settings.

<img src="docs/images/settings.png" alt="Settings" width="320">

#### Panel

**Language** switches between German, English, Spanish, French, Brazilian Portuguese and Simplified
Chinese at once. **Follow system (Auto)** takes the language of Windows when the app has it, and
English otherwise. Any Portuguese Windows gets the Brazilian texts.

**Auto-open panel** shows the panel for a moment when you turn the knob. Over a full-screen video or
game it shows a small volume bar instead; click the bar to hide it. This is off by default.

#### Volume

**Volume limit** is the highest volume the app sets, 24 unless you change it. The knob on the speaker
is not limited. **Start volume** sets a volume when the app first connects after it starts. It is off
by default.

**Keyboard shortcuts** work in any app: Ctrl+Alt+Up and Ctrl+Alt+Down change the volume, and
Ctrl+Alt+M mutes. You can choose other keys to hold. They are off by default.

#### Sound

**Equalizer** has three presets, **Deep bass**, **Balanced** and **Deep + balanced**, and **Your
curve**, where you set the bands yourself. **Base sound** chooses whether the curve builds on
**Monitor** or **Music**. The equalizer is heard in Custom mode, so choosing a curve or base sound
switches to that mode. **Reset flat** sets all bands of your curve to 0. The button then reads
**Undo** and puts your curve back, until you change the equalizer again or close the panel.

**Acoustic tuning** fits the sound to the place where the speakers stand. **Low-cut quick preset** has
three choices: **Full bass**, **Tighter bass** and **Light bass**. Open **Advanced** for the exact
low cut: a frequency from 20 to 100 Hz, a slope of 6, 12, 18 or 24 dB per octave, and a drawing of
the curve. When these match none of the three choices, the preset reads **Custom**. **Acoustic
space** lowers the bass by up to 4 dB for speakers near a wall or in a corner. **Desktop control** is
for speakers on a desk.

#### Speaker

This part shows only the settings that the connected speaker reports it has, and it is not there when
the speaker reports none. **Audio channel** says on which side the main speaker stands. **HD audio
codec (LDAC)** is off, 44.1 / 48 kHz or 96 kHz. **Prompt tone** turns the speaker's own sounds on or
off. **Bluetooth name** gives the speaker another name, which it uses after you restart it.

#### Power

**Turn off when the PC sleeps** is off by default. The speakers go on again only with their own power
button. **Power saving** is the speakers' own standby after 15 minutes without sound. Not every
speaker lets an app change it. The app then says how to do it with the knob.

#### Connection

**Connect to speaker** holds the connection; turn it off to use the ConneX app. **Start with Windows**
starts the app when you sign in. **AI assistants (MCP)** is explained below. **Diagnostics** shows the
connection details, with **Reconnect** and **Open log**.

### AI assistants (MCP)

An AI app that speaks the [Model Context Protocol](https://modelcontextprotocol.io) can read and
change the speaker settings: "set my speakers to 12", "switch to Music mode". Turn on **AI assistants
(MCP)** in the settings, and add this app to the AI app as a local (stdio) MCP server. The settings
show the exact command, with a **Copy** button.

For Claude Code:

```powershell
claude mcp add edifier-mr --scope user -- "<folder>\EdifierMrVolume.exe" --mcp
```

For Claude Desktop, VS Code and others, the command is `<folder>\EdifierMrVolume.exe` and the argument
is `--mcp`. Here `<folder>` is the folder the app is in.

The tools are `get_status`, `set_volume`, `change_volume`, `set_mute`, `set_sound_mode`,
`set_equalizer_preset`, `set_custom_equalizer`, `set_room` (the Acoustic tuning panel),
`set_power_saving` and `power_off`. The volume limit holds for them too. The app must be running:
`--mcp` only passes messages to it, over a named pipe that only your Windows account can open.

### Command line

`EdifierMrVolume.exe --show` opens the panel, and `EdifierMrVolume.exe --exit` closes the running app.

## Supported speakers

| Model | Tested |
| --- | --- |
| MR4.5 | Yes, by the owner of this project (firmware 1.0.0) |
| MR5BT, sold in China | Yes, by [will86863](https://github.com/will86863), who added it (firmware 1.0.3) |
| MR3 | Not with this app. Other projects found the same protocol on an MR3 (see Credits). |
| MR5 | Not with this app. Its volume messages, recorded by another project, are the same. |
| MR4.5 and MR5 with the 8625 DSP | No |

The untested models should work. If you have one, please
[say how it went](https://github.com/tomcoolpxl/edifier-mr-volume/issues).

## Troubleshooting

### There is no number in the taskbar

Windows hides new icons. Turn it on under Settings › Personalization › Taskbar › Other system tray
icons. On Windows 10 that is Settings › Personalization › Taskbar › Select which icons appear on the
taskbar. The app shows this hint the first time it starts.

### Speaker not found, or the phone app can't connect

The speakers accept one control connection at a time. Close ConneX on your phone to use this app. To
use ConneX, turn off **Connect to speaker** here.

### The PC's Bluetooth adapter stopped responding

Some USB Bluetooth adapters stop answering Windows now and then. They still see the speaker but can't
connect to it, and Windows logs "A command sent to the adapter has timed out" (BTHUSB event 3). The
app then turns Bluetooth off and on, at most every 30 minutes. That drops other Bluetooth devices for
a few seconds. If it stays stuck, unplug the adapter and plug it back in.

## Build and contribute

You need the .NET 11 SDK, and Visual Studio's "Desktop development with C++" workload to publish. The
app targets .NET 10 and uses WinUI 3 (Windows App SDK 2) and
[H.NotifyIcon](https://github.com/HavenDV/H.NotifyIcon).

```powershell
dotnet test tests/EdifierMrVolume.Core.Tests                  # protocol tests
dotnet build src/EdifierMrVolume/EdifierMrVolume.csproj -p:Platform=x64
.\tools\install.ps1                                           # publish, install and start
```

Only one copy runs at a time, so close the installed one before you start another.

The app runs all day, so it is compiled ahead of time with Native AOT: it starts faster and uses less
CPU and memory than a normal .NET build. The measurements are in
[docs/NATIVE-AOT.md](docs/NATIVE-AOT.md).

Start with [CONTRIBUTING.md](CONTRIBUTING.md). [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) says how
the code is laid out, [docs/PROTOCOL.md](docs/PROTOCOL.md) lists the Bluetooth commands, and
[docs/RELEASING.md](docs/RELEASING.md) has the commit style and the release routine. For a security
problem, see [SECURITY.md](SECURITY.md).

## Credits

The protocol comes from these MIT-licensed projects:

- [D4n13l3k00/EdifierControl](https://github.com/D4n13l3k00/EdifierControl): MR4.5 and MR3 IDs, the volume reply, commands, EQ layouts, acoustic tuning values
- [Saikomantisu/omarchy-edifier-mr3](https://github.com/Saikomantisu/omarchy-edifier-mr3): MR3 service, sound mode and EQ
- [Devis99/omarchy-edifier-mr5](https://github.com/Devis99/omarchy-edifier-mr5): packet format, commands, acoustic tuning layout
- [68776877/Edifier-IR-remote](https://github.com/68776877/Edifier-IR-remote): MR5 captures
- [kralonur/edifier-speakers-ble](https://github.com/kralonur/edifier-speakers-ble): the feature list, M90 and M60 captures
- [ximmmi/timbre](https://github.com/ximmmi/timbre): the feature list, audio decoding values
- [wh201906/mEDIFIER](https://github.com/wh201906/mEDIFIER): the shutdown-timer commands

The power-saving commands were found with this project's own probe. MR5BT support, the exact low cut,
the Speaker settings and the Chinese texts were added by [will86863](https://github.com/will86863).
The release process follows [cash](https://github.com/tomcoolpxl/cash).

## License

[MIT](LICENSE). The licences of the libraries it uses are in
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
