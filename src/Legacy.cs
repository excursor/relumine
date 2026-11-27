using System;
using System.Diagnostics;
using System.IO;

namespace Relumine
{
    /// <summary>
    /// Takeover from Świetlik – the first, Polish name of Relumine (version 1.0.0):
    /// closes the old app, moves its autostart to Relumine and imports its settings.
    /// </summary>
    internal static class Legacy
    {
        const string OldName = "Swietlik";

        static string OldIni => Path.Combine(AppPaths.LocalAppData, OldName, "swietlik.ini");

        /// <summary>Returns true when something was taken over (to tell the user once).</summary>
        public static bool Migrate(Settings s, bool settingsExisted)
        {
            bool migrated = CloseOldApp();

            bool hadAutostart = Autostart.RemoveValue(OldName);
            if (hadAutostart)
            {
                Log.Write("Removed Świetlik from autostart");
                migrated = true;
            }

            if (!settingsExisted && File.Exists(OldIni))
            {
                var old = Settings.LoadLegacy(OldIni);
                if (old != null)
                {
                    s.Level = old.Level;
                    s.OnWake = old.OnWake;
                    s.WakeWindowMin = old.WakeWindowMin;
                    s.AlwaysOnTyping = old.AlwaysOnTyping;
                    s.IdleSec = old.IdleSec;
                    s.Paused = old.Paused;
                    s.Method = old.Method;
                    s.LearnLevel = old.LearnLevel;
                    // The user had already decided about autostart in Świetlik – keep that decision.
                    s.AutostartDone = old.AutostartDone;
                    Log.Write($"Imported Świetlik settings (level {s.Level})");
                    migrated = true;
                }
            }

            if (hadAutostart && !Autostart.RunningFromTemp())
            {
                try
                {
                    Autostart.Enable();
                    s.AutostartDone = true;
                    Log.Write("Autostart moved from Świetlik to Relumine");
                }
                catch (Exception e)
                {
                    Log.Write("Autostart: " + e.Message);
                }
            }

            if (migrated) s.Save();
            return migrated;
        }

        /// <summary>Closes a running Świetlik so the two don't work side by side.</summary>
        static bool CloseOldApp()
        {
            bool closed = false;
            foreach (var p in Process.GetProcessesByName(OldName))
            {
                using (p)
                {
                    try
                    {
                        string product = p.MainModule?.FileVersionInfo?.ProductName ?? "";
                        if (product.IndexOf("wietlik", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        p.Kill();
                        p.WaitForExit(3000);
                        Log.Write($"Closed the old Świetlik (process {p.Id})");
                        closed = true;
                    }
                    catch (Exception e)
                    {
                        Log.Write("Can't close Świetlik: " + e.Message);
                    }
                }
            }
            return closed;
        }
    }
}
