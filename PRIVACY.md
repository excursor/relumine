# Privacy

Relumine – the ZIP version from GitHub and the Microsoft Store version – doesn't collect, send or share any data.

- **No network.** Relumine makes no network connections. The only web page it opens is the project page, and only when you choose that in the About dialog.
- **No typing.** Relumine never reads what you type. It only asks Windows when the keyboard, touchpad or mouse was last used (the `GetLastInputInfo` function), to light the backlight up on the first touch after a pause.
- **Only local files.** Relumine keeps its settings (`relumine.ini`), a log (`relumine.log`) and the diagnostics report (`diagnostics.txt`) on your computer: in `%LOCALAPPDATA%\Relumine\` (ZIP version) or in the app's own data folder (Store version). Uninstalling the Store version removes them; for the ZIP version, delete the folder.
- **Diagnostics stay with you.** The diagnostics report lists your laptop model, Windows version and ASUS devices. It leaves your computer only if you attach it to a GitHub issue yourself.

Relumine is published by VIGILANE P.S.A. (VIGILANE prosta spółka akcyjna, KRS 0001279778). Questions: [GitHub Issues](https://github.com/excursor/relumine/issues).
