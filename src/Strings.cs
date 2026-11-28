using System.Globalization;

namespace Relumine
{
    /// <summary>
    /// Texts shown to the user, in English and Polish. The language follows the Windows display
    /// language; anything other than Polish gets English. To add a language, add a factory method
    /// like <see cref="Polish"/> and pick it in <see cref="T"/>.
    /// Logs and the diagnostics report stay in English so they can be pasted into GitHub issues.
    /// </summary>
    internal sealed class Strings
    {
        public static readonly Strings T =
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl" ? Polish() : English();

        // menu
        public string StatusChecking, StatusFmt, StatusNone;
        public string ApplyNow, TestBlink, Brightness, Level1, Level2, Level3;
        public string OnWake, AlwaysOnTyping, Pause, StartWithWindows, StartWithWindowsStore, Diagnostics, OpenLog, About, Exit;

        // tray tooltip (max 63 characters)
        public string TipLevelFmt, TipPaused, TipNoControl;

        // notifications
        public string RunningTitle, RunningText, RunningTextStore;
        public string AlreadyRunningTitle, AlreadyRunningText;
        public string ImportedTitle, ImportedText, ZipAutostartTitle, ZipAutostartText;
        public string TempTitle, TempText;
        public string ExtractFirstTitle, ExtractFirstText;
        public string NoControlTitle, NoControlText;
        public string TestOkTitle, TestOkText, TestFailTitle, TestFailTextFmt;
        public string MigratedTitle, MigratedText;

        // dialogs
        public string AlreadyRunning, HelpFmt, AboutFmt;

        static Strings English() => new Strings
        {
            StatusChecking = "Control: checking…",
            StatusFmt = "Control: {0}",
            StatusNone = "No backlight control – see Diagnostics",
            ApplyNow = "Light up now",
            TestBlink = "Blink (test)",
            Brightness = "Brightness",
            Level1 = "1 – low",
            Level2 = "2 – medium",
            Level3 = "3 – high",
            OnWake = "Light up after wake",
            AlwaysOnTyping = "Light up whenever I type",
            Pause = "Pause",
            StartWithWindows = "Start with Windows",
            StartWithWindowsStore = "Start with Windows…",
            Diagnostics = "Diagnostics…",
            OpenLog = "Open log",
            About = "About Relumine…",
            Exit = "Exit",

            TipLevelFmt = "Relumine – keyboard backlight, level {0}",
            TipPaused = "Relumine – paused",
            TipNoControl = "Relumine – no backlight control",

            RunningTitle = "Relumine is running",
            RunningText = "Its icon is in the tray next to the clock. When your laptop wakes up, Relumine turns the keyboard backlight back on. It starts with Windows.",
            RunningTextStore = "Its icon is in the tray next to the clock. When your laptop wakes up, Relumine turns the keyboard backlight back on. It starts with Windows – you can change that in Settings → Apps → Startup.",
            AlreadyRunningTitle = "Relumine is already running",
            AlreadyRunningText = "This is its icon. Right-click it for the menu.",
            ImportedTitle = "Settings taken over",
            ImportedText = "Relumine from the Microsoft Store took over the settings of the ZIP version.",
            ZipAutostartTitle = "Turn off the old Relumine at startup",
            ZipAutostartText = "The ZIP version of Relumine also starts with Windows. Click here and turn it off in Settings → Apps → Startup, then delete its folder.",
            TempTitle = "Started from a temporary folder",
            TempText = @"Extract Relumine from the ZIP to a permanent folder, e.g. C:\Tools\Relumine\, and run it from there – otherwise it can't start with Windows.",
            ExtractFirstTitle = "Extract Relumine first",
            ExtractFirstText = @"This file is in a temporary folder. Extract the ZIP to a permanent folder, e.g. C:\Tools\Relumine\, and run it from there.",
            NoControlTitle = "No backlight control found",
            NoControlText = "Right-click the Relumine icon and choose Diagnostics.",
            TestOkTitle = "Test sent",
            TestOkText = "The backlight should have gone off and come back at full brightness. If nothing changed, choose Diagnostics.",
            TestFailTitle = "Test failed",
            TestFailTextFmt = "{0}. Choose Diagnostics.",
            MigratedTitle = "Świetlik is now Relumine",
            MigratedText = "Relumine took over Świetlik's settings and autostart and closed the old version. You can delete Świetlik's folder.",

            AlreadyRunning = "Relumine is already running – its icon is in the tray next to the clock.",
            HelpFmt = "Relumine – turns the ASUS keyboard backlight back on after sleep.\n\n" +
                   "Relumine.exe – runs in the tray\n" +
                   "Relumine.exe --diag – saves a diagnostics report and opens it in Notepad\n" +
                   "Relumine.exe --set N – sets level N (0–3) once and exits\n\n" +
                   "Settings and log: {0}",
            AboutFmt = "Relumine {0}\nTurns the ASUS keyboard backlight back on after sleep.\n\n" +
                       "© 2026 VIGILANE P.S.A.\nFree and open source (MIT License).\n{1}\n\nOpen the project page?",
        };

