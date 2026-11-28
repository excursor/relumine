using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Relumine
{
    /// <summary>
    /// Start with Windows. The ZIP version uses a value in HKCU\Software\Microsoft\Windows\CurrentVersion\Run
    /// (no admin rights needed). The Store version starts through the StartupTask in its package manifest,
    /// which the user switches on and off in Settings → Apps → Startup (Windows virtualizes a packaged app's
    /// HKCU writes, so a Run value written from the package would have no effect).
    /// </summary>
    internal static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "Relumine";

        static string Command => "\"" + Application.ExecutablePath + "\"";

        /// <summary>The Store version: Windows Settings controls start with Windows.</summary>
        public static bool ManagedByWindows => AppPaths.Packaged;

        public static void OpenStartupSettings() => Program.OpenUrl("ms-settings:startupapps");

        /// <summary>
        /// In the Store version: the ZIP version's Run value is still there, so both copies would start with Windows.
        /// (Reading HKCU from the package sees the real value; deleting it from here wouldn't.)
        /// </summary>
        public static bool ZipVersionStartsWithWindows()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k?.GetValue(ValueName) is string cmd &&
                           cmd.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase) < 0;
            }
            catch
            {
                return false;
            }
        }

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

        /// <summary>Removes another program's autostart value (used for Świetlik). Returns true if it existed.</summary>
        public static bool RemoveValue(string name)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k?.GetValue(name) == null) return false;
                    k.DeleteValue(name, false);
                    return true;
                }
            }
            catch (Exception e)
            {
                Log.Write($"Autostart: can't remove {name}: {e.Message}");
                return false;
            }
        }

        /// <summary>If Relumine.exe was moved, updates the path in the autostart entry.</summary>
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
                        Log.Write("Autostart: new path " + Command);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Write("Autostart: " + e.Message);
            }
        }

        /// <summary>Started from a temporary folder (e.g. straight from inside a ZIP) – autostart wouldn't survive.</summary>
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
