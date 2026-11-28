# Relumine

**Zapala podświetlenie klawiatury laptopa ASUS po wybudzeniu.**

[English → README.md](README.md)

Na niektórych laptopach ASUS, zwłaszcza na Zenbooku A14 ze Snapdragonem, podświetlenie klawiatury po wybudzeniu zostaje zgaszone. Wciskanie klawiszy go nie zapala, więc sięga się po Fn + klawisz podświetlenia, dopóki kilka minut później nie nadrobi tego usługa ASUS działająca w tle. Sterowniki Linuksa po prostu wysyłają jasność od razu przy wybudzeniu, a Relumine robi to samo w Windows.

Program powstał jako *Świetlik*.

## Co robi

- Zapala podświetlenie od razu po wybudzeniu, włączeniu ekranu, otwarciu klapy i odblokowaniu. Potem powtarza to jeszcze 3 razy w ciągu 10 sekund, bo usługa ASUS potrafi chwilę później znów je zgasić.
- Przez 15 minut po wybudzeniu pierwsze dotknięcie klawiatury lub touchpada po co najmniej 3 sekundach przerwy znów zapala podświetlenie.
- Nie czyta, co piszesz. Sprawdza tylko, kiedy ostatnio dotknięto klawiatury, touchpada lub myszy (funkcja Windows `GetLastInputInfo`). Dzięki temu działa też na ekranie blokady.
- Przy zamkniętej klapie nic nie robi, więc klawiatura nie świeci w torbie.
- Mały (ok. 300 KB), bez instalatora, bez uprawnień administratora i bez dostępu do internetu. Działa natywnie na ARM64 (Snapdragon) i na x64.
- Menu po angielsku i po polsku, zależnie od języka Windows.

## Obsługiwane laptopy

| Laptop | Stan |
|---|---|
| ASUS Zenbook A14 (Snapdragon X) | Działa |
| Inne laptopy ASUS, w których kontroler klawiatury jest urządzeniem HID firmy ASUS z raportem `0x5A` (Zenbook i Vivobook na Snapdragonie, klawiatury ROG) | Powinien działać |
| Laptopy ASUS ze sterownikiem ATKACPI (większość modeli x86: TUF, Vivobook, Zenbook) | Powinien działać |

