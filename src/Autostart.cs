using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Swietlik
{
    /// <summary>Start razem z Windows: wpis w HKCU\Software\Microsoft\Windows\CurrentVersion\Run (bez uprawnień administratora).</summary>
    internal static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "Swietlik";

        static string Command => "\"" + Application.ExecutablePath + "\"";

        public static bool IsEnabled()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k?.GetValue(ValueName) is string;
            }
            catch
            {
                return false;
            }
        }

        public static void Enable()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                k.SetValue(ValueName, Command);
        }

        public static void Disable()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                k?.DeleteValue(ValueName, false);
        }

        /// <summary>Gdy plik .exe przeniesiono, poprawia ścieżkę w autostarcie.</summary>
        public static void RefreshPathIfEnabled()
        {
            try
            {
                if (!IsEnabled()) return;
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k != null && !string.Equals(k.GetValue(ValueName) as string, Command, StringComparison.OrdinalIgnoreCase))
                    {
                        k.SetValue(ValueName, Command);
                        Log.Write("Autostart: nowa ścieżka " + Command);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Write("Autostart: " + e.Message);
            }
        }

        /// <summary>Uruchomiono z folderu tymczasowego (np. prosto z wnętrza ZIP) – autostart by nie przetrwał.</summary>
        public static bool RunningFromTemp()
        {
            try
            {
                string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\') + "\\";
                return Application.ExecutablePath.StartsWith(temp, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}
