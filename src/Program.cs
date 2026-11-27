using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace Relumine
{
    internal static class Program
    {
        public const string ProjectUrl = "https://github.com/excursor/relumine";

        public static string Version => Assembly.GetExecutingAssembly().GetName().Version.ToString(3);

        /// <summary>ARM64 on Snapdragon (native with .NET Framework 4.8.1), AMD64 on x64 or under emulation.</summary>
        public static string ProcessArch => Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") ?? "?";

        [STAThread]
        static int Main(string[] args)
        {
            AppPaths.Ensure();
            string cmd = args.Length > 0 ? args[0].Trim().TrimStart('-', '/').ToLowerInvariant() : "";
            var t = Strings.T;

            if (cmd == "diag" || cmd == "diagnostics")
            {
                string path = Diagnostics.WriteReport(Settings.Load(out _));
                OpenInNotepad(path);
                return 0;
            }

            if (cmd == "set" || cmd == "level")
            {
                if (args.Length < 2 || !int.TryParse(args[1], out int level) || level < 0 || level > 3)
                {
                    MessageBox.Show(t.Help, "Relumine", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 2;
                }
                var settings = Settings.Load(out _);
                var result = new Backlight { Method = settings.Method }.Set(level);
                Log.Write($"Command line: level {level} → {result.Summary}");
                return result.Ok ? 0 : 1;
            }

            if (cmd.Length > 0)
            {
                MessageBox.Show(t.Help, "Relumine", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            using (var single = new Mutex(true, @"Local\Relumine.SingleInstance", out bool createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(t.AlreadyRunning, "Relumine", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => Log.Write("Error: " + e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("Fatal error: " + e.ExceptionObject);

                var settings = Settings.Load(out bool existed);
                Application.Run(new TrayApp(settings, existed));
                GC.KeepAlive(single);
            }
            return 0;
        }

        public static void OpenInNotepad(string path)
        {
            try
            {
                Process.Start("notepad.exe", "\"" + path + "\"");
            }
            catch (Exception e)
            {
                Log.Write("Can't open Notepad: " + e.Message);
            }
        }

        public static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception e)
            {
                Log.Write("Can't open " + url + ": " + e.Message);
            }
        }
    }
}
