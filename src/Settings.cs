using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Swietlik
{
    internal static class AppPaths
    {
        /// <summary>%LOCALAPPDATA%\Swietlik – ustawienia, log i raport diagnostyki.</summary>
        public static readonly string Dir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Swietlik");

        public static void Ensure() => Directory.CreateDirectory(Dir);
    }

    /// <summary>Ustawienia w pliku %LOCALAPPDATA%\Swietlik\swietlik.ini (klucz=wartość).</summary>
    internal sealed class Settings
    {
        public int Level = 2;
        public bool OnWake = true;
        public int WakeWindowMin = 15;
        public bool AlwaysOnTyping = false;
        public int IdleSec = 3;
        public bool Paused = false;
        public string Method = "auto";
        public bool LearnLevel = true;
        public bool AutostartDone = false;

        public static string FilePath => Path.Combine(AppPaths.Dir, "swietlik.ini");

        public static Settings Load(out bool existed)
        {
            var s = new Settings();
            existed = File.Exists(FilePath);
            if (!existed) return s;

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var raw in File.ReadAllLines(FilePath))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }
            }
            catch (Exception e)
            {
                Log.Write("Nie mogę odczytać ustawień, biorę domyślne: " + e.Message);
                return s;
            }

            s.Level = Int(values, "Poziom", s.Level, 1, 3);
            s.OnWake = Bool(values, "PoWybudzeniu", s.OnWake);
            s.WakeWindowMin = Int(values, "OknoPoWybudzeniuMin", s.WakeWindowMin, 1, 1440);
            s.AlwaysOnTyping = Bool(values, "ZawszePrzyPisaniu", s.AlwaysOnTyping);
            s.IdleSec = Int(values, "ProgBezczynnosciSek", s.IdleSec, 1, 600);
            s.Paused = Bool(values, "Wstrzymany", s.Paused);
            s.LearnLevel = Bool(values, "UczPoziomu", s.LearnLevel);
            s.AutostartDone = Bool(values, "AutostartUstawiony", s.AutostartDone);
            if (values.TryGetValue("Metoda", out var m))
            {
                m = m.ToLowerInvariant();
                if (m == "auto" || m == "atk" || m == "hid") s.Method = m;
            }
            return s;
        }

        public void Save()
        {
            var sb = new StringBuilder();
            sb.AppendLine("; Świetlik – ustawienia. Zmiany z menu w zasobniku zapisują się tu same.");
            sb.AppendLine("; Po ręcznej edycji uruchom Świetlika ponownie (menu → Zakończ, potem Swietlik.exe).");
            sb.AppendLine();
            sb.AppendLine("; Jasność podświetlenia: 1 – niska, 2 – średnia, 3 – wysoka");
            sb.AppendLine("Poziom=" + Level.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("; Zapalaj po wybudzeniu, włączeniu ekranu, otwarciu klapy i odblokowaniu (1/0)");
            sb.AppendLine("PoWybudzeniu=" + (OnWake ? "1" : "0"));
            sb.AppendLine("; Przez tyle minut po wybudzeniu pierwsze dotknięcie klawiatury po przerwie znów zapala podświetlenie");
            sb.AppendLine("OknoPoWybudzeniuMin=" + WakeWindowMin.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("; Zapalaj przy każdym dotknięciu klawiatury po przerwie, także długo po wybudzeniu (1/0)");
            sb.AppendLine("ZawszePrzyPisaniu=" + (AlwaysOnTyping ? "1" : "0"));
            sb.AppendLine("; Ile sekund bez dotykania klawiatury liczy się jako przerwa");
            sb.AppendLine("ProgBezczynnosciSek=" + IdleSec.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("; Wstrzymany: 1 = nic nie zapalaj");
            sb.AppendLine("Wstrzymany=" + (Paused ? "1" : "0"));
            sb.AppendLine("; Droga sterowania: auto (wszystkie dostępne), hid (kontroler klawiatury), atk (sterownik ATKACPI)");
            sb.AppendLine("Metoda=" + Method);
            sb.AppendLine("; Zapamiętuj poziom ustawiony klawiszami Fn (tylko gdy działa droga ATK) (1/0)");
            sb.AppendLine("UczPoziomu=" + (LearnLevel ? "1" : "0"));
            sb.AppendLine("; Świetlik raz sam włączył start z Windows – dalej decyduje menu (nie zmieniaj)");
            sb.AppendLine("AutostartUstawiony=" + (AutostartDone ? "1" : "0"));
            try
            {
                AppPaths.Ensure();
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(true));
            }
            catch (Exception e)
            {
                Log.Write("Nie mogę zapisać ustawień: " + e.Message);
            }
        }

        static int Int(Dictionary<string, string> v, string key, int def, int min, int max)
        {
            if (!v.TryGetValue(key, out var s) || !int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                return def;
            return Math.Max(min, Math.Min(max, n));
        }

        static bool Bool(Dictionary<string, string> v, string key, bool def)
        {
            if (!v.TryGetValue(key, out var s)) return def;
            s = s.ToLowerInvariant();
            if (s == "1" || s == "tak" || s == "true") return true;
            if (s == "0" || s == "nie" || s == "false") return false;
            return def;
        }
    }

    internal static class Log
    {
        static readonly object Gate = new object();
        const long MaxBytes = 512 * 1024;

        public static string FilePath => Path.Combine(AppPaths.Dir, "swietlik.log");

        public static void Write(string message)
        {
            try
            {
                lock (Gate)
                {
                    AppPaths.Ensure();
                    var fi = new FileInfo(FilePath);
                    if (fi.Exists && fi.Length > MaxBytes)
                    {
                        string old = FilePath + ".1";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(FilePath, old);
                    }
                    File.AppendAllText(FilePath,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  " + message + Environment.NewLine,
                        new UTF8Encoding(false));
                }
            }
            catch
            {
                // log nigdy nie może wywrócić aplikacji
            }
        }

        public static string Tail(int lines)
        {
            try
            {
                lock (Gate)
                {
                    if (!File.Exists(FilePath)) return "(log jest pusty)";
                    var all = File.ReadAllLines(FilePath);
                    int from = Math.Max(0, all.Length - lines);
                    return string.Join(Environment.NewLine, all, from, all.Length - from);
                }
            }
            catch (Exception e)
            {
                return "(nie mogę odczytać logu: " + e.Message + ")";
            }
        }
    }
}
