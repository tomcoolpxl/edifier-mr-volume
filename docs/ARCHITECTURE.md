# Architecture

A map of the code, for anyone who wants to change it. The app is small: about 4,400 lines of C#
and XAML in two projects.

## Overview

Edifier MR speakers have a Bluetooth LE control service, the one Edifier's ConneX phone app
uses. The app keeps one connection to it, shows the volume as a number in the taskbar, and sends
a command when you change something. Everything runs in one process, as the signed-in user. There
is no service, driver or background task.

```text
 Speakers  <-- Bluetooth LE -->  SpeakerConnection  -- events -->  App  -->  taskbar number
 (MR4.5,                         (Core, background                  |        panel, settings
  MR3, MR5)                       loop)                <-- requests -+
```

## Projects

| Project | What it holds |
| --- | --- |
| `src/EdifierMrVolume.Core` | The protocol and the connection. No UI, so it can be tested on its own. |
| `src/EdifierMrVolume` | The WinUI 3 app: taskbar number, menu, panel and settings. |
| `tests/EdifierMrVolume.Core.Tests` | Tests for Core, using bytes captured from real speakers. |

## Core

- **EdifierProtocol** builds and reads packets: frame, checksum, commands, and the service IDs of
  each model. Plain functions, no state.
- **SpeakerConnection** is one long-running loop. It finds the speaker by its advertisement,
  opens the control service, then sends queued writes and handles what the speaker pushes (every
  knob step and mode change). It asks the volume every 5 seconds to notice a dead link and the
  sound mode every 30 seconds. Features only some models have are asked for once the speaker's own
  feature list (`0xD8`) reports them. What gets no answer is asked again after 3 seconds, at most
  3 times, since a reply can get lost. A setting is read back after it is written, and
  `StateChanged` follows also when the value stayed the same, so the panel never keeps showing a
  choice the speaker didn't take. When the link drops it reconnects, waiting 2 to 30 seconds
  between tries. It raises `StateChanged` and `VolumeChanged` on its own thread.
- **SpeakerLink** holds the Bluetooth calls behind two small interfaces: finding a speaker, and
  one link to it. Each Windows call while connecting may take 60 seconds, then the attempt counts
  as failed. The tests put a simulated speaker in its place, which can lose or refuse replies.
- **BluetoothAdapter** and **AdapterRecovery** handle a PC adapter that stopped answering: it
  still sees the speaker, but connections fail. After 3 such failures in a row the loop reads
  Windows' System log (at most once a minute) for BTHUSB event 3, "the adapter did not respond",
  logged since 10 minutes before the link dropped. If there is one, the panel says so and the
  loop turns Bluetooth off and on (Windows.Devices.Radios, no admin rights), at most every 30
  minutes. None of this runs while the speaker is connected.
- **EqPresets** and **RoomPresets** hold the equalizer presets, the named bass choices of the
  Acoustic tuning panel and the volume-limit rule. EqPresets also tells an equalizer change that
  stopped halfway (the bands are written one by one) from the user's own curve, so such a mix is
  never saved.

## App

- **App** starts everything: the connection, the taskbar icon (H.NotifyIcon) with its menu,
  sleep and wake handling, and the single-instance check. It moves the connection's events to the
  UI thread.
- **VolumeWindow** is the one window, with two views: the panel and the settings. Its code is split
  into partial files by area (panel, settings, equalizer, room, diagnostics). The room file is the
  Acoustic tuning panel.
- **Strings** holds the texts in all six languages, each text's versions side by side, so a missing
  one doesn't compile. settings.json and the MCP tools always use the English names.
- **TrayIconRenderer** draws the number at the taskbar's pixel size.
- **TrayWheel** handles the mouse wheel over the number; **OutsideClick** closes the panel on a
  click outside it when Windows didn't make the panel the active window. When it is active,
  Windows deactivates it on such a click, which closes it.
- **Hotkeys** registers the keyboard shortcuts with Windows (RegisterHotKey) while the setting is
  on.
- **Program** is the entry point. With `--mcp` it runs **McpRelay** instead of WinUI: a small
  helper that an MCP app starts, which passes stdin and stdout to the running app over a named
  pipe. **McpBridge** in the app listens on that pipe while the setting is on (only this Windows
  user, no network logons) and runs one MCP session per helper with the official C# SDK.
  **McpTools** declares the tools by hand (no reflection, for Native AOT) and makes each change
  through the same code as the control it stands for.
- **VolumeOsd** is the small volume bar shown over full-screen apps instead of the panel: a
  window that never takes the focus, drawn like the tray number. A click fades it out. If
  another program shows it again (Claude's computer use restores every window it minimized),
  it hides itself. It is not shown over a game in exclusive full screen.
- **PowerNotifications** turns the speakers off before sleep, if set, and reconnects after wake.
- **AppSettings**, **Log** and **Autostart** keep `settings.json` and `log.txt` in
  `%LOCALAPPDATA%\EdifierMrVolume` and the Start with Windows entry in the user's Run key. If the
  user turned the app off in Windows' own Startup apps, the setting says so and is disabled.
- **ContainerEscape** restarts the app outside a packaged app's container, so its files land in
  the real `%LOCALAPPDATA%`.

## Threads

- The UI thread runs XAML and the taskbar icon's messages.
- The connection loop runs on a background task and never touches the UI.
- Two low-level mouse hooks each run on their own thread, and only while needed: the wheel hook
  while the pointer is over the number, the click hook while the panel is open.
- The keyboard shortcuts wait on their own thread while they are on. Windows wakes it only when
  one is pressed.
- While AI assistants (MCP) is on, the pipe waits for a connection without a thread of its own.
  MCP sessions run on the thread pool and make their changes on the UI thread.

When the panel is closed, only the connection loop is active.

## Rules

- **Ask only for features the speaker reported.** No answer to `0xD8` means it has none of them.
- **Write only what the speaker reported.** A write changes one value and repeats the other bytes
  exactly as the speaker sent them. The sound-mode command carries six room-tuning bytes, and
  building them any other way once changed the room tuning.
- **One client at a time.** The speakers accept one Bluetooth control client. "Connect to speaker"
  off releases the link for the phone app.
- **Stay light.** The app runs all day. Check CPU use when changing the connection loop.
- **Core stays UI-free**, so it can be tested and reused.

## Build and release

The app is unpackaged and self-contained, compiled with [Native AOT](NATIVE-AOT.md).
`tools/package.ps1` builds the zip and the Inno Setup installer for x64 and ARM64; CI and the
release workflow are described in [RELEASING.md](RELEASING.md). The Bluetooth protocol is in
[PROTOCOL.md](PROTOCOL.md).
