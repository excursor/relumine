using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Relumine
{
    /// <summary>Invisible window that receives power, display, lid and session lock messages.</summary>
    internal sealed class MessageWindow : NativeWindow, IDisposable
    {
        public delegate void Handler(ref Message m);

        readonly Handler _handler;

        public MessageWindow(Handler handler)
        {
            _handler = handler;
            // A regular top-level window that is never shown: message-only windows
            // don't receive the broadcast WM_POWERBROADCAST.
            CreateHandle(new CreateParams
            {
                Caption = "Relumine",
                Style = unchecked((int)0x80000000), // WS_POPUP
                ExStyle = 0x00000080,               // WS_EX_TOOLWINDOW
            });
        }

        protected override void WndProc(ref Message m)
        {
            try
            {
                _handler(ref m);
            }
            catch (Exception e)
            {
                Log.Write("Error handling message 0x" + m.Msg.ToString("X") + ": " + e.Message);
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }

    /// <summary>Tray icon and all the logic: when to light up the backlight.</summary>
    internal sealed class TrayApp : ApplicationContext
    {
        /// <summary>After waking we light up several times, because the ASUS service may turn the backlight off a moment later.</summary>
        static readonly int[] WakeRetriesMs = { 300, 1500, 4000, 10000 };
        const int PollIntervalMs = 250;
        const int MinInputApplyGapMs = 1500;

        readonly Strings _t = Strings.T;
        readonly Settings _s;
        readonly Backlight _backlight = new Backlight();
        readonly SynchronizationContext _ui;
        readonly NotifyIcon _tray;
        readonly MessageWindow _window;
        readonly System.Windows.Forms.Timer _poll;
        readonly Icon _iconOn;
        readonly Icon _iconPaused;

        ToolStripMenuItem _miStatus, _miOnWake, _miAlways, _miPause, _miAutostart;
        readonly ToolStripMenuItem[] _miLevels = new ToolStripMenuItem[4];

        IntPtr _displayNotify, _lidNotify;
        int _displayState = -1; // 0 off, 1 on, 2 dimmed; -1 not known yet
        int _lidState = -1;     // 0 closed, 1 open; -1 unknown
        DateTime _armedUntilUtc = DateTime.MinValue;
        uint _lastInputTick;
        int _lastInputApplyTick;
        string _status;
        bool _noControl;

        // update queue: one at a time, further requests merge into one
        int _busy, _pending;
        string _pendingReason;

        /// <summary>What a click on the current notification does (e.g. open Settings → Apps → Startup).</summary>
        Action _balloonClick;

        public TrayApp(Settings settings, bool settingsExisted)
        {
            _s = settings;
            _status = null;

            // The ZIP version takes over from Świetlik; the Store version takes over the ZIP version's settings.
            bool migrated = !AppPaths.Packaged && Legacy.Migrate(_s, settingsExisted);
            bool imported = AppPaths.Packaged && !settingsExisted && ImportZipSettings();
            bool firstRun = !settingsExisted && !migrated && !imported;
            _backlight.Method = _s.Method;

            _iconOn = LoadIcon("Relumine.ico");
            _iconPaused = LoadIcon("ReluminePaused.ico");

            var menu = BuildMenu();
            if (!(SynchronizationContext.Current is WindowsFormsSynchronizationContext))
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            _ui = SynchronizationContext.Current;

            _tray = new NotifyIcon { ContextMenuStrip = menu, Icon = _iconOn, Text = "Relumine", Visible = true };
            _tray.DoubleClick += (s, e) => RequestApply("Tray icon double-click", manual: true);
            _tray.BalloonTipClicked += (s, e) =>
            {
                var action = _balloonClick;
                _balloonClick = null;
                action?.Invoke();
            };

            _poll = new System.Windows.Forms.Timer { Interval = PollIntervalMs };
            _poll.Tick += (s, e) => PollTick();

            _window = new MessageWindow(OnMessage);
            RegisterNotifications();

            Log.Write($"Relumine {Program.Version} started (process {Program.ProcessArch}" +
                      (AppPaths.Packaged ? ", Microsoft Store package" : "") + $"), method {_s.Method}, level {_s.Level}");
            if (firstRun) _s.Save();

            if (AppPaths.Packaged)
            {
                // Windows starts the Store version through the package's StartupTask (Settings → Apps → Startup).
                if (Autostart.ZipVersionStartsWithWindows())
                    Balloon(_t.ZipAutostartTitle, _t.ZipAutostartText, ToolTipIcon.Info, Autostart.OpenStartupSettings);
                else if (imported)
                    Balloon(_t.ImportedTitle, _t.ImportedText, ToolTipIcon.Info);
                else if (firstRun)
                    Balloon(_t.RunningTitle, _t.RunningTextStore, ToolTipIcon.Info);
            }
            else if (Autostart.RunningFromTemp())
            {
                Balloon(_t.TempTitle, _t.TempText, ToolTipIcon.Warning);
            }
            else
            {
                if (!_s.AutostartDone)
                {
                    // First run from a permanent folder: start with Windows (after that the menu decides).
                    try
                    {
                        Autostart.Enable();
                        _s.AutostartDone = true;
                        _s.Save();
                        Log.Write("Start with Windows enabled");
                    }
                    catch (Exception e)
                    {
                        Log.Write("Autostart: " + e.Message);
                    }
                }
                else
                {
                    Autostart.RefreshPathIfEnabled();
                }

                if (migrated) Balloon(_t.MigratedTitle, _t.MigratedText, ToolTipIcon.Info);
                else if (firstRun) Balloon(_t.RunningTitle, _t.RunningText, ToolTipIcon.Info);
            }
            RefreshUi();

            // Which control paths are available – checked in the background.
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string found = _backlight.Describe(out bool any);
                Log.Write("Control: " + found);
                _ui.Post(__ =>
                {
                    _status = found;
                    _noControl = !any;
                    RefreshUi();
                    if (!any) Balloon(_t.NoControlTitle, _t.NoControlText, ToolTipIcon.Warning);
                }, null);
            });

            // Logging on counts as waking up.
            OnWake("Start");
        }

        // ---------- system events ----------

        void RegisterNotifications()
        {
            var display = Native.GUID_CONSOLE_DISPLAY_STATE;
            _displayNotify = Native.RegisterPowerSettingNotification(_window.Handle, ref display, Native.DEVICE_NOTIFY_WINDOW_HANDLE);
            if (_displayNotify == IntPtr.Zero)
                Log.Write("No display notifications, error " + Marshal.GetLastWin32Error());

            var lid = Native.GUID_LIDSWITCH_STATE_CHANGE;
            _lidNotify = Native.RegisterPowerSettingNotification(_window.Handle, ref lid, Native.DEVICE_NOTIFY_WINDOW_HANDLE);
            if (_lidNotify == IntPtr.Zero)
                Log.Write("No lid notifications, error " + Marshal.GetLastWin32Error());

            if (!Native.WTSRegisterSessionNotification(_window.Handle, Native.NOTIFY_FOR_THIS_SESSION))
                Log.Write("No lock notifications, error " + Marshal.GetLastWin32Error());
        }

        void OnMessage(ref Message m)
        {
            if (m.Msg == Native.WM_POWERBROADCAST)
            {
                long ev = m.WParam.ToInt64();
                if (ev == Native.PBT_APMSUSPEND)
                {
                    OnSleep("Going to sleep");
                }
                else if (ev == Native.PBT_APMRESUMESUSPEND)
                {
                    OnWake("Woke from sleep");
                }
                else if (ev == Native.PBT_APMRESUMEAUTOMATIC)
                {
                    // Resume without a user (e.g. a wake timer) – don't light up until someone turns the screen on.
                    Log.Write("System resumed");
                    _backlight.InvalidateHid();
                }
                else if (ev == Native.PBT_POWERSETTINGCHANGE && m.LParam != IntPtr.Zero)
                {
                    OnPowerSetting(m.LParam);
                }
            }
            else if (m.Msg == Native.WM_WTSSESSION_CHANGE)
            {
                long code = m.WParam.ToInt64();
                if (code == Native.WTS_SESSION_UNLOCK) OnWake("Unlocked");
                else if (code == Native.WTS_SESSION_LOCK) Log.Write("Locked");
            }
            else if (m.Msg == Program.AlreadyRunningMessage && m.Msg != 0)
            {
                // Someone started Relumine again (e.g. from the Start menu) – show where we are.
                Log.Write("Started again – already running");
                Balloon(_t.AlreadyRunningTitle, _t.AlreadyRunningText, ToolTipIcon.Info);
            }
        }

        /// <summary>Store version, first start: takes over the ZIP version's settings, if it has any.</summary>
        bool ImportZipSettings()
        {
            var zip = Settings.LoadFrom(Path.Combine(AppPaths.ZipDir, "relumine.ini"));
            if (zip == null) return false;
            _s.CopyChoicesFrom(zip);
            _s.AutostartDone = true;
            _s.Save();
            Log.Write($"Imported the ZIP version's settings (level {_s.Level})");
            return true;
        }

        void OnPowerSetting(IntPtr p)
        {
            // POWERBROADCAST_SETTING: GUID (16 B), DataLength (4 B), Data
            var guid = (Guid)Marshal.PtrToStructure(p, typeof(Guid));
            int length = Marshal.ReadInt32(p, 16);
            if (length < 4) return;
            int data = Marshal.ReadInt32(p, 20);

            if (guid == Native.GUID_CONSOLE_DISPLAY_STATE)
            {
                int prev = _displayState;
                _displayState = data;
                if (prev == -1 || prev == data) return; // the first notification is just the current state
                if (data == 1 && prev == 0) OnWake("Screen on");
                else if (data == 0) OnSleep("Screen off");
            }
            else if (guid == Native.GUID_LIDSWITCH_STATE_CHANGE)
            {
                int prev = _lidState;
                _lidState = data;
                if (prev == -1 || prev == data) return;
                if (data == 1) OnWake("Lid opened");
                else if (data == 0) OnSleep("Lid closed");
            }
        }

        void OnWake(string why)
        {
            _backlight.InvalidateHid();
            if (_s.Paused)
            {
                Log.Write(why + " – paused, doing nothing");
                return;
            }
            if (!_s.OnWake)
            {
                Log.Write(why + " – lighting up after wake is off");
                return;
            }
            if (_lidState == 0)
            {
                Log.Write(why + " – lid closed, skipping");
                return;
            }

            _armedUntilUtc = DateTime.UtcNow.AddMinutes(_s.WakeWindowMin);
            Log.Write($"{why} → lighting up (level {_s.Level}), watching the keyboard until {DateTime.Now.AddMinutes(_s.WakeWindowMin):HH:mm}");
            foreach (int ms in WakeRetriesMs)
            {
                string reason = $"{why} +{ms} ms";
                Task.Delay(ms).ContinueWith(_ => RequestApply(reason));
            }
            StartPolling();
        }

        void OnSleep(string why)
        {
            Log.Write(why);
            if (!_s.LearnLevel || _s.Method == "hid") return;

            // The ATK path can read the level – remember the one set with the Fn keys.
            ThreadPool.QueueUserWorkItem(_ =>
            {
                int level = _backlight.ReadAtkLevel();
                if (level < 1 || level > 3 || level == _s.Level) return;
                _ui.Post(__ =>
                {
                    _s.Level = level;
                    _s.Save();
                    RefreshUi();
                    Log.Write($"Remembering the level set with the Fn keys: {level}");
                }, null);
            });
        }

        // ---------- keyboard touch ----------

        bool InWakeWindow => _s.OnWake && DateTime.UtcNow < _armedUntilUtc;

        bool PollingWanted => !_s.Paused && (_s.AlwaysOnTyping || InWakeWindow);

        void StartPolling()
        {
            if (!PollingWanted || _poll.Enabled) return;
            _lastInputTick = Native.LastInputTick();
            _poll.Start();
        }

        /// <summary>
        /// GetLastInputInfo instead of a keyboard hook: it never sees what you type and it also works
        /// on the lock screen. We light up on the first touch after a pause.
        /// </summary>
        void PollTick()
        {
            if (!PollingWanted)
            {
                _poll.Stop();
                return;
            }

            uint tick = Native.LastInputTick();
            if (tick == _lastInputTick) return;
            uint gap = unchecked(tick - _lastInputTick);
            _lastInputTick = tick;
            if (gap < (uint)_s.IdleSec * 1000u) return;

            int now = Environment.TickCount;
            if (unchecked(now - _lastInputApplyTick) < MinInputApplyGapMs) return;
            _lastInputApplyTick = now;
            RequestApply(InWakeWindow ? "Keyboard touched after wake" : "Keyboard touched after a pause");
        }

        // ---------- lighting up ----------

        void RequestApply(string reason, bool manual = false)
        {
            if (!manual && (_s.Paused || _lidState == 0)) return;

            _pendingReason = reason;
            Interlocked.Exchange(ref _pending, 1);
            if (Interlocked.CompareExchange(ref _busy, 1, 0) == 0)
                ThreadPool.QueueUserWorkItem(_ => ApplyWorker());
        }

        void ApplyWorker()
        {
            while (true)
            {
                while (Interlocked.Exchange(ref _pending, 0) == 1)
                {
                    string reason = _pendingReason;
                    int level = _s.Level;
                    Backlight.Result r;
                    try
                    {
                        r = _backlight.Set(level);
                    }
                    catch (Exception e)
                    {
                        r = new Backlight.Result { Ok = false, Summary = "error: " + e.Message };
                    }
                    Log.Write($"{reason}: level {level} → {r.Summary}");
                }

                Interlocked.Exchange(ref _busy, 0);
                // A request may have arrived just before we released the flag – handle it right away.
                if (Volatile.Read(ref _pending) == 0 || Interlocked.CompareExchange(ref _busy, 1, 0) != 0) return;
            }
        }

        void TestBlink()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var off = _backlight.Set(0);
                Thread.Sleep(800);
                var full = _backlight.Set(3);
                Thread.Sleep(800);
                var back = _backlight.Set(_s.Level);
                Log.Write($"Test: off → {off.Summary}; full → {full.Summary}; level {_s.Level} → {back.Summary}");
                _ui.Post(__ =>
                {
                    if (full.Ok) Balloon(_t.TestOkTitle, _t.TestOkText, ToolTipIcon.Info);
                    else Balloon(_t.TestFailTitle, string.Format(_t.TestFailTextFmt, full.Summary), ToolTipIcon.Warning);
                }, null);
            });
        }

        // ---------- menu ----------

        ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();

            _miStatus = new ToolStripMenuItem(_t.StatusChecking) { Enabled = false };

            var miNow = new ToolStripMenuItem(_t.ApplyNow, null, (s, e) => RequestApply("Menu: light up now", manual: true));
            miNow.Font = new Font(miNow.Font, FontStyle.Bold);
            var miTest = new ToolStripMenuItem(_t.TestBlink, null, (s, e) => TestBlink());

            var miLevel = new ToolStripMenuItem(_t.Brightness);
            string[] names = { "", _t.Level1, _t.Level2, _t.Level3 };
            for (int i = 1; i <= 3; i++)
            {
                int level = i;
                _miLevels[i] = new ToolStripMenuItem(names[i], null, (s, e) => SetLevel(level));
                miLevel.DropDownItems.Add(_miLevels[i]);
            }

            _miOnWake = new ToolStripMenuItem(_t.OnWake, null, (s, e) =>
            {
                _s.OnWake = !_s.OnWake;
                if (!_s.OnWake) _armedUntilUtc = DateTime.MinValue;
                SaveAndRefresh();
            });
            _miAlways = new ToolStripMenuItem(_t.AlwaysOnTyping, null, (s, e) =>
            {
                _s.AlwaysOnTyping = !_s.AlwaysOnTyping;
                SaveAndRefresh();
                StartPolling();
            });
            _miPause = new ToolStripMenuItem(_t.Pause, null, (s, e) =>
            {
                _s.Paused = !_s.Paused;
                Log.Write(_s.Paused ? "Paused" : "Resumed");
                SaveAndRefresh();
                StartPolling();
            });
            _miAutostart = Autostart.ManagedByWindows
                ? new ToolStripMenuItem(_t.StartWithWindowsStore, null, (s, e) => Autostart.OpenStartupSettings())
                : new ToolStripMenuItem(_t.StartWithWindows, null, (s, e) => ToggleAutostart());
            var miDiag = new ToolStripMenuItem(_t.Diagnostics, null, (s, e) => ShowDiagnostics());
            var miLog = new ToolStripMenuItem(_t.OpenLog, null, (s, e) => Program.OpenInNotepad(Log.FilePath));
            var miAbout = new ToolStripMenuItem(_t.About, null, (s, e) => ShowAbout());
            var miExit = new ToolStripMenuItem(_t.Exit, null, (s, e) => ExitThread());

            menu.Items.AddRange(new ToolStripItem[]
            {
                _miStatus, new ToolStripSeparator(),
                miNow, miTest, new ToolStripSeparator(),
                miLevel, _miOnWake, _miAlways, _miPause, new ToolStripSeparator(),
                _miAutostart, miDiag, miLog, miAbout, new ToolStripSeparator(),
                miExit,
            });
            menu.Opening += (s, e) => RefreshUi();
            return menu;
        }

        void SetLevel(int level)
        {
            _s.Level = level;
            SaveAndRefresh();
            RequestApply($"Menu: level {level}", manual: true);
        }

        void SaveAndRefresh()
        {
            _s.Save();
            RefreshUi();
        }

        void ToggleAutostart()
        {
            try
            {
                _s.AutostartDone = true;
                _s.Save();
                if (Autostart.IsEnabled())
                {
                    Autostart.Disable();
                    Log.Write("Start with Windows disabled");
                }
                else if (Autostart.RunningFromTemp())
                {
                    Balloon(_t.ExtractFirstTitle, _t.ExtractFirstText, ToolTipIcon.Warning);
                }
                else
                {
                    Autostart.Enable();
                    Log.Write("Start with Windows enabled");
                }
            }
            catch (Exception e)
            {
                Log.Write("Autostart: " + e.Message);
            }
            RefreshUi();
        }

        void ShowDiagnostics()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string path = Diagnostics.WriteReport(_s);
                _ui.Post(__ => Program.OpenInNotepad(path), null);
            });
        }

        void ShowAbout()
        {
            string text = string.Format(_t.AboutFmt, Program.Version, Program.ProjectUrl);
            // An invisible topmost owner keeps the dialog in front of other windows.
            using (var owner = new Form
                   {
                       FormBorderStyle = FormBorderStyle.None,
                       ShowInTaskbar = false,
                       TopMost = true,
                       Opacity = 0,
                       StartPosition = FormStartPosition.CenterScreen,
                       Size = new Size(1, 1),
                   })
            {
                owner.Show();
                if (MessageBox.Show(owner, text, "Relumine", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    Program.OpenUrl(Program.ProjectUrl);
            }
        }

        void RefreshUi()
        {
            _miStatus.Text = _noControl ? _t.StatusNone : _status == null ? _t.StatusChecking : string.Format(_t.StatusFmt, _status);
            for (int i = 1; i <= 3; i++) _miLevels[i].Checked = _s.Level == i;
            _miOnWake.Checked = _s.OnWake;
            _miAlways.Checked = _s.AlwaysOnTyping;
            _miPause.Checked = _s.Paused;
            _miAutostart.Checked = !Autostart.ManagedByWindows && Autostart.IsEnabled();

            if (_tray == null) return;
            _tray.Icon = _s.Paused ? _iconPaused : _iconOn;
            string tip = _s.Paused ? _t.TipPaused
                : _noControl ? _t.TipNoControl
                : string.Format(_t.TipLevelFmt, _s.Level);
            _tray.Text = Truncate(tip, 63);
        }

        void Balloon(string title, string text, ToolTipIcon icon, Action onClick = null)
        {
            if (_tray == null) return;
            _balloonClick = onClick;
            _tray.BalloonTipTitle = Truncate(title, 63);
            _tray.BalloonTipText = Truncate(text, 255);
            _tray.BalloonTipIcon = icon;
            _tray.ShowBalloonTip(8000);
        }

        static string Truncate(string s, int max) => s.Length <= max ? s : s.Substring(0, max - 1) + "…";

        static Icon LoadIcon(string resource)
        {
            try
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                {
                    if (stream != null) return new Icon(stream, SystemInformation.SmallIconSize);
                }
            }
            catch (Exception e)
            {
                Log.Write("Icon " + resource + ": " + e.Message);
            }
            return SystemIcons.Application;
        }

        protected override void ExitThreadCore()
        {
            Log.Write("Exiting");
            _poll.Stop();
            try
            {
                if (_displayNotify != IntPtr.Zero) Native.UnregisterPowerSettingNotification(_displayNotify);
                if (_lidNotify != IntPtr.Zero) Native.UnregisterPowerSettingNotification(_lidNotify);
                Native.WTSUnRegisterSessionNotification(_window.Handle);
            }
            catch
            {
                // exiting anyway
            }
            _tray.Visible = false;
            _tray.Dispose();
            _window.Dispose();
            base.ExitThreadCore();
        }
    }
}
