# Changelog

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
