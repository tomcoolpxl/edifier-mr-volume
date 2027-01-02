# Changelog

What changed in each release. Written by the release workflow from the commit
messages and the GitHub issues closed in between; see docs/RELEASING.md.

## v1.8.2 (2027-01-02)

### Bug fixes

- **settings:** hide Power saving on a speaker that doesn't have it (4661494)

## v1.8.1 (2027-01-01)

### Performance

- **ble:** search for a switched-off speaker with mostly passive scanning (e875383)

## v1.8.0 (2026-12-31)

### Features

- **settings:** choose Monitor or Music as the equalizer's base sound (1133224)

### Bug fixes

- **settings:** refine Chinese labels for start volume and full bass (d3954a2)
- **ble:** keep the new LDAC mode when the speaker restarts Bluetooth (a206f6a)
- **settings:** a refused equalizer curve leaves the base sound alone (8ba3f09)
- **settings:** no power saving switch on a speaker that can't switch it (6616edc)

### Documentation

- what will86863 found on the MR5BT, and two more credits (752067d)

## v1.7.0 (2026-12-30)

### Features

- **settings:** the app in German, Spanish, French and Brazilian Portuguese (b1d7187)

### Bug fixes

- **install:** the zip and the installer include the Chinese README (ec306c0)
- **settings:** screen readers follow a language switch at once (043f85f)

### Documentation

- CONTRIBUTING says that the MR5BT has been tested too (c7c7e68)

## v1.6.1 (2026-12-30)

### Bug fixes

- a lost or refused reply no longer leaves the app wrong, and other fixes from a review of 1.6.0 (7aadece)

### Documentation

- the third-party notices name the versions the app ships (4b5c3d9)
- a new picture of Settings in Chinese (3f8a6cc)

## v1.6.0 (2026-12-30)

### Features

- **protocol:** add MR5BT support and device settings commands (6b4940a)
- **settings:** add fine acoustic tuning, speaker settings, and Chinese UI (49f3e8f)
- **settings:** undo for the equalizer's Reset flat (480d8f0)

### Bug fixes

- **ble:** ask a speaker only for the features it reports (79a101a)
- **settings:** opening the panel no longer changes the speaker's low cut (8524f51)
- **settings:** show a speaker setting only when the speaker reports it (cee1188)
- **settings:** Chinese only for a Simplified Chinese Windows (e73d5ca)
- **settings:** set_room refuses a bass choice with other exact values (2b5ee3f)
- **settings:** the Chinese label for turning off when the PC sleeps says sleep (6958514)

### Documentation

- document MR5BT support and verified protocol commands (7acf7e9)
- README brought up to date, and a Simplified Chinese README (440e2cf)
- clearer sentences in the Simplified Chinese README (8ca3e03)
- new pictures of the panel and Settings, in English and Chinese (527789d)

### Maintenance

