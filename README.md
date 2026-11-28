# Relumine

**Turns your ASUS laptop's keyboard backlight back on after sleep.**

[Polski opis → README.pl.md](README.pl.md)

On some ASUS laptops – notably the Zenbook A14 with Snapdragon – the keyboard backlight stays dark after waking from sleep. Pressing keys doesn't light it up, so you reach for Fn + the backlight key, until an ASUS background service catches up a few minutes later. Linux drivers simply send the brightness again on resume. Relumine does the same on Windows.

Relumine started as *Świetlik*, Polish for glow-worm.

## Features

- Lights up the keyboard right after waking, turning the screen on, opening the lid and unlocking, then repeats 3 times within 10 seconds, because the ASUS service may switch the backlight off again a moment later.
- For 15 minutes after waking, the first touch of the keyboard or touchpad after a pause of at least 3 seconds lights it up again.
- Never reads what you type: it only checks when the keyboard, touchpad or mouse was last used (the Windows `GetLastInputInfo` function). That's also why it works on the lock screen.
- Does nothing while the lid is closed, so your keyboard won't glow in a bag.
- Tiny (about 300 KB), no installer, no administrator rights, no network access. Runs natively on ARM64 (Snapdragon) and on x64.
- English and Polish interface, following the Windows display language.

## Supported laptops

| Laptop | Status |
|---|---|
| ASUS Zenbook A14 (Snapdragon X) | Works |
| Other ASUS laptops whose keyboard controller is an ASUS HID device with report `0x5A` (Zenbook and Vivobook on Snapdragon, ROG keyboards) | Should work |
| ASUS laptops with the ATKACPI driver (most x86 TUF, Vivobook and Zenbook models) | Should work |

