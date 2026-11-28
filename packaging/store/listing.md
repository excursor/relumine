# Microsoft Store listing

Texts for Partner Center (Relumine → Store listings). The package declares English (en-us) and Polish (pl-pl).

## Common

| Field | Value |
|---|---|
| Category | Utilities & tools |
| Pricing | Free, all markets |
| Website | https://github.com/excursor/relumine |
| Support contact | https://github.com/excursor/relumine/issues |
| Privacy policy | https://github.com/excursor/relumine/blob/main/PRIVACY.md |
| Copyright | © 2026 VIGILANE P.S.A. |
| Additional license terms | MIT License: https://github.com/excursor/relumine/blob/main/LICENSE |
| Store logo (1:1) | `StoreListingLogo-300.png` |
| Minimum hardware | An ASUS laptop with a backlit keyboard |

**Notes for certification**

> Relumine is a tray app without a main window. After launch, its icon (a key cap with a warm light) appears in the notification area next to the clock; right-click it for the menu. It controls the keyboard backlight of ASUS laptops (tested on the ASUS Zenbook A14 with Snapdragon X). On other hardware it runs normally, but the menu and a notification say that no backlight control was found – that's expected. Start with Windows uses the package's StartupTask; the menu item "Start with Windows…" opens Settings → Apps → Startup. No account, sign-in or network access is needed.

**Why runFullTrust**

> Relumine is a Win32 (.NET Framework, WinForms) tray app packaged as MSIX. It needs full trust to control the keyboard backlight through the Windows HID API (ASUS keyboard controller) and the ASUS ATKACPI driver, and to receive power, display, lid and session notifications.

## English

**Short description**

> Turns your ASUS laptop's keyboard backlight back on after sleep.

**Description**

> Relumine turns your ASUS laptop's keyboard backlight back on after sleep.
>
> On some ASUS laptops – notably the Zenbook A14 with Snapdragon – the keyboard backlight stays dark after the laptop wakes up. Pressing keys doesn't light it, so you reach for Fn + the backlight key, until an ASUS background service catches up a few minutes later.
>
> Relumine sends the brightness command right after the laptop wakes up, the screen turns on, the lid opens or you unlock Windows – the same way the Linux drivers do on resume. For 15 minutes after waking, the first touch of the keyboard after a pause lights it up again.
>
> • Runs quietly in the tray and starts with Windows (switch that off in Settings → Apps → Startup).
> • Brightness 1–3, pause, a blink test and a diagnostics report.
> • Never reads what you type and makes no network connections.
> • Runs natively on ARM64 (Snapdragon) and x64. English and Polish.
> • Free and open source (MIT License): github.com/excursor/relumine
>
> Works on the ASUS Zenbook A14 (Snapdragon X). Other ASUS laptops whose keyboard controller is an ASUS HID device, or that have the ATKACPI driver, should work too – use Blink (test) in the tray menu to check yours.
>
> ASUS, Zenbook, Vivobook, TUF and ROG are trademarks of ASUSTeK Computer Inc. Relumine is not affiliated with or endorsed by ASUS.

**What's new in this version**

> First Microsoft Store version.

**Product features**

1. Turns the keyboard backlight back on right after wake, screen on, lid open and unlock
2. Lights it up again on the first touch after a pause, for 15 minutes after waking
3. Brightness 1–3, pause and a blink test
4. Never reads what you type; no network connections
5. Native on ARM64 (Snapdragon) and x64
6. Free and open source (MIT License)

**Search terms**

ASUS, keyboard backlight, Zenbook, Snapdragon, keyboard light, backlight after sleep, Fn key

## Polski

**Krótki opis**

> Zapala podświetlenie klawiatury laptopa ASUS po wybudzeniu.

**Opis**

> Relumine zapala podświetlenie klawiatury laptopa ASUS po wybudzeniu.
>
> Na niektórych laptopach ASUS, zwłaszcza na Zenbooku A14 ze Snapdragonem, podświetlenie klawiatury po wybudzeniu zostaje zgaszone. Wciskanie klawiszy go nie zapala, więc sięga się po Fn + klawisz podświetlenia, dopóki kilka minut później nie nadrobi tego usługa ASUS działająca w tle.
>
> Relumine wysyła rozkaz jasności zaraz po wybudzeniu, włączeniu ekranu, otwarciu klapy i odblokowaniu Windows – tak samo jak sterowniki Linuksa. Przez 15 minut po wybudzeniu pierwsze dotknięcie klawiatury po przerwie znów zapala podświetlenie.
>
> • Działa po cichu w zasobniku i startuje z Windows (wyłączysz to w Ustawieniach → Aplikacje → Uruchamianie).
> • Jasność 1–3, wstrzymanie, test mignięcia i raport diagnostyki.
> • Nie czyta, co piszesz, i nie łączy się z internetem.
> • Działa natywnie na ARM64 (Snapdragon) i x64. Po polsku i po angielsku.
> • Darmowy, z otwartym kodem (licencja MIT): github.com/excursor/relumine
>
> Działa na ASUS Zenbook A14 (Snapdragon X). Inne laptopy ASUS z kontrolerem klawiatury HID firmy ASUS albo ze sterownikiem ATKACPI też powinny działać – sprawdzisz to poleceniem Mignij (test) w menu ikony.
>
> ASUS, Zenbook, Vivobook, TUF i ROG są znakami towarowymi ASUSTeK Computer Inc. Relumine nie jest związany z firmą ASUS ani przez nią zatwierdzony.

**Co nowego**

> Pierwsza wersja w Sklepie Microsoft.

**Funkcje**

1. Zapala podświetlenie zaraz po wybudzeniu, włączeniu ekranu, otwarciu klapy i odblokowaniu
2. Przez 15 minut po wybudzeniu zapala je znów przy pierwszym dotknięciu po przerwie
3. Jasność 1–3, wstrzymanie i test mignięcia
4. Nie czyta, co piszesz; nie łączy się z internetem
5. Natywnie na ARM64 (Snapdragon) i x64
6. Darmowy, z otwartym kodem (licencja MIT)

**Słowa kluczowe**

ASUS, podświetlenie klawiatury, Zenbook, Snapdragon, klawiatura, podświetlenie po uśpieniu, klawisz Fn
