using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using Microsoft.Win32;

namespace Relumine
{
    /// <summary>Report diagnostics.txt in <see cref="AppPaths.Dir"/> – read-only, changes nothing.</summary>
    internal static class Diagnostics
    {
        const string Bios = @"HARDWARE\DESCRIPTION\System\BIOS";
        const string WinNt = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

        public static string ReportPath => Path.Combine(AppPaths.Dir, "diagnostics.txt");

        public static string WriteReport(Settings s)
        {
            string text;
            try
            {
                text = Build(s);
            }
            catch (Exception e)
            {
                text = "Diagnostics failed: " + e;
            }
            try
            {
                AppPaths.Ensure();
                File.WriteAllText(ReportPath, text, new UTF8Encoding(true));
            }
            catch (Exception e)
            {
                Log.Write("Can't save the diagnostics report: " + e.Message);
            }
            Log.Write("Diagnostics saved: " + ReportPath);
            return ReportPath;
        }

        static string Build(Settings s)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Relumine diagnostics, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Relumine version: " + Program.Version);
            sb.AppendLine();

            sb.AppendLine("== Computer ==");
            sb.AppendLine($"Windows: {Reg(WinNt, "ProductName")} {Reg(WinNt, "DisplayVersion")}, build {Reg(WinNt, "CurrentBuild")}.{Reg(WinNt, "UBR")}");
            sb.AppendLine($"Architecture: system {Reg(@"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "PROCESSOR_ARCHITECTURE")}, process {Program.ProcessArch}");
            sb.AppendLine($".NET Framework: {Environment.Version}, release {Reg(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", "Release")}");
            sb.AppendLine($"Manufacturer: {Reg(Bios, "SystemManufacturer")}");
            sb.AppendLine($"Model: {Reg(Bios, "SystemProductName")} ({Reg(Bios, "SystemFamily")})");
            sb.AppendLine($"Board: {Reg(Bios, "BaseBoardProduct")}, BIOS {Reg(Bios, "BIOSVersion")} of {Reg(Bios, "BIOSReleaseDate")}");
            sb.AppendLine();

            sb.AppendLine(@"== ATK path (driver \\.\ATKACPI) ==");
            try
            {
                uint raw = AsusAtk.ReadRaw();
                sb.AppendLine($"Device 0x00050021 state (DSTS) = 0x{raw:X8}");
                sb.AppendLine(AsusAtk.IsPresent(raw)
                    ? $"Backlight present in ACPI: level {raw & 0x7}, light bit {(raw >> 7) & 1}, ambient {(raw >> 8) & 0x7F}"
                    : "No backlight in ACPI – this path won't work.");
            }
            catch (Win32Exception e)
            {
                sb.AppendLine($"No driver or no access: error {e.NativeErrorCode} ({e.Message})");
            }
            catch (Exception e)
            {
                sb.AppendLine("Error: " + e.Message);
            }
            sb.AppendLine();

            sb.AppendLine("== HID path (ASUS keyboard controller, VID 0B05) ==");
            var errors = new List<string>();
            List<AsusHid.Collection> all;
            try
            {
                all = AsusHid.Scan(errors);
            }
            catch (Exception e)
            {
                all = new List<AsusHid.Collection>();
                sb.AppendLine("Can't list devices: " + e.Message);
            }
            if (all.Count == 0) sb.AppendLine("No ASUS HID devices found.");
            foreach (var c in all)
            {
                sb.AppendLine((c.IsTarget ? "[TARGET] " : "         ") + c);
                sb.AppendLine("         " + c.Path);
            }
            foreach (var e in errors) sb.AppendLine("Error: " + e);
            sb.AppendLine("Targets (feature report 0x5A): " + all.Count(c => c.IsTarget));
            sb.AppendLine();

            sb.AppendLine("== ASUS services ==");
            try
            {
                bool any = false;
                foreach (var svc in ServiceController.GetServices().OrderBy(x => x.ServiceName))
                {
                    using (svc)
                    {
                        string name = svc.ServiceName + " " + svc.DisplayName;
                        if (name.IndexOf("asus", StringComparison.OrdinalIgnoreCase) < 0 &&
                            name.IndexOf("armoury", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        any = true;
                        sb.AppendLine($"{svc.ServiceName} – {svc.DisplayName}: {Status(svc)}");
                    }
                }
                if (!any) sb.AppendLine("No ASUS services.");
            }
            catch (Exception e)
            {
                sb.AppendLine("Error: " + e.Message);
            }
            sb.AppendLine();

            sb.AppendLine("== Relumine ==");
            sb.AppendLine($"File: {System.Windows.Forms.Application.ExecutablePath}");
            sb.AppendLine("Edition: " + (AppPaths.Packaged ? "Microsoft Store, package " + AppPaths.PackageFamilyName : "ZIP"));
            sb.AppendLine("Data folder: " + AppPaths.Dir);
            sb.AppendLine("Start with Windows: " + (Autostart.ManagedByWindows
                ? "managed by Windows (Settings → Apps → Startup)" + (Autostart.ZipVersionStartsWithWindows() ? "; the ZIP version also starts with Windows" : "")
                : Autostart.IsEnabled() ? "on" : "off"));
            sb.AppendLine($"Settings: level {s.Level}, after wake {OnOff(s.OnWake)} (window {s.WakeWindowMin} min), " +
                          $"whenever typing {OnOff(s.AlwaysOnTyping)}, pause {s.IdleSec} s, " +
                          $"paused {OnOff(s.Paused)}, method {s.Method}");
            sb.AppendLine();
            sb.AppendLine("== Last log entries ==");
            sb.AppendLine(Log.Tail(60));
            return sb.ToString();
        }

        static string OnOff(bool b) => b ? "on" : "off";

        static string Status(ServiceController svc)
        {
            try
            {
                return svc.Status.ToString();
            }
            catch
            {
                return "?";
            }
        }

        static string Reg(string key, string value)
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(key))
                    return k?.GetValue(value)?.ToString() ?? "?";
            }
            catch
            {
                return "?";
            }
        }
    }
}