To check your laptop, use **Blink (test)** in the tray menu. Please report the result, with the report from **Diagnostics…**, in [Issues](https://github.com/excursor/relumine/issues).

## Install

A **Microsoft Store** version is on its way. Microsoft signs it, so Windows won't warn when you install it, and the Store keeps it up to date.

Until then, or if you prefer a portable copy, use the ZIP from GitHub:

1. Download `Relumine.zip` from [Releases](https://github.com/excursor/relumine/releases) and extract it to a permanent folder, e.g. `C:\Tools\Relumine\`.
2. Run `Relumine.exe`. The ZIP version isn't code-signed (see the [Code signing policy](CODE_SIGNING.md)), so Windows may show "Windows protected your PC". Click "More info", then "Run anyway".
3. A key-cap icon with a warm light appears in the tray next to the clock. It may be hidden under the ^ arrow; you can drag it onto the taskbar. Relumine adds itself to startup.

Moving from the ZIP to the Store version: the Store version takes over your settings on its first start. Then turn the ZIP version off in Settings → Apps → Startup (Relumine reminds you) and delete its folder.

Windows 10 and 11 already include the .NET Framework that Relumine needs.

## Tray menu (right-click the icon)

| Item | What it does |
|---|---|
| Light up now | Sets the brightness right away. Double-clicking the icon does the same. |
| Blink (test) | Turns the backlight off, then on at full brightness, then back to your level. Shows whether control works on your laptop. |
| Brightness → 1 / 2 / 3 | The level Relumine sets: low, medium or high. |
| Light up after wake | The main feature described above. On by default. |
| Light up whenever I type | Lights up on every touch after a pause, not only after waking. Off by default, because it also undoes switching the backlight off with the Fn key. |
| Pause | Relumine lights nothing up until you untick it. The icon turns grey. |
| Start with Windows | ZIP version: a tick that adds a value to `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Store version: opens Settings → Apps → Startup, where Windows keeps the switch. |
| Diagnostics… | Saves a report, `diagnostics.txt`, to the settings folder and opens it in Notepad. |
| Open log | Shows what Relumine did and when. |
| About Relumine… | Version, license and a link to this page. |
| Exit | Closes the program. |

## Settings

Settings live in `relumine.ini`: in `%LOCALAPPDATA%\Relumine\` (ZIP version) or in the app's own data folder, `%LOCALAPPDATA%\Packages\…Relumine…\LocalState\` (Store version; Diagnostics shows the exact path). Changes made in the menu are saved there automatically. After editing the file by hand, exit Relumine and start it again.

| Key | Default | Meaning |
|---|---|---|
| `Level` | 2 | Brightness 1–3 |
| `RestoreOnWake` | 1 | Light up after wake (1/0) |
| `WakeWindowMinutes` | 15 | How many minutes after waking to watch the keyboard |
| `AlwaysOnTyping` | 0 | Light up on every touch after a pause (1/0) |
| `IdleSeconds` | 3 | Seconds without touching the keyboard that count as a pause |
| `Paused` | 0 | 1 = light nothing up |
| `Method` | auto | `auto` (all available paths), `hid` or `atk` |
| `LearnLevel` | 1 | Remember the level set with the Fn keys (ATK path only) |

## Command line

- `Relumine.exe --diag` saves the diagnostics report and opens it in Notepad.
- `Relumine.exe --set 3` sets level 0–3 once and exits. Exit code 0 means the command was sent.

## Troubleshooting

1. Click **Blink (test)**. If the backlight blinked, control works; the log shows when Relumine lit it up.
2. If nothing blinked, click **Diagnostics…** and attach the report to a new issue. It lists the model, Windows version, ASUS HID devices, the ATK driver and the state of ASUS services – enough to find the right way to control the backlight on your laptop.

## How it works

Relumine sends the brightness command over the same two paths that Linux drivers use on resume:

- **HID** (Zenbook A14/A16 on Snapdragon, ROG keyboards): feature report `5A BA C5 C4 <level>` to an ASUS HID device (VID `0B05`) that has report `0x5A`. This is what Linux `hid-asus` does.
- **ATK** (ASUS laptops with x86 CPUs): driver `\\.\ATKACPI`, method `DEVS` on device `0x00050021` with value `0x80 | level`. This is what Linux `asus-wmi` does.

With `Method=auto`, Relumine uses every path available on the laptop.

## Privacy

Relumine doesn't connect to the internet and collects no data. It writes only to its settings folder and to its own startup entry. The only web page it ever opens is this project page, and only when you ask for it in the About dialog. Details: [Privacy](PRIVACY.md).

## Code signing policy

All Windows builds are made by GitHub Actions from this public repository. The Microsoft Store version is signed by Microsoft. `Relumine.zip` from Releases isn't code-signed: in November 2026 the SignPath Foundation declined to sign it because the project is still new, and we may apply again once it's better known. Team roles and the privacy statement are in the [Code signing policy](CODE_SIGNING.md).

## Uninstall

Store version: uninstall it like any other app (Settings → Apps → Installed apps); its settings go with it.

ZIP version: in the menu, untick "Start with Windows" and choose "Exit". Then delete the program folder and `%LOCALAPPDATA%\Relumine\`.

## Building from source

You need the .NET 8 SDK. The target is .NET Framework 4.8, so it also builds on Linux and macOS:

```
dotnet build -c Release
```

The output is `bin\Release\net48\Relumine.exe`. The icons are drawn by `tools\make_icons.py` (Python + Pillow). The Microsoft Store package (MSIX, x64 and ARM64) is made by `packaging\build-msix.ps1` on Windows with the Windows SDK. Releases and Store packages are built by GitHub Actions from this repository (`.github\workflows\`).

## Credits

The keyboard backlight protocols were learned from the Linux kernel drivers `hid-asus` and `asus-wmi` and from [G-Helper](https://github.com/seerge/g-helper). Relumine is an independent implementation and contains no code from these projects.

## License

[MIT](LICENSE) © 2026 VIGILANE P.S.A.

ASUS, Zenbook, Vivobook, TUF and ROG are trademarks of ASUSTeK Computer Inc. Relumine is not affiliated with or endorsed by ASUS.
