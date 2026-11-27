# Świetlik

Mała aplikacja w zasobniku Windows dla laptopów ASUS, napisana pod Zenbooka A14 na Snapdragonie. Po wybudzeniu sama zapala podświetlenie klawiatury, więc nie trzeba wciskać Fn + klawisza podświetlenia.

## Skąd problem

Kontroler klawiatury ASUS po uśpieniu nie pamięta jasności podświetlenia. Przywraca ją dopiero usługa ASUS działająca w tle, czasem po kilku minutach. Linux ustawia jasność od razu przy wybudzeniu, a Świetlik robi to samo w Windows.

## Instalacja

1. Wypakuj ZIP do stałego folderu, np. `C:\Narzedzia\Swietlik\`.
2. Uruchom `Swietlik.exe`. Program nie ma podpisu cyfrowego, więc Windows może pokazać „System Windows ochronił ten komputer”. Wtedy kliknij „Więcej informacji”, a potem „Uruchom mimo to”.
3. Ikona klawisza ze światełkiem pojawi się w zasobniku obok zegara. Może być schowana pod strzałką ^, skąd możesz ją przeciągnąć na pasek. Świetlik sam dopisze się do autostartu.

Program nie potrzebuje uprawnień administratora ani instalowania .NET. Windows 11 ma wbudowany .NET Framework 4.8.1, a na Snapdragonie Świetlik działa natywnie jako aplikacja ARM64.

## Co robi

- Po wybudzeniu, włączeniu ekranu, otwarciu klapy i odblokowaniu ustawia jasność od razu. Potem powtarza to jeszcze 3 razy w ciągu 10 sekund, bo usługa ASUS potrafi chwilę później zgasić podświetlenie.
- Przez 15 minut po wybudzeniu pierwsze dotknięcie klawiatury lub touchpada po co najmniej 3 sekundach przerwy znów zapala podświetlenie.
- Nie czyta, co piszesz. Sprawdza tylko, kiedy ostatnio dotknięto klawiatury, touchpada lub myszy (funkcja Windows `GetLastInputInfo`). Dzięki temu działa też na ekranie blokady.
- Przy zamkniętej klapie nic nie robi, więc klawiatura nie świeci w torbie.

## Menu (prawy przycisk na ikonie)

| Pozycja | Co robi |
|---|---|
| Zapal teraz | Ustawia jasność od razu. To samo robi dwuklik na ikonie. |
| Mignij (test) | Gasi podświetlenie i zapala je na pełną jasność, potem wraca do Twojego poziomu. Pokazuje, czy sterowanie działa. |
| Jasność → 1 / 2 / 3 | Poziom, który Świetlik ustawia: niski, średni albo wysoki. |
| Zapalaj po wybudzeniu | Główna funkcja, opisana wyżej. Domyślnie włączona. |
| Zapalaj zawsze przy pisaniu | Zapala przy każdym dotknięciu po przerwie, nie tylko po wybudzeniu. Domyślnie wyłączona, bo cofa też ręczne zgaszenie podświetlenia klawiszem Fn. |
| Wstrzymaj | Świetlik nic nie zapala, dopóki tego nie odznaczysz. Ikona robi się szara. |
| Uruchamiaj z Windows | Start razem z Windows (wpis w `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`). |
| Diagnostyka… | Zapisuje raport w `%LOCALAPPDATA%\Swietlik\diagnostyka.txt` i otwiera go w Notatniku. |
| Otwórz log | Pokazuje, co i kiedy Świetlik zrobił. |
| Zakończ | Zamyka program. |

## Ustawienia

Ustawienia są w pliku `%LOCALAPPDATA%\Swietlik\swietlik.ini`. Zmiany z menu zapisują się tam same. Po ręcznej edycji pliku zamknij Świetlika i uruchom go ponownie.

| Klucz | Domyślnie | Znaczenie |
|---|---|---|
| `Poziom` | 2 | Jasność 1–3 |
| `PoWybudzeniu` | 1 | Zapalaj po wybudzeniu (1/0) |
| `OknoPoWybudzeniuMin` | 15 | Ile minut po wybudzeniu pilnować klawiatury |
| `ZawszePrzyPisaniu` | 0 | Zapalaj przy każdym dotknięciu po przerwie (1/0) |
| `ProgBezczynnosciSek` | 3 | Ile sekund bez dotykania liczy się jako przerwa |
| `Wstrzymany` | 0 | 1 = nic nie zapalaj |
| `Metoda` | auto | `auto` (wszystkie dostępne drogi), `hid` albo `atk` |
| `UczPoziomu` | 1 | Zapamiętuj poziom ustawiony klawiszami Fn (tylko przy drodze ATK) |

## Gdy nie działa

1. Kliknij „Mignij (test)”. Jeśli podświetlenie mignęło, sterowanie działa i trzeba tylko sprawdzić w logu, kiedy Świetlik zapalał.
2. Jeśli nic nie mignęło, kliknij „Diagnostyka…”. Raport pokazuje model, wersję Windows, urządzenia HID firmy ASUS, sterownik ATK i stan usług ASUS. Z nim da się ustalić, którędy sterować podświetleniem na tym laptopie.

## Jak to działa

Świetlik wysyła rozkaz jasności dwiema drogami, tymi samymi, których używają sterowniki Linuksa przy wybudzeniu:

- **HID** (Zenbook A14/A16 na Snapdragonie, klawiatury ROG): raport funkcji `5A BA C5 C4 <poziom>` do urządzenia HID firmy ASUS (VID `0B05`) z raportem `0x5A`. To robi linuksowy `hid-asus`.
- **ATK** (laptopy ASUS z procesorem x86): sterownik `\\.\ATKACPI`, metoda `DEVS` na urządzeniu `0x00050021` z wartością `0x80 | poziom`. To robi linuksowy `asus-wmi`.

Przy `Metoda=auto` Świetlik używa obu dróg, które są dostępne na danym laptopie.

## Wiersz poleceń

- `Swietlik.exe --diag` zapisuje raport diagnostyki i otwiera go w Notatniku.
- `Swietlik.exe --set 3` jednorazowo ustawia poziom 0–3 i kończy działanie. Kod wyjścia 0 oznacza, że rozkaz poszedł.

## Odinstalowanie

W menu odznacz „Uruchamiaj z Windows” i wybierz „Zakończ”. Potem usuń folder programu i `%LOCALAPPDATA%\Swietlik\`.

## Budowanie ze źródeł

Potrzebny jest .NET SDK 8. Cel to .NET Framework 4.8, więc da się budować także na Linuksie:

```
dotnet build -c Release
```

Wynik: `bin\Release\net48\Swietlik.exe`. Ikony generuje skrypt `narzedzia\ikony_swietlik.py` (Python + Pillow).
