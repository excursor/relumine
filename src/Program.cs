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

        /// <summary>Sent by a second Relumine to the running one, which then shows where its icon is.</summary>
        public static readonly int AlreadyRunningMessage = Native.RegisterWindowMessage("Relumine.AlreadyRunning");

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
                    ShowHelp();
                    return 2;
                }
                var settings = Settings.Load(out _);
                var result = new Backlight { Method = settings.Method }.Set(level);
                Log.Write($"Command line: level {level} → {result.Summary}");
                return result.Ok ? 0 : 1;
            }

            if (cmd.Length > 0)
            {
                ShowHelp();
                return 0;
            }

            using (var single = new Mutex(true, @"Local\Relumine.SingleInstance", out bool createdNew))
            {
                if (!createdNew)
                {
                    // The running Relumine shows a notification at its icon. No dialog: this also happens when
                    // two copies (e.g. the ZIP and the Store version) start with Windows.
                    if (AlreadyRunningMessage == 0 ||
                        !Native.PostMessage(Native.HWND_BROADCAST, AlreadyRunningMessage, IntPtr.Zero, IntPtr.Zero))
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

        static void ShowHelp() =>
            MessageBox.Show(string.Format(Strings.T.HelpFmt, AppPaths.Dir), "Relumine", MessageBoxButtons.OK, MessageBoxIcon.Information);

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
