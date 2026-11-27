using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace Swietlik
{
    internal static class Program
    {
        public static string Version => Assembly.GetExecutingAssembly().GetName().Version.ToString(3);

        /// <summary>ARM64 na Snapdragonie (natywnie z .NET Framework 4.8.1), AMD64 na x64 lub w emulacji.</summary>
        public static string ProcessArch => Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") ?? "?";

        const string Help =
            "Świetlik – zapala podświetlenie klawiatury ASUS po wybudzeniu.\n\n" +
            "Swietlik.exe – uruchamia program w zasobniku\n" +
            "Swietlik.exe --diag – zapisuje raport diagnostyki i otwiera go w Notatniku\n" +
            "Swietlik.exe --set N – jednorazowo ustawia poziom N (0–3) i kończy\n\n" +
            "Ustawienia i log: %LOCALAPPDATA%\\Swietlik\\";

        [STAThread]
        static int Main(string[] args)
        {
            AppPaths.Ensure();
            string cmd = args.Length > 0 ? args[0].Trim().TrimStart('-', '/').ToLowerInvariant() : "";

            if (cmd == "diag" || cmd == "diagnostyka")
            {
                string path = Diagnostics.WriteReport(Settings.Load(out _));
                try
                {
                    Process.Start("notepad.exe", "\"" + path + "\"");
                }
                catch
                {
                    // raport i tak leży w pliku
                }
                return 0;
            }

            if (cmd == "set" || cmd == "poziom")
            {
                if (args.Length < 2 || !int.TryParse(args[1], out int level) || level < 0 || level > 3)
                {
                    MessageBox.Show(Help, "Świetlik", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 2;
                }
                var settings = Settings.Load(out _);
                var result = new Backlight { Method = settings.Method }.Set(level);
                Log.Write($"Wiersz poleceń: poziom {level} → {result.Summary}");
                return result.Ok ? 0 : 1;
            }

            if (cmd.Length > 0)
            {
                MessageBox.Show(Help, "Świetlik", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            using (var single = new Mutex(true, @"Local\Swietlik.JednaKopia", out bool createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("Świetlik już działa – jego ikona jest w zasobniku obok zegara.", "Świetlik",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => Log.Write("Błąd: " + e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("Błąd krytyczny: " + e.ExceptionObject);

                var settings = Settings.Load(out bool existed);
                Application.Run(new TrayApp(settings, firstRun: !existed));
                GC.KeepAlive(single);
            }
            return 0;
        }
    }
}
