using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using Microsoft.Win32;

namespace Swietlik
{
    /// <summary>Raport do pliku %LOCALAPPDATA%\Swietlik\diagnostyka.txt – tylko odczyt, niczego nie zmienia.</summary>
    internal static class Diagnostics
    {
        const string Bios = @"HARDWARE\DESCRIPTION\System\BIOS";
        const string WinNt = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

        public static string ReportPath => Path.Combine(AppPaths.Dir, "diagnostyka.txt");

        public static string WriteReport(Settings s)
        {
            string text;
            try
            {
                text = Build(s);
            }
            catch (Exception e)
            {
                text = "Błąd diagnostyki: " + e;
            }
            try
            {
                AppPaths.Ensure();
                File.WriteAllText(ReportPath, text, new UTF8Encoding(true));
            }
            catch (Exception e)
            {
                Log.Write("Nie mogę zapisać diagnostyki: " + e.Message);
            }
            Log.Write("Zapisano diagnostykę: " + ReportPath);
            return ReportPath;
        }

        static string Build(Settings s)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Świetlik – diagnostyka, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Wersja Świetlika: " + Program.Version);
            sb.AppendLine();

            sb.AppendLine("== Komputer ==");
            sb.AppendLine($"Windows: {Reg(WinNt, "ProductName")} {Reg(WinNt, "DisplayVersion")}, kompilacja {Reg(WinNt, "CurrentBuild")}.{Reg(WinNt, "UBR")}");
            sb.AppendLine($"Architektura: system {Reg(@"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "PROCESSOR_ARCHITECTURE")}, proces {Program.ProcessArch}");
            sb.AppendLine($".NET Framework: {Environment.Version}, Release {Reg(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", "Release")}");
            sb.AppendLine($"Producent: {Reg(Bios, "SystemManufacturer")}");
            sb.AppendLine($"Model: {Reg(Bios, "SystemProductName")} ({Reg(Bios, "SystemFamily")})");
            sb.AppendLine($"Płyta: {Reg(Bios, "BaseBoardProduct")}, BIOS {Reg(Bios, "BIOSVersion")} z {Reg(Bios, "BIOSReleaseDate")}");
            sb.AppendLine();

            sb.AppendLine(@"== Droga ATK (sterownik \\.\ATKACPI) ==");
            try
            {
                uint raw = AsusAtk.ReadRaw();
                sb.AppendLine($"Stan urządzenia 0x00050021 (DSTS) = 0x{raw:X8}");
                sb.AppendLine(AsusAtk.IsPresent(raw)
                    ? $"Podświetlenie jest w ACPI: poziom {raw & 0x7}, bit świecenia {(raw >> 7) & 1}, otoczenie {(raw >> 8) & 0x7F}"
                    : "Podświetlenia nie ma w ACPI – ta droga nie zadziała.");
            }
            catch (Win32Exception e)
            {
                sb.AppendLine($"Brak sterownika lub dostępu: błąd {e.NativeErrorCode} ({e.Message})");
            }
            catch (Exception e)
            {
                sb.AppendLine("Błąd: " + e.Message);
            }
            sb.AppendLine();

            sb.AppendLine("== Droga HID (kontroler klawiatury ASUS, VID 0B05) ==");
            var errors = new List<string>();
            List<AsusHid.Collection> all;
            try
            {
                all = AsusHid.Scan(errors);
            }
            catch (Exception e)
            {
                all = new List<AsusHid.Collection>();
                sb.AppendLine("Błąd wyliczania urządzeń: " + e.Message);
            }
            if (all.Count == 0) sb.AppendLine("Nie znalazłem urządzeń HID firmy ASUS.");
            foreach (var c in all)
            {
                sb.AppendLine((c.IsTarget ? "[CEL] " : "      ") + c);
                sb.AppendLine("      " + c.Path);
            }
            foreach (var e in errors) sb.AppendLine("Błąd: " + e);
            sb.AppendLine("Celów (raport 0x5A): " + all.Count(c => c.IsTarget));
            sb.AppendLine();

            sb.AppendLine("== Usługi ASUS ==");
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
                        sb.AppendLine($"{svc.ServiceName} – {svc.DisplayName}: {StatusPl(svc)}");
                    }
                }
                if (!any) sb.AppendLine("Brak usług ASUS.");
            }
            catch (Exception e)
            {
                sb.AppendLine("Błąd: " + e.Message);
            }
            sb.AppendLine();

            sb.AppendLine("== Świetlik ==");
            sb.AppendLine($"Plik: {System.Windows.Forms.Application.ExecutablePath}");
            sb.AppendLine($"Autostart: {(Autostart.IsEnabled() ? "włączony" : "wyłączony")}");
            sb.AppendLine($"Ustawienia: poziom {s.Level}, po wybudzeniu {(s.OnWake ? "tak" : "nie")} (okno {s.WakeWindowMin} min), " +
                          $"zawsze przy pisaniu {(s.AlwaysOnTyping ? "tak" : "nie")}, przerwa {s.IdleSec} s, " +
                          $"wstrzymany {(s.Paused ? "tak" : "nie")}, droga {s.Method}");
            sb.AppendLine();
            sb.AppendLine("== Ostatnie wpisy logu ==");
            sb.AppendLine(Log.Tail(60));
            return sb.ToString();
        }

        static string StatusPl(ServiceController svc)
        {
            try
            {
                switch (svc.Status)
                {
                    case ServiceControllerStatus.Running: return "działa";
                    case ServiceControllerStatus.Stopped: return "zatrzymana";
                    default: return svc.Status.ToString();
                }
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
