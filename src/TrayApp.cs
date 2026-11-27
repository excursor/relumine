using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Swietlik
{
    /// <summary>Niewidoczne okno, które odbiera komunikaty o zasilaniu, ekranie, klapie i blokadzie.</summary>
    internal sealed class MessageWindow : NativeWindow, IDisposable
    {
        public delegate void Handler(ref Message m);

        readonly Handler _handler;

        public MessageWindow(Handler handler)
        {
            _handler = handler;
            // Zwykłe okno najwyższego poziomu (nigdy niepokazywane): okna „message-only”
            // nie dostają rozgłaszanego WM_POWERBROADCAST.
            CreateHandle(new CreateParams
            {
                Caption = "Swietlik",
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
                Log.Write("Błąd obsługi komunikatu 0x" + m.Msg.ToString("X") + ": " + e.Message);
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }

    /// <summary>Ikona w zasobniku i cała logika: kiedy zapalić podświetlenie.</summary>
    internal sealed class TrayApp : ApplicationContext
    {
        /// <summary>Po wybudzeniu zapalamy kilka razy, bo usługa ASUS potrafi chwilę później zgasić podświetlenie.</summary>
        static readonly int[] WakeRetriesMs = { 300, 1500, 4000, 10000 };
        const int PollIntervalMs = 250;
        const int MinInputApplyGapMs = 1500;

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
        int _displayState = -1; // 0 wył., 1 wł., 2 przyciemniony; -1 jeszcze nieznany
        int _lidState = -1;     // 0 zamknięta, 1 otwarta; -1 nieznana
        DateTime _armedUntilUtc = DateTime.MinValue;
        uint _lastInputTick;
        int _lastInputApplyTick;
        string _status = "sprawdzam…";
        bool _noControl;

        // kolejka zapalania: jedno naraz, kolejne prośby sklejają się w jedną
        int _busy, _pending;
        string _pendingReason;

        public TrayApp(Settings settings, bool firstRun)
        {
            _s = settings;
            _backlight.Method = _s.Method;

            _iconOn = LoadIcon("Swietlik.ico");
            _iconPaused = LoadIcon("SwietlikPauza.ico");

            var menu = BuildMenu();
            if (!(SynchronizationContext.Current is WindowsFormsSynchronizationContext))
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            _ui = SynchronizationContext.Current;

            _tray = new NotifyIcon { ContextMenuStrip = menu, Icon = _iconOn, Text = "Świetlik", Visible = true };
            _tray.DoubleClick += (s, e) => RequestApply("Dwuklik na ikonie", manual: true);

            _poll = new System.Windows.Forms.Timer { Interval = PollIntervalMs };
            _poll.Tick += (s, e) => PollTick();

            _window = new MessageWindow(OnMessage);
            RegisterNotifications();

            Log.Write($"Start Świetlika {Program.Version} (proces {Program.ProcessArch}), droga: {_s.Method}, poziom {_s.Level}");
            if (firstRun) _s.Save();

            if (Autostart.RunningFromTemp())
            {
                Balloon("Uruchomiono z folderu tymczasowego",
                    @"Wypakuj Świetlika z ZIP do stałego folderu, np. C:\Narzedzia\Swietlik\, i uruchom go stamtąd – inaczej nie wystartuje z Windows.",
                    ToolTipIcon.Warning);
            }
            else
            {
                if (!_s.AutostartDone)
                {
                    // Pierwsze uruchomienie ze stałego folderu: włącz start z Windows (potem decyduje menu).
                    try
                    {
                        Autostart.Enable();
                        _s.AutostartDone = true;
                        _s.Save();
                        Log.Write("Autostart włączony");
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
                if (firstRun)
                    Balloon("Świetlik działa",
                        "Ikona jest w zasobniku obok zegara. Po wybudzeniu laptopa Świetlik sam zapali podświetlenie klawiatury. Startuje razem z Windows.",
                        ToolTipIcon.Info);
            }
            RefreshUi();

            // Jakie drogi sterowania są dostępne – sprawdzamy w tle.
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string found = _backlight.Describe(out bool any);
                Log.Write("Sterowanie: " + found);
                _ui.Post(__ =>
                {
                    _status = found;
                    _noControl = !any;
                    RefreshUi();
                    if (!any)
                        Balloon("Nie widzę sterowania podświetleniem",
                            "Kliknij ikonę Świetlika prawym przyciskiem i wybierz Diagnostyka.", ToolTipIcon.Warning);
                }, null);
            });

            // Logowanie traktujemy jak wybudzenie.
            OnWake("Start");
        }

        // ---------- zdarzenia systemu ----------

        void RegisterNotifications()
        {
            var display = Native.GUID_CONSOLE_DISPLAY_STATE;
            _displayNotify = Native.RegisterPowerSettingNotification(_window.Handle, ref display, Native.DEVICE_NOTIFY_WINDOW_HANDLE);
            if (_displayNotify == IntPtr.Zero)
                Log.Write("Brak powiadomień o ekranie, błąd " + Marshal.GetLastWin32Error());

            var lid = Native.GUID_LIDSWITCH_STATE_CHANGE;
            _lidNotify = Native.RegisterPowerSettingNotification(_window.Handle, ref lid, Native.DEVICE_NOTIFY_WINDOW_HANDLE);
            if (_lidNotify == IntPtr.Zero)
                Log.Write("Brak powiadomień o klapie, błąd " + Marshal.GetLastWin32Error());

            if (!Native.WTSRegisterSessionNotification(_window.Handle, Native.NOTIFY_FOR_THIS_SESSION))
                Log.Write("Brak powiadomień o blokadzie, błąd " + Marshal.GetLastWin32Error());
        }

        void OnMessage(ref Message m)
        {
            if (m.Msg == Native.WM_POWERBROADCAST)
            {
                long ev = m.WParam.ToInt64();
                if (ev == Native.PBT_APMSUSPEND)
                {
                    OnSleep("Usypianie");
                }
                else if (ev == Native.PBT_APMRESUMESUSPEND)
                {
                    OnWake("Wybudzenie z uśpienia");
                }
                else if (ev == Native.PBT_APMRESUMEAUTOMATIC)
                {
                    // Samo wznowienie (np. budzik systemu) – nie zapalamy, dopóki nikt nie otworzy ekranu.
                    Log.Write("Wznowienie systemu");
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
                if (code == Native.WTS_SESSION_UNLOCK) OnWake("Odblokowanie");
                else if (code == Native.WTS_SESSION_LOCK) Log.Write("Zablokowanie ekranu");
            }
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
                if (prev == -1 || prev == data) return; // pierwsze powiadomienie to tylko stan obecny
                if (data == 1 && prev == 0) OnWake("Ekran włączony");
                else if (data == 0) OnSleep("Ekran wyłączony");
            }
            else if (guid == Native.GUID_LIDSWITCH_STATE_CHANGE)
            {
                int prev = _lidState;
                _lidState = data;
                if (prev == -1 || prev == data) return;
                if (data == 1) OnWake("Klapa otwarta");
                else if (data == 0) OnSleep("Klapa zamknięta");
            }
        }

        void OnWake(string why)
        {
            _backlight.InvalidateHid();
            if (_s.Paused)
            {
                Log.Write(why + " – wstrzymany, nic nie robię");
                return;
            }
            if (!_s.OnWake)
            {
                Log.Write(why + " – zapalanie po wybudzeniu jest wyłączone");
                return;
            }
            if (_lidState == 0)
            {
                Log.Write(why + " – klapa zamknięta, pomijam");
                return;
            }

            _armedUntilUtc = DateTime.UtcNow.AddMinutes(_s.WakeWindowMin);
            Log.Write($"{why} → zapalam (poziom {_s.Level}) i pilnuję klawiatury do {DateTime.Now.AddMinutes(_s.WakeWindowMin):HH:mm}");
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

            // Droga ATK pozwala odczytać poziom – zapamiętujemy ten, który ustawiono klawiszami Fn.
            ThreadPool.QueueUserWorkItem(_ =>
            {
                int level = _backlight.ReadAtkLevel();
                if (level < 1 || level > 3 || level == _s.Level) return;
                _ui.Post(__ =>
                {
                    _s.Level = level;
                    _s.Save();
                    RefreshUi();
                    Log.Write($"Zapamiętuję poziom ustawiony klawiszami: {level}");
                }, null);
            });
        }

        // ---------- dotknięcie klawiatury ----------

        bool InWakeWindow => _s.OnWake && DateTime.UtcNow < _armedUntilUtc;

        bool PollingWanted => !_s.Paused && (_s.AlwaysOnTyping || InWakeWindow);

        void StartPolling()
        {
            if (!PollingWanted || _poll.Enabled) return;
            _lastInputTick = Native.LastInputTick();
            _poll.Start();
        }

        /// <summary>
        /// GetLastInputInfo zamiast przechwytywania klawiszy: nie czyta, co piszesz, i działa też
        /// na ekranie blokady. Zapalamy przy pierwszym dotknięciu po przerwie.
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
            RequestApply(InWakeWindow ? "Klawiatura po wybudzeniu" : "Klawiatura po przerwie");
        }

        // ---------- zapalanie ----------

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
                        r = new Backlight.Result { Ok = false, Summary = "błąd: " + e.Message };
                    }
                    Log.Write($"{reason}: poziom {level} → {r.Summary}");
                }

                Interlocked.Exchange(ref _busy, 0);
                // Prośba mogła przyjść tuż przed zwolnieniem – wtedy obsłuż ją od razu.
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
                Log.Write($"Test: zgaś → {off.Summary}; pełna → {full.Summary}; poziom {_s.Level} → {back.Summary}");
                _ui.Post(__ =>
                {
                    if (full.Ok)
                        Balloon("Test wysłany",
                            "Podświetlenie powinno było zgasnąć i zapalić się na pełną jasność. Jeśli nic się nie zmieniło, wybierz Diagnostyka.",
                            ToolTipIcon.Info);
                    else
                        Balloon("Test nieudany", full.Summary + ". Wybierz Diagnostyka.", ToolTipIcon.Warning);
                }, null);
            });
        }

        // ---------- menu ----------

        ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();

            _miStatus = new ToolStripMenuItem("Sterowanie: sprawdzam…") { Enabled = false };

            var miNow = new ToolStripMenuItem("Zapal teraz", null, (s, e) => RequestApply("Ręcznie z menu", manual: true));
            miNow.Font = new Font(miNow.Font, FontStyle.Bold);
            var miTest = new ToolStripMenuItem("Mignij (test)", null, (s, e) => TestBlink());

            var miLevel = new ToolStripMenuItem("Jasność");
            string[] names = { "", "1 – niska", "2 – średnia", "3 – wysoka" };
            for (int i = 1; i <= 3; i++)
            {
                int level = i;
                _miLevels[i] = new ToolStripMenuItem(names[i], null, (s, e) => SetLevel(level));
                miLevel.DropDownItems.Add(_miLevels[i]);
            }

            _miOnWake = new ToolStripMenuItem("Zapalaj po wybudzeniu", null, (s, e) =>
            {
                _s.OnWake = !_s.OnWake;
                if (!_s.OnWake) _armedUntilUtc = DateTime.MinValue;
                SaveAndRefresh();
            });
            _miAlways = new ToolStripMenuItem("Zapalaj zawsze przy pisaniu", null, (s, e) =>
            {
                _s.AlwaysOnTyping = !_s.AlwaysOnTyping;
                SaveAndRefresh();
                StartPolling();
            });
            _miPause = new ToolStripMenuItem("Wstrzymaj", null, (s, e) =>
            {
                _s.Paused = !_s.Paused;
                Log.Write(_s.Paused ? "Wstrzymano" : "Wznowiono");
                SaveAndRefresh();
                StartPolling();
            });
            _miAutostart = new ToolStripMenuItem("Uruchamiaj z Windows", null, (s, e) => ToggleAutostart());
            var miDiag = new ToolStripMenuItem("Diagnostyka…", null, (s, e) => ShowDiagnostics());
            var miLog = new ToolStripMenuItem("Otwórz log", null, (s, e) => OpenInNotepad(Log.FilePath));
            var miExit = new ToolStripMenuItem("Zakończ", null, (s, e) => ExitThread());

            menu.Items.AddRange(new ToolStripItem[]
            {
                _miStatus, new ToolStripSeparator(),
                miNow, miTest, new ToolStripSeparator(),
                miLevel, _miOnWake, _miAlways, _miPause, new ToolStripSeparator(),
                _miAutostart, miDiag, miLog, new ToolStripSeparator(),
                miExit,
            });
            menu.Opening += (s, e) => RefreshUi();
            return menu;
        }

        void SetLevel(int level)
        {
            _s.Level = level;
            SaveAndRefresh();
            RequestApply($"Wybrano poziom {level}", manual: true);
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
                    Log.Write("Autostart wyłączony");
                }
                else if (Autostart.RunningFromTemp())
                {
                    Balloon("Najpierw wypakuj Świetlika",
                        @"Ten plik leży w folderze tymczasowym. Wypakuj ZIP do stałego folderu, np. C:\Narzedzia\Swietlik\, i uruchom go stamtąd.",
                        ToolTipIcon.Warning);
                }
                else
                {
                    Autostart.Enable();
                    Log.Write("Autostart włączony");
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
                _ui.Post(__ => OpenInNotepad(path), null);
            });
        }

        static void OpenInNotepad(string path)
        {
            try
            {
                Process.Start("notepad.exe", "\"" + path + "\"");
            }
            catch (Exception e)
            {
                Log.Write("Nie mogę otworzyć Notatnika: " + e.Message);
            }
        }

        void RefreshUi()
        {
            _miStatus.Text = _noControl ? "Brak sterowania – zobacz Diagnostykę" : "Sterowanie: " + _status;
            for (int i = 1; i <= 3; i++) _miLevels[i].Checked = _s.Level == i;
            _miOnWake.Checked = _s.OnWake;
            _miAlways.Checked = _s.AlwaysOnTyping;
            _miPause.Checked = _s.Paused;
            _miAutostart.Checked = Autostart.IsEnabled();

            if (_tray == null) return;
            _tray.Icon = _s.Paused ? _iconPaused : _iconOn;
            string tip = _s.Paused ? "Świetlik – wstrzymany"
                : _noControl ? "Świetlik – brak sterowania"
                : $"Świetlik – podświetlenie, poziom {_s.Level}";
            _tray.Text = Truncate(tip, 63);
        }

        void Balloon(string title, string text, ToolTipIcon icon)
        {
            if (_tray == null) return;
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
                Log.Write("Ikona " + resource + ": " + e.Message);
            }
            return SystemIcons.Application;
        }

        protected override void ExitThreadCore()
        {
            Log.Write("Koniec pracy");
            _poll.Stop();
            try
            {
                if (_displayNotify != IntPtr.Zero) Native.UnregisterPowerSettingNotification(_displayNotify);
                if (_lidNotify != IntPtr.Zero) Native.UnregisterPowerSettingNotification(_lidNotify);
                Native.WTSUnRegisterSessionNotification(_window.Handle);
            }
            catch
            {
                // zamykamy się i tak
            }
            _tray.Visible = false;
            _tray.Dispose();
            _window.Dispose();
            base.ExitThreadCore();
        }
    }
}