Żeby sprawdzić swój laptop, kliknij w menu **Mignij (test)**. Wynik razem z raportem z **Diagnostyka…** zgłoś w [Issues](https://github.com/excursor/relumine/issues).

## Instalacja

Przygotowujemy wersję ze **Sklepu Microsoft**. Podpisuje ją Microsoft, więc Windows nie ostrzega przy instalacji, a Sklep sam ją aktualizuje.

Do tego czasu, albo jeśli wolisz wersję przenośną, użyj pliku ZIP z GitHuba:

1. Pobierz `Relumine.zip` z [Releases](https://github.com/excursor/relumine/releases) i wypakuj do stałego folderu, np. `C:\Narzedzia\Relumine\`.
2. Uruchom `Relumine.exe`. Wersja z ZIP-a nie ma podpisu cyfrowego (zob. [Code signing policy](CODE_SIGNING.md)), więc Windows może pokazać „System Windows ochronił ten komputer”. Wtedy kliknij „Więcej informacji”, a potem „Uruchom mimo to”.
3. Ikona klawisza ze światełkiem pojawi się w zasobniku obok zegara. Może być schowana pod strzałką ^, skąd możesz ją przeciągnąć na pasek. Relumine sam dopisze się do autostartu.

Przejście z ZIP-a na wersję ze Sklepu: przy pierwszym uruchomieniu wersja ze Sklepu przejmie Twoje ustawienia. Potem wyłącz wersję z ZIP-a w Ustawieniach → Aplikacje → Uruchamianie (Relumine Ci o tym przypomni) i usuń jej folder.

Jeśli wcześniej działał Świetlik, Relumine zamknie go, przejmie jego ustawienia i autostart. Folder Świetlika i `%LOCALAPPDATA%\Swietlik\` możesz potem usunąć.

Windows 10 i 11 mają już .NET Framework, którego potrzebuje Relumine.

## Menu (prawy przycisk na ikonie)

| Pozycja | Co robi |
|---|---|
| Zapal teraz | Ustawia jasność od razu. To samo robi dwuklik na ikonie. |
| Mignij (test) | Gasi podświetlenie, zapala je na pełną jasność i wraca do Twojego poziomu. Pokazuje, czy sterowanie działa na Twoim laptopie. |
| Jasność → 1 / 2 / 3 | Poziom, który ustawia Relumine: niski, średni albo wysoki. |
| Zapalaj po wybudzeniu | Główna funkcja, opisana wyżej. Domyślnie włączona. |
| Zapalaj zawsze przy pisaniu | Zapala przy każdym dotknięciu po przerwie, nie tylko po wybudzeniu. Domyślnie wyłączona, bo cofa też ręczne zgaszenie podświetlenia klawiszem Fn. |
| Wstrzymaj | Relumine nic nie zapala, dopóki tego nie odznaczysz. Ikona robi się szara. |
| Uruchamiaj z Windows | Wersja z ZIP-a: zaznaczenie dopisuje wpis w `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Wersja ze Sklepu: otwiera Ustawienia → Aplikacje → Uruchamianie, gdzie Windows trzyma ten przełącznik. |
| Diagnostyka… | Zapisuje raport `diagnostics.txt` w folderze ustawień i otwiera go w Notatniku. |
| Otwórz log | Pokazuje, co i kiedy Relumine zrobił. |
| O programie Relumine… | Wersja, licencja i odnośnik do tej strony. |
| Zakończ | Zamyka program. |

## Ustawienia

Ustawienia są w pliku `relumine.ini`: w `%LOCALAPPDATA%\Relumine\` (wersja z ZIP-a) albo we własnym folderze danych aplikacji, `%LOCALAPPDATA%\Packages\…Relumine…\LocalState\` (wersja ze Sklepu; dokładną ścieżkę pokazuje Diagnostyka). Zmiany z menu zapisują się tam same. Po ręcznej edycji pliku zamknij Relumine i uruchom go ponownie.

| Klucz | Domyślnie | Znaczenie |
|---|---|---|
| `Level` | 2 | Jasność 1–3 |
| `RestoreOnWake` | 1 | Zapalaj po wybudzeniu (1/0) |
| `WakeWindowMinutes` | 15 | Ile minut po wybudzeniu pilnować klawiatury |
| `AlwaysOnTyping` | 0 | Zapalaj przy każdym dotknięciu po przerwie (1/0) |
| `IdleSeconds` | 3 | Ile sekund bez dotykania liczy się jako przerwa |
| `Paused` | 0 | 1 = nic nie zapalaj |
| `Method` | auto | `auto` (wszystkie dostępne drogi), `hid` albo `atk` |
| `LearnLevel` | 1 | Zapamiętuj poziom ustawiony klawiszami Fn (tylko przy drodze ATK) |

## Wiersz poleceń

- `Relumine.exe --diag` zapisuje raport diagnostyki i otwiera go w Notatniku.
- `Relumine.exe --set 3` jednorazowo ustawia poziom 0–3 i kończy działanie. Kod wyjścia 0 oznacza, że rozkaz poszedł.

## Gdy nie działa

1. Kliknij **Mignij (test)**. Jeśli podświetlenie mignęło, sterowanie działa, a log pokaże, kiedy Relumine je zapalał.
2. Jeśli nic nie mignęło, kliknij **Diagnostyka…** i dołącz raport do nowego zgłoszenia. Raport pokazuje model, wersję Windows, urządzenia HID firmy ASUS, sterownik ATK i stan usług ASUS. Z nim da się ustalić, którędy sterować podświetleniem na danym laptopie.

## Jak to działa

Relumine wysyła rozkaz jasności dwiema drogami, tymi samymi, których używają sterowniki Linuksa przy wybudzeniu:

- **HID** (Zenbook A14/A16 na Snapdragonie, klawiatury ROG): raport funkcji `5A BA C5 C4 <poziom>` do urządzenia HID firmy ASUS (VID `0B05`) z raportem `0x5A`. To robi linuksowy `hid-asus`.
- **ATK** (laptopy ASUS z procesorem x86): sterownik `\\.\ATKACPI`, metoda `DEVS` na urządzeniu `0x00050021` z wartością `0x80 | poziom`. To robi linuksowy `asus-wmi`.

Przy `Method=auto` Relumine używa wszystkich dróg dostępnych na danym laptopie.

## Prywatność

Relumine nie łączy się z internetem i nie zbiera danych. Zapisuje tylko w swoim folderze ustawień i we własnym wpisie autostartu. Jedyna strona, jaką otwiera, to strona projektu, i to tylko na Twoją prośbę w oknie „O programie”. Szczegóły: [Privacy](PRIVACY.md).

## Podpis cyfrowy (Code signing policy)

Wszystkie wersje dla Windows buduje GitHub Actions z tego publicznego repozytorium. Wersję ze Sklepu Microsoft podpisuje Microsoft. `Relumine.zip` z Releases nie ma podpisu: w listopadzie 2026 SignPath Foundation odmówiła podpisu, bo projekt jest jeszcze nowy; możemy złożyć wniosek ponownie, gdy będzie bardziej znany. Role w zespole i oświadczenie o prywatności są w [Code signing policy](CODE_SIGNING.md).

## Odinstalowanie

Wersja ze Sklepu: odinstaluj ją jak każdą aplikację (Ustawienia → Aplikacje → Zainstalowane aplikacje); jej ustawienia znikną razem z nią.

Wersja z ZIP-a: w menu odznacz „Uruchamiaj z Windows” i wybierz „Zakończ”. Potem usuń folder programu i `%LOCALAPPDATA%\Relumine\`.

## Budowanie ze źródeł

Potrzebny jest .NET SDK 8. Cel to .NET Framework 4.8, więc da się budować także na Linuksie i macOS:

```
dotnet build -c Release
```

Wynik: `bin\Release\net48\Relumine.exe`. Ikony rysuje `tools\make_icons.py` (Python + Pillow). Paczkę do Sklepu Microsoft (MSIX, x64 i ARM64) robi `packaging\build-msix.ps1` na Windows z Windows SDK. Wydania i paczki do Sklepu buduje GitHub Actions z tego repozytorium (`.github\workflows\`).

## Podziękowania

Protokoły sterowania podświetleniem poznaliśmy dzięki sterownikom jądra Linuksa `hid-asus` i `asus-wmi` oraz programowi [G-Helper](https://github.com/seerge/g-helper). Relumine to niezależna implementacja i nie zawiera kodu tych projektów.

## Licencja

[MIT](LICENSE) © 2026 VIGILANE P.S.A.

ASUS, Zenbook, Vivobook, TUF i ROG są znakami towarowymi ASUSTeK Computer Inc. Relumine nie jest związany z firmą ASUS ani przez nią zatwierdzony.