        static Strings Polish() => new Strings
        {
            StatusChecking = "Sterowanie: sprawdzam…",
            StatusFmt = "Sterowanie: {0}",
            StatusNone = "Brak sterowania – zobacz Diagnostykę",
            ApplyNow = "Zapal teraz",
            TestBlink = "Mignij (test)",
            Brightness = "Jasność",
            Level1 = "1 – niska",
            Level2 = "2 – średnia",
            Level3 = "3 – wysoka",
            OnWake = "Zapalaj po wybudzeniu",
            AlwaysOnTyping = "Zapalaj zawsze przy pisaniu",
            Pause = "Wstrzymaj",
            StartWithWindows = "Uruchamiaj z Windows",
            StartWithWindowsStore = "Uruchamiaj z Windows…",
            Diagnostics = "Diagnostyka…",
            OpenLog = "Otwórz log",
            About = "O programie Relumine…",
            Exit = "Zakończ",

            TipLevelFmt = "Relumine – podświetlenie, poziom {0}",
            TipPaused = "Relumine – wstrzymany",
            TipNoControl = "Relumine – brak sterowania",

            RunningTitle = "Relumine działa",
            RunningText = "Ikona jest w zasobniku obok zegara. Po wybudzeniu laptopa Relumine sam zapali podświetlenie klawiatury. Startuje razem z Windows.",
            RunningTextStore = "Ikona jest w zasobniku obok zegara. Po wybudzeniu laptopa Relumine sam zapali podświetlenie klawiatury. Startuje razem z Windows – możesz to zmienić w Ustawieniach → Aplikacje → Uruchamianie.",
            AlreadyRunningTitle = "Relumine już działa",
            AlreadyRunningText = "To jego ikona. Kliknij ją prawym przyciskiem, żeby otworzyć menu.",
            ImportedTitle = "Ustawienia przeniesione",
            ImportedText = "Relumine ze Sklepu Microsoft przejął ustawienia wersji z pliku ZIP.",
            ZipAutostartTitle = "Wyłącz autostart starej wersji",
            ZipAutostartText = "Relumine z pliku ZIP też startuje z Windows. Kliknij tutaj i wyłącz go w Ustawieniach → Aplikacje → Uruchamianie, a potem usuń jego folder.",
            TempTitle = "Uruchomiono z folderu tymczasowego",
            TempText = @"Wypakuj Relumine z ZIP do stałego folderu, np. C:\Narzedzia\Relumine\, i uruchom go stamtąd – inaczej nie wystartuje z Windows.",
            ExtractFirstTitle = "Najpierw wypakuj Relumine",
            ExtractFirstText = @"Ten plik leży w folderze tymczasowym. Wypakuj ZIP do stałego folderu, np. C:\Narzedzia\Relumine\, i uruchom go stamtąd.",
            NoControlTitle = "Nie widzę sterowania podświetleniem",
            NoControlText = "Kliknij ikonę Relumine prawym przyciskiem i wybierz Diagnostyka.",
            TestOkTitle = "Test wysłany",
            TestOkText = "Podświetlenie powinno było zgasnąć i zapalić się na pełną jasność. Jeśli nic się nie zmieniło, wybierz Diagnostyka.",
            TestFailTitle = "Test nieudany",
            TestFailTextFmt = "{0}. Wybierz Diagnostyka.",
            MigratedTitle = "Świetlik to teraz Relumine",
            MigratedText = "Relumine przejął ustawienia i autostart Świetlika i zamknął starą wersję. Folder Świetlika możesz usunąć.",

            AlreadyRunning = "Relumine już działa – jego ikona jest w zasobniku obok zegara.",
            HelpFmt = "Relumine – zapala podświetlenie klawiatury ASUS po wybudzeniu.\n\n" +
                   "Relumine.exe – uruchamia program w zasobniku\n" +
                   "Relumine.exe --diag – zapisuje raport diagnostyki i otwiera go w Notatniku\n" +
                   "Relumine.exe --set N – jednorazowo ustawia poziom N (0–3) i kończy\n\n" +
                   "Ustawienia i log: {0}",
            AboutFmt = "Relumine {0}\nZapala podświetlenie klawiatury ASUS po wybudzeniu.\n\n" +
                       "© 2026 VIGILANE P.S.A.\nDarmowy program o otwartym kodzie (licencja MIT).\n{1}\n\nOtworzyć stronę projektu?",
        };
    }
}
