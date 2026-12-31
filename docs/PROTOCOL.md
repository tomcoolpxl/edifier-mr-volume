# Bluetooth protocol

How the app talks to Edifier MR speakers. Verified on an MR4.5 (firmware 1.0.0) in November 2026.
The sources are listed under Credits in the [README](../README.md#credits).

## Discovery

| Item | Value |
| --- | --- |
| Advertised name | `EDIFIER BLE`, manufacturer id `0x07E0` |
| Advertised search UUID | `00006303-0000-1000-8000-00805f9b34fb` |
| Control service | `48096303-1a48-11e9-ab14-d663bd873d93` (MR3: `4809f301-...`, MR5: `48093a01-...`, MR5BT: `48090a03-...`) |
| Notify characteristic | `48090001-1a48-11e9-ab14-d663bd873d93` |
| Write characteristic | `48090002-1a48-11e9-ab14-d663bd873d93` |

The 8625 DSP revisions of the MR4.5 and MR5 reportedly use `...7c03...` / `...7e03...`. The
China-domestic MR5BT (verified on firmware 1.0.3) advertises `00000a03-...` and exposes control
service `48090a03-...`: in China the MR5's `48093a01-...` already belongs to an Edifier earphone, the
X Fit.

## Packets

`AA <appCode> <cmd> <lenHi> <lenLo> <payload...> <checksum>`, where the checksum is the sum of
the bytes before it, & 0xFF. The app code is `0C`. Replies start with `BB EC`.

## Commands

| Command | Request | Reply on the MR4.5 | Used |
| --- | --- | --- | --- |
| `0x66` get volume | `AA 0C 66 00 00 1C` | `BB EC 66 00 02 1E 13 40`: max 30, now 19. Also sent on every knob step. | yes, every 5 s |
| `0x67` set volume | `AA 0C 67 00 01 <level> <sum>` | ack, then a `0x66` reply | yes |
| `0xC6` firmware | `AA 0C C6 00 00 7C` | `01 00 00` = 1.0.0 | Diagnostics |
| `0xC9` model name | `AA 0C C9 00 00 7F` | `EDIFIER MR4.5` (UTF-8) | Diagnostics / Speaker settings |
| `0xCA` set Bluetooth name | UTF-8 name, 1-30 bytes | ack (`01`; the MR5BT's starts with `CC EC`); takes effect after speaker reboot, though `0xC9` gives the new name at once. The advertised name stays `EDIFIER BLE`. | yes |
| `0x68` audio decoding | `AA 0C 68 00 00 1E` | 1 byte: on the MR5BT `05` = Hi-Res Wired, `0D` = Hi-Res Dual with LDAC at 96 kHz. The MR5BT didn't send it by itself while idle. | Diagnostics, if `0xD8` reports it |
| `0x86` prompt tone | `AA 0C 86 00 00 3C` | `[group][enabled]` (`02 01` on MR5BT) | once per connection, if `0xD8` reports it |
| `0x87` set prompt tone | `[group][01][enabled]` | ack | yes |
| `0x91` HD audio codec (LDAC) | `AA 0C 91 00 00 47` | `[group][mode]` (`0F 01` on MR5BT; 0=Off, 1=48 kHz, 2=96 kHz) | once per connection, if `0xD8` reports it |
| `0x92` set HD audio codec | `[group][mode]` | ack (`[group][mode]` on MR5BT, then Bluetooth restarts) | yes |
| `0xBB` audio channel | `AA 0C BB 00 00 71` | `[group][channel]` (`04 01` on MR5BT; group 4: 1=Right main, 2=Left main) | once per connection, if `0xD8` reports it |
| `0xBC` set audio channel | `[group][channel]` | ack | yes |
| `0xD5` sound mode and room tuning | `AA 0C D5 00 00 8B` | `00 02 00 1E 03 00 01`: mode 0 (Monitor), then six room-tuning bytes. Also sent when the speaker's button changes the mode. | yes, every 30 s |
| `0xC4` set sound mode | the 7 bytes from `0xD5` with the mode replaced, e.g. `AA 0C C4 00 07 01 02 00 1E 03 00 01 A6` (Music) | ack, then a `0xD5` | yes |
| `0x43` custom EQ | `AA 0C 43 00 00 F9` | `[layout][bandCount][base]` + 9 bands of `[index][freqHi][freqLo][gain]`, 62 Hz to 16 kHz, `base` 0=Monitor / 1=Music, gain 0-12 (6 = flat) | yes, once per connection |
| `0x44` set an EQ band | `[base][index][freqHi][freqLo][gain]`, e.g. `AA 0C 44 00 05 01 00 00 3E 0B 49` (`base` 0=Monitor, 1=Music) | ack | yes |
| `0xB1` power saving | `AA 0C B1 00 00 67` | `00` off, `01` on. Means nothing if `0xD8` doesn't report power saving. | yes |
| `0xB2` set power saving | `AA 0C B2 00 01 00 69` (off), `... 01 6A` (on) | the previous value | yes |
| `0xCE` power off | `AA 0C CE 00 00 84` | none; the speakers switch off | yes |
| `0xD1`/`0xD2`/`0xD3` shutdown timer | `AA 0C D3 00 00 89` | `00 00` = off | no |
| `0x61` input | `AA 0C 61 00 00 17` | `04 01`, also on the MR5BT, which mixes all its inputs and has no input to choose | no |
| `0xD8` features | `AA 0C D8 00 00 8E` | 29 bytes; 26 on the MR5BT. See [Features](#features). | yes, first on each connection |
| `0xD7`, `0xF2`, `0xF7` | | no reply on the MR4.5 | no |

## Features

The `0xD8` reply says which features a speaker has. The app asks it first on each connection, and
asks for and shows only what the reply reports. It reads six values, counting the payload's bytes
from 0: the Bluetooth name can be set when byte 3 is not zero; Hi-Res audio decoding (`0x68`) is
byte 20 bit `0x04`; the prompt tone (`0x86`) is byte 21 bit `0x20`; the HD audio codec (`0x91`) is
byte 22 bit `0x01`; power saving is byte 23 bit `0x01`; the audio channel (`0xBB`) is byte 23 bit
`0x80`. The positions come from
[edifier-speakers-ble](https://github.com/kralonur/edifier-speakers-ble) and
[timbre](https://github.com/ximmmi/timbre), and were checked on an MR5BT (firmware 1.0.3). An MR4.5
(firmware 1.0.0) reports all six, and answers each of those questions.

A reply shorter than 24 bytes, a damaged one or none at all counts as "has none of these". Power
saving is the exception: `0xB1` is asked on every speaker, and its answer is used unless the reply
says that the speaker doesn't have the feature. The answer alone proves nothing: timbre found a
speaker without the feature that still answers `00`.

Replies recorded so far:

| Speaker | `0xD8` payload |
| --- | --- |
| MR4.5 (1.0.0) | `00 00 01 05 01 01 00 00 00 00 01 01 0A 1E 01 00 00 20 00 02 04 20 41 91 00 04 00 00 02` |
| MR5BT (1.0.3) | `00 00 01 05 01 01 01 00 00 00 01 01 0A 1E 01 00 00 20 00 02 04 20 41 90 00 04` |
| MR5 (1.0.3) | `00 00 01 05 01 01 01 00 00 00 01 01 0A 1E 01 00 00 20 04 02 04 20 41 91 00 04` |
| M90 | `00 00 01 04 01 01 00 00 00 02 01 01 0A 48 00 00 00 20 00 03 84 20 41 91 00 00 20 00 10` |
| M60 | `00 00 01 04 01 01 01 00 00 00 01 01 0A 13 01 00 00 20 04 03 04 30` |

The MR5's comes from [Edifier-IR-remote](https://github.com/68776877/Edifier-IR-remote), the M90's
and M60's from edifier-speakers-ble. The MR5 reports power saving, the MR5BT
doesn't. The M60's reply is shorter than 24 bytes. The app doesn't support the M90 and M60.

## Room tuning

The six bytes after the mode in `0xD5` and `0xC4`: "Acoustic Tuning" in ConneX, the Acoustic tuning
panel in this app. Layout from
[omarchy-edifier-mr5](https://github.com/Devis99/omarchy-edifier-mr5), meanings from the MR4.5
manual.

| Byte | Meaning | Values |
| --- | --- | --- |
| index | calibration index | unknown, kept as read |
| byte0 | 1 resets the DSP calibration | kept as read |
| low cut | high-pass frequency | 20-100 Hz in 5 Hz steps |
| slope | low-cut steepness | 0-3 = 6, 12, 18, 24 dB per octave |
| acoustic space | bass cut for walls nearby | 0-4 = 0 to -4 dB |
| desktop | cuts the boost from a desk | 0 off, 1 on |

The app only changes the low cut, slope, acoustic space and desktop bytes, within these ranges,
and keeps the rest as the speaker reported them. The size of one EQ step in dB isn't published,
so the app shows steps.

## Probe script

`tools/probe.py` talks to the speaker directly. Exit the app (or turn off Connect to speaker)
first: only one client can connect.

```powershell
python -m venv .venv
.venv\Scripts\python.exe -m pip install bleak
.venv\Scripts\python.exe tools\probe.py                       # find the speaker, read the volume
.venv\Scripts\python.exe tools\probe.py --watch 30            # print knob changes for 30 s
.venv\Scripts\python.exe tools\probe.py --read D5 --read 43   # send queries, print the replies
.venv\Scripts\python.exe tools\probe.py --set-test            # one step down and back (writes)
.venv\Scripts\python.exe tools\probe.py --power-off           # switch the speakers off (writes)
```