- **deps:** Bump dotnet-sdk from 11.0.100 to 11.0.101 (#24) (6a4cbe1)
- **deps:** Bump softprops/action-gh-release (#26) (ae53acd)
- **deps:** Bump softprops/action-gh-release (#28) (3cdc013)
- **settings:** put back the comments that explain the settings code (f148fae)

### Other

- Bump the nuget group with 9 updates (#25) (27d02c7)
- Bump the nuget group with 1 update (#27) (9533c64)

## v1.5.2 (2026-12-12)

### Bug fixes

- **ble:** reconnects when the PC's Bluetooth adapter stops responding (19ae7d2)

### Maintenance

- **deps:** Bump softprops/action-gh-release (#22) (a54424f)

### Other

- Bump the nuget group with 5 updates (#23) (34338e6)

## v1.5.1 (2026-11-24)

### Bug fixes

- **flyout:** the volume bar over full-screen apps no longer gets stuck on screen (4e35c80)

### Other

- Bump the nuget group with 7 updates (#21) (b696c62)

## v1.5.0 (2026-11-22)

### Features

- **settings:** the About icon shows the sound mode's LED (3c942ee)

## v1.4.0 (2026-11-21)

### Features

- **mcp:** AI assistants can control the speakers over MCP, off by default (0686d43)

## v1.3.0 (2026-11-21)

### Features

- **settings:** keyboard shortcuts, and a volume bar over full-screen apps (14ec889)
- **settings:** the About row shows the simple app icon (699db8d)

### Bug fixes

- **ble:** quick mode and room-tuning changes no longer undo each other, and reconnects are safer (ae4fce2)
- **flyout:** opening the panel never switches the sound mode, and touchpad scrolling steps once per notch (59301e2)
- **settings:** the start volume is set once, when the app first connects after it starts (0a28f94)
- **settings:** settings.json is replaced in one step, and saved once per equalizer drag (b48ae9e)
- **tray:** the number is drawn at the taskbar display's size after a scaling change, with fewer registry reads (8a70c6c)
- **install:** installing or uninstalling closes only a copy running from its own folder (b8c7433)
- **probe:** eq_audition starts each session from the speaker's current curve; probe.py says which flags write (0494125)

### Performance

- **install:** leave out the Windows App SDK parts the app doesn't use (cd868f4)

### Maintenance

- a release never replaces files already published for its tag (11f267b)

## v1.2.1 (2026-11-18)

### Bug fixes

- **tray:** the 4 in the volume number no longer has a dark spot in its crossbar (6ab8853)

## v1.2.0 (2026-11-17)

### Features

- **flyout:** a light in the speaker's mode colour next to the sound modes; click it for the next mode (d94aa52)

### Bug fixes

- **flyout:** close the panel on a click outside, also when Windows keeps another app in front (883b581)
- **flyout:** the panel gets the keyboard focus when opened from the number (07737e1)

### Documentation

- README with new screenshots, an independent-project note and why Native AOT (2b05292)
- a shorter README in plain words, with the .NET 11 SDK and Scoop (f09a888)
- plain characters instead of long dashes, minus signs and ellipses (0310ad4)
- architecture, protocol, contributing and security documents (a707e6b)
- changelog with the commit hashes after the history rewrite (de73795)
- release notes name the Arm files and Scoop (a2299a8)

### Refactoring

- one file per area for the window, one per class for the support code, plain comments (a366dd7)

### Maintenance

- check formatting with .editorconfig (ef01655)
- **install:** third-party notices in the release files, and no debug symbols (225c49a)
- keep the working to-do list out of the repository (ca293dc)

## v1.1.0 (2026-11-16)

### Features

- **about:** flat MR4.5-style app icon, shown in an About row in settings (ed54524)
- **install:** per-user installer (Inno Setup) and one packaging script (2eae122)
- **settings:** Windows 11 settings cards, volume limit, start volume, mute, first-run hint (cb80cfe)
- **flyout:** show and switch the sound mode (Monitor, Music, Custom) (40b6aa4)
- **settings:** switch the speakers off when the PC sleeps (dbb3b0a)
- **probe:** --step for ordered reads and writes, eq_audition.py to try EQ presets by ear (33e9759)
- equalizer with three presets in settings; switch the speakers off from the panel or menu (6bf74bf)
- **tray:** scroll wheel over the number changes the volume, one step per notch (f2ffd4d)
- **settings:** power saving switch for the speakers' 15-minute standby (7e1ec91)
- **about:** new app icon drawn from the black MR4.5 (808e4b8)
- **protocol:** read and set the room tuning, echoing the speaker's own bytes and checking every value (328dd49)
- **settings:** room tuning in everyday words, and the fixes from the UX review (2e94695)
- **install:** ARM64 releases, built natively with Native AOT and tested on Windows on Arm (2dcb481)

### Bug fixes

- **probe:** eq_audition waits for each reply instead of a fixed 0.3 s (daf6c7f)
- **protocol:** the first byte of the EQ reply is the layout, not the maximum gain (a55c87f)
- **tray:** keep settings and log in the real AppData when started from a packaged app (a2c7e50)
- **settings:** much less text in the settings, and start volume 7 by default (73f50eb)
- **settings:** a wider settings view, and room labels that no longer overlap (a079d43)
- **flyout:** open above the notification-area icon, and always on the volume view (9f1a347)
- **settings:** the volume limit as a slider, out of 30 (d12b692)
- **settings:** start volume as a slider, out of 30, like the limit (5177d37)
- **settings:** opening the panel crashed the app since the volume limit became a slider (1fba657)
- **settings:** a larger app icon in About, and "the speaker knob is not limited" (5c22827)

### Performance

- **ble:** listen for the speaker's pushes instead of asking for the volume every 0.5 s (bccd03e)
- **install:** build as Native AOT: starts twice as fast, a third less memory, 64 MB smaller (2a76b09)

### Documentation

- installer, one-click releases and the changelog (3487c5a)
- complete to-do list with every decision; hide the speaker address in the screenshot (c70000f)
- README with the equalizer, power saving, power-off, wheel and room-tuning protocol (a19cd8b)
- full UX and UI review report (23 findings, nothing changed yet) (0f4d529)
- README and installer wording for the room tuning and the UX fixes (307c99a)
- README screenshots of the panel, the number and the settings (9c3fd0c)
- the owner's newest screenshots of the panel and the settings (5ced83b)

### Refactoring

- **settings:** the equalizer's choice and Custom-curve logic in Core, with tests (5eb99a3)

### Maintenance

- one-click release that bumps the version, CHANGELOG.md, installer in every build (6779473)
- Dependabot for NuGet, the .NET SDK and the GitHub Actions, weekly (0dfbd42)
- merge green patch and minor Dependabot updates by themselves, as in cash (35bcd7b)
- **deps:** Bump softprops/action-gh-release (#15) (82134c8)
- **deps:** Bump dotnet-sdk from 10.0.100 to 11.0.100 (#16) (ad90c08)
- **deps:** bump Microsoft.NET.Test.Sdk from 17.14.2 to 18.12.0 (2a81d7f)
- smoke-launch the published Native AOT app, and fail if it ships the .NET runtime (bdcbc3b)

### Other

- Bump Microsoft.NET.Test.Sdk and xunit.runner.visualstudio (#17) (a7af4db)
- Bump coverlet.collector from 6.0.4 to 10.1.1 (#18) (0bb0cab)
- Bump xunit.runner.visualstudio from 3.1.5 to 4.0.1 (#20) (5d80e68)

## v1.0.0 (2026-11-15)

### Features

- **panel:** settings and diagnostics behind a gear button, optional auto-open panel (54ce72f)
- **probe:** --read to send query commands and --power-off (50ab702)

### Documentation

- settings, diagnostics, verified commands and the release routine (3db4616)
- **release:** opening lines for v1.0.0 (4a3500e)

### Maintenance

- pin the .NET SDK, keep the version in Directory.Build.props, store text with LF (0f9617c)
- build, test and smoke-launch on every push; tag-driven GitHub releases (0591d43)

### Other

- Add read-only BLE probe for Edifier MR4.5 (503be66)
- Add WinUI 3 tray app for the MR4.5 hardware volume (631f34e)
- Add install script, app icon and single-instance signals (c7dba72)
- Support the MR3, add MIT license and README screenshots (91078ee)
- Support the MR5 (6aeb5a6)
- Rename to Edifier MR Volume (edifier-mr-volume) (90051d3)
- Show models as "Edifier MR4.5/MR3/MR5"; retake screenshots (e66ec44)
