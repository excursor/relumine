# Changelog

## 1.2.0 – 2026-11-28

- Ready for the **Microsoft Store**: GitHub Actions build MSIX packages for x64 and ARM64 (`packaging/`). Microsoft signs the Store version, so Windows doesn't warn when you install it.
- In the Store version, Start with Windows is a Windows switch (Settings → Apps → Startup; the menu item opens it), and settings, log and diagnostics live in the app's own data folder.
- On its first start, the Store version takes over the settings of the ZIP version and reminds you to turn the ZIP version off at startup.
- Starting Relumine while it's already running shows a notification at its tray icon instead of a dialog.
- New [privacy statement](PRIVACY.md). The ZIP version stays unsigned: the SignPath Foundation declined to sign it while the project is new.

## 1.1.0 – 2026-11-27

- New international name: **Relumine** (was *Świetlik*).
- English and Polish interface, following the Windows display language.
- "About Relumine" dialog; free and open source under the MIT License, © VIGILANE P.S.A.
- Takes over from Świetlik: closes it, moves its startup entry and imports its settings.
- Settings keys, the log and the diagnostics report are now in English (`%LOCALAPPDATA%\Relumine\`).
- GitHub Actions build every commit and attach `Relumine.zip` to each release.

## 1.0.0 – 2026-11-27 (as Świetlik)

- First version, written for the ASUS Zenbook A14 on Snapdragon.
- Lights up the keyboard after wake, screen on, lid open and unlock, with retries.
- For 15 minutes after waking, the first touch after a pause lights it up again.
- Two control paths: ASUS HID feature report `0x5A` and the ATKACPI driver.
- Tray menu with brightness, blink test, pause, start with Windows, diagnostics and log.
