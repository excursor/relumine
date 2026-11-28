using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Relumine
{
    internal static class AppPaths
    {
        public static readonly string LocalAppData =
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        /// <summary>Package family name when Relumine runs from its MSIX package (Microsoft Store), otherwise null.</summary>
        public static readonly string PackageFamilyName = GetPackageFamilyName();

        /// <summary>The Microsoft Store (MSIX) version.</summary>
        public static bool Packaged => PackageFamilyName != null;

        /// <summary>Folder of the ZIP version: %LOCALAPPDATA%\Relumine.</summary>
        public static readonly string ZipDir = Path.Combine(LocalAppData, "Relumine");

        /// <summary>
        /// Settings, log and diagnostics report. The ZIP version uses %LOCALAPPDATA%\Relumine. The Store version
        /// uses its package's LocalState folder: Windows would redirect its writes to %LOCALAPPDATA%\Relumine into
        /// a private copy that Notepad can't see, while this real path works for both.
        /// </summary>
        public static readonly string Dir = Packaged
            ? Path.Combine(LocalAppData, "Packages", PackageFamilyName, "LocalState")
            : ZipDir;

        public static void Ensure() => Directory.CreateDirectory(Dir);

        static string GetPackageFamilyName()
        {
            try
            {
                int length = 0;
                if (Native.GetCurrentPackageFamilyName(ref length, null) != Native.ERROR_INSUFFICIENT_BUFFER)
                    return null; // APPMODEL_ERROR_NO_PACKAGE – the ZIP version
                var name = new StringBuilder(length);
                return Native.GetCurrentPackageFamilyName(ref length, name) == 0 && name.Length > 0 ? name.ToString() : null;
            }
            catch (EntryPointNotFoundException)
            {
                return null; // Windows 7
            }
        }
    }

    /// <summary>Settings in relumine.ini (key=value) in <see cref="AppPaths.Dir"/>.</summary>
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

        public static string FilePath => Path.Combine(AppPaths.Dir, "relumine.ini");

        public static Settings Load(out bool existed)
        {
            var s = new Settings();
            existed = File.Exists(FilePath);
            if (!existed) return s;
            var values = ReadIni(FilePath);
            if (values != null)
                s.Apply(values, "Level", "RestoreOnWake", "WakeWindowMinutes", "AlwaysOnTyping", "IdleSeconds",
                        "Paused", "Method", "LearnLevel", "AutostartConfigured");
            return s;
        }

        /// <summary>Settings of another copy of Relumine (the ZIP version), or null if it has none.</summary>
        public static Settings LoadFrom(string path)
        {
            if (!File.Exists(path)) return null;
            var values = ReadIni(path);
            if (values == null) return null;
            var s = new Settings();
            s.Apply(values, "Level", "RestoreOnWake", "WakeWindowMinutes", "AlwaysOnTyping", "IdleSeconds",
                    "Paused", "Method", "LearnLevel", "AutostartConfigured");
            return s;
        }

        /// <summary>Takes over the user's choices from another copy (start with Windows stays as it is).</summary>
        public void CopyChoicesFrom(Settings other)
        {
            Level = other.Level;
            OnWake = other.OnWake;
            WakeWindowMin = other.WakeWindowMin;
            AlwaysOnTyping = other.AlwaysOnTyping;
            IdleSec = other.IdleSec;
            Paused = other.Paused;
            Method = other.Method;
            LearnLevel = other.LearnLevel;
        }

        /// <summary>Settings of Świetlik, the first (Polish) name of Relumine, stored with Polish keys.</summary>
        public static Settings LoadLegacy(string path)
        {
            var values = ReadIni(path);
            if (values == null) return null;
            var s = new Settings();
            s.Apply(values, "Poziom", "PoWybudzeniu", "OknoPoWybudzeniuMin", "ZawszePrzyPisaniu", "ProgBezczynnosciSek",
                    "Wstrzymany", "Metoda", "UczPoziomu", "AutostartUstawiony");
            return s;
        }

        static Dictionary<string, string> ReadIni(string path)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var raw in File.ReadAllLines(path))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }
                return values;
            }
            catch (Exception e)
            {
                Log.Write($"Can't read settings from {path}, using defaults: {e.Message}");
                return null;
            }
        }

        void Apply(Dictionary<string, string> v, string level, string onWake, string window, string always,
                   string idle, string paused, string method, string learn, string autostart)
        {
            Level = Int(v, level, Level, 1, 3);
            OnWake = Bool(v, onWake, OnWake);
            WakeWindowMin = Int(v, window, WakeWindowMin, 1, 1440);
            AlwaysOnTyping = Bool(v, always, AlwaysOnTyping);
            IdleSec = Int(v, idle, IdleSec, 1, 600);
            Paused = Bool(v, paused, Paused);
            LearnLevel = Bool(v, learn, LearnLevel);
            AutostartDone = Bool(v, autostart, AutostartDone);
            if (v.TryGetValue(method, out var m))
            {
                m = m.ToLowerInvariant();
                if (m == "auto" || m == "atk" || m == "hid") Method = m;
            }
        }

        public void Save()
        {
            var sb = new StringBuilder();
            sb.AppendLine("; Relumine settings. Changes made in the tray menu are saved here automatically.");
            sb.AppendLine("; After editing this file by hand, restart Relumine (tray menu → Exit, then start Relumine again).");
            sb.AppendLine();
            sb.AppendLine("; Backlight brightness: 1 – low, 2 – medium, 3 – high");
            sb.AppendLine("Level=" + Level.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("; Light up after wake, screen on, lid open and unlock (1/0)");
            sb.AppendLine("RestoreOnWake=" + Flag(OnWake));
            sb.AppendLine("; For this many minutes after waking, the first touch of the keyboard after a pause lights it up again");
            sb.AppendLine("WakeWindowMinutes=" + WakeWindowMin.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("; Light up on every touch after a pause, also long after waking (1/0)");
            sb.AppendLine("AlwaysOnTyping=" + Flag(AlwaysOnTyping));
            sb.AppendLine("; Seconds without touching the keyboard that count as a pause");
            sb.AppendLine("IdleSeconds=" + IdleSec.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("; 1 = don't light anything up");
            sb.AppendLine("Paused=" + Flag(Paused));
            sb.AppendLine("; Control path: auto (all available), hid (keyboard controller), atk (ATKACPI driver)");
            sb.AppendLine("Method=" + Method);
            sb.AppendLine("; Remember the level set with the Fn keys (only when the ATK path works) (1/0)");
            sb.AppendLine("LearnLevel=" + Flag(LearnLevel));
            sb.AppendLine("; Relumine enabled start with Windows once; after that the menu decides (don't change)");
            sb.AppendLine("AutostartConfigured=" + Flag(AutostartDone));
            try
            {
                AppPaths.Ensure();
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(true));
            }
            catch (Exception e)
            {
                Log.Write("Can't save settings: " + e.Message);
            }
        }

        static string Flag(bool b) => b ? "1" : "0";

        static int Int(Dictionary<string, string> v, string key, int def, int min, int max)
        {
            if (!v.TryGetValue(key, out var s) || !int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                return def;
            return Math.Max(min, Math.Min(max, n));
        }

        static bool Bool(Dictionary<string, string> v, string key, bool def)
        {
            if (!v.TryGetValue(key, out var s)) return def;
            switch (s.ToLowerInvariant())
            {
                case "1": case "true": case "yes": case "tak": return true;
                case "0": case "false": case "no": case "nie": return false;
                default: return def;
            }
        }
    }

    internal static class Log
    {
        static readonly object Gate = new object();
        const long MaxBytes = 512 * 1024;

        public static string FilePath => Path.Combine(AppPaths.Dir, "relumine.log");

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
                // logging must never crash the app
            }
        }

        public static string Tail(int lines)
        {
            try
            {
                lock (Gate)
                {
                    if (!File.Exists(FilePath)) return "(log is empty)";
                    var all = File.ReadAllLines(FilePath);
                    int from = Math.Max(0, all.Length - lines);
                    return string.Join(Environment.NewLine, all, from, all.Length - from);
                }
            }
            catch (Exception e)
            {
                return "(can't read the log: " + e.Message + ")";
            }
        }
    }
}
