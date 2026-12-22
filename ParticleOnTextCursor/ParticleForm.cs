using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ParticleOnTextCursor
{
    public partial class ParticleForm : Form
    {
        private const int WS_EX_TRANSPARENT = 0x20;
        private const int WS_EX_TOOLWINDOW = 0x80;
        private const int WS_EX_LAYERED = 0x80000;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_TOGGLE_ID = 0x4711;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NOREPEAT = 0x4000;

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint TOPMOST_FLAGS = SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly AppSettings _settings;
        private readonly ParticleEmitter _emitter = new ParticleEmitter();
        private readonly ComboTracker _combo = new ComboTracker();
        private readonly LevelUpBanner _levelUpBanner = new LevelUpBanner();
        private readonly GlobalKeyboardHook _keyboardHook = new GlobalKeyboardHook();
        private readonly Timer _renderTimer = new Timer();
        private readonly Timer _statsSaveTimer = new Timer();
        private readonly Stopwatch _frameWatch = new Stopwatch();

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _menuToggleEnabled;
        private ToolStripMenuItem _menuAutoStart;
        private ToolStripMenuItem _menuEffects;
        private SettingsForm _settingsForm;

        private bool _wasDrawing;
        private int _topMostTick;
        private bool _hotkeyRegistered;
        private bool _statsDirty;
        private Rectangle _activeMonitorLocalRect;
        private Rectangle _prevDirtyRect = Rectangle.Empty;

        // Stress-test / benchmark mode fields
        private readonly bool _benchmarkMode;
        private Timer _benchEmitTimer;
        private Stopwatch _benchWatch;
        private int _benchPaintCount;
        private int _benchEmitCount;
        private double _benchCpuStartMs;
        private long _benchPrivateStartBytes;
        private int _benchHandlesStart;

        public ParticleForm(bool openSettingsOnStart, bool benchmarkMode)
        {
            _benchmarkMode = benchmarkMode;
            InitializeComponent();

            _settings = SettingsManager.Load();

            Color keyColor = Color.FromArgb(255, 1, 1, 1);
            BackColor = keyColor;
            TransparencyKey = keyColor;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.Manual;

            FitToVirtualScreen();

            if (!_benchmarkMode)
            {
                SetupTrayIcon();
                _keyboardHook.KeyPressed += KeyboardHook_KeyPressed;
                _keyboardHook.Start();

                _statsSaveTimer.Interval = 10000;
                _statsSaveTimer.Tick += (s, e) => FlushStatsIfDirty();
                _statsSaveTimer.Start();
            }

            // Event-driven ~60 FPS timer (10ms aligns with 15.6ms Windows tick): stays stopped when idle (0% CPU)
            _renderTimer.Interval = 10;
            _renderTimer.Tick += RenderTimer_Tick;

            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;

            if (_benchmarkMode)
            {
                Shown += (s, e) => StartStressBenchmark();
            }
            else
            {
                if (openSettingsOnStart)
                {
                    Shown += (s, e) => OpenSettings();
                }

                if (_settings.CheckUpdatesOnStart)
                {
                    Shown += (s, e) => Updater.CheckOnStartupAsync(this, NotifyUpdateBalloon);
                }
            }
        }

        private void NotifyUpdateBalloon(string title, string text)
        {
            if (_trayIcon != null)
            {
                _trayIcon.BalloonTipTitle = title;
                _trayIcon.BalloonTipText = text;
                _trayIcon.ShowBalloonTip(4000);
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void WndProc(ref Message m)
        {
            if (!_benchmarkMode)
            {
                if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_TOGGLE_ID)
                {
                    ToggleEnabled();
                    return;
                }
                if (Program.ShowSettingsMessageId != 0 && m.Msg == Program.ShowSettingsMessageId)
                {
                    OpenSettings();
                    return;
                }
            }
            base.WndProc(ref m);
        }

        private void FitToVirtualScreen()
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            Bounds = vs;
            UpdateActiveMonitorFromPoint(Cursor.Position);
        }

        private void UpdateActiveMonitorFromPoint(Point screenPt)
        {
            Screen scr = Screen.FromPoint(screenPt);
            Rectangle wa = scr.WorkingArea;
            _activeMonitorLocalRect = new Rectangle(wa.Left - Left, wa.Top - Top, wa.Width, wa.Height);
        }

        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            BeginInvoke((Action)FitToVirtualScreen);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, TOPMOST_FLAGS);
            if (!_benchmarkMode)
            {
                SyncHotkeyRegistration();
            }
        }

        private void StartStressBenchmark()
        {
            Process proc = Process.GetCurrentProcess();
            proc.Refresh();
            _benchCpuStartMs = proc.TotalProcessorTime.TotalMilliseconds;
            _benchPrivateStartBytes = proc.PrivateMemorySize64;
            _benchHandlesStart = proc.HandleCount;
            _benchPaintCount = 0;
            _benchEmitCount = 0;
            _benchWatch = Stopwatch.StartNew();

            Rectangle mon = _activeMonitorLocalRect;
            float cx = mon.Left + mon.Width * 0.5f;
            float cy = mon.Top + mon.Height * 0.5f;
            EffectPreset preset = SettingsManager.GetActiveEffect(_settings);

            // Simulate 20 keystrokes/sec (1200 chars/min) for 5 seconds + firework at 2.5s
            _benchEmitTimer = new Timer { Interval = 50 };
            _benchEmitTimer.Tick += (s, e) =>
            {
                if (_benchWatch.ElapsedMilliseconds >= 5000)
                {
                    FinishStressBenchmark();
                    return;
                }

                _benchEmitCount++;
                float x = cx + (float)Math.Sin(_benchEmitCount * 0.35) * 180f + _settings.OffsetX;
                float y = cy + (float)Math.Cos(_benchEmitCount * 0.25) * 80f + _settings.OffsetY;
                _combo.RegisterHit(x, y);
                _emitter.Emit(x, y, preset, _settings.Density, _settings.SpeedMultiplier, _combo.Count, true, _settings.EmitDirectionDeg);

                if (_benchEmitCount == 50)
                {
                    _emitter.EmitFireworkShow(_activeMonitorLocalRect);
                    _levelUpBanner.Trigger(99);
                }
                EnsureRenderTimerRunning();
            };
            _benchEmitTimer.Start();
        }

        private void FinishStressBenchmark()
        {
            if (_benchEmitTimer != null)
            {
                _benchEmitTimer.Stop();
                _benchEmitTimer.Dispose();
                _benchEmitTimer = null;
            }
            _renderTimer.Stop();
            _benchWatch.Stop();

            Process proc = Process.GetCurrentProcess();
            proc.Refresh();
            double elapsedSec = Math.Max(0.1, _benchWatch.Elapsed.TotalSeconds);
            double cpuDeltaMs = proc.TotalProcessorTime.TotalMilliseconds - _benchCpuStartMs;
            double cpuPct = (cpuDeltaMs / (elapsedSec * 1000.0)) * 100.0 / Environment.ProcessorCount;
            double fps = _benchPaintCount / elapsedSec;
            double privBeforeMb = _benchPrivateStartBytes / (1024.0 * 1024.0);
            double privAfterMb = proc.PrivateMemorySize64 / (1024.0 * 1024.0);
            double wsMb = proc.WorkingSet64 / (1024.0 * 1024.0);
            int handlesDelta = proc.HandleCount - _benchHandlesStart;

            string report = string.Format(
                "Stress Benchmark ({0:0.0}s, {1} keystrokes = {2:0} keys/sec + firework)\r\n" +
                "FPS: {3:0.0} ({4} frames)\r\n" +
                "CPU Time: {5:0.0} ms (~{6:0.00}% total CPU on {7} cores)\r\n" +
                "Private RAM: {8:0.0} MB -> {9:0.0} MB (WorkingSet: {10:0.0} MB)\r\n" +
                "Handles: {11} -> {12} (delta: {13:+0;-0;0})\r\n",
                elapsedSec, _benchEmitCount, _benchEmitCount / elapsedSec,
                fps, _benchPaintCount,
                cpuDeltaMs, cpuPct, Environment.ProcessorCount,
                privBeforeMb, privAfterMb, wsMb,
                _benchHandlesStart, proc.HandleCount, handlesDelta);

            string outPath = Path.Combine(Path.GetTempPath(), "particle_benchmark.txt");
            File.WriteAllText(outPath, report);
            Application.Exit();
        }

        private void SyncHotkeyRegistration()
        {
            if (!IsHandleCreated) return;

            if (_settings.GlobalHotkeyEnabled && !_hotkeyRegistered)
            {
                _hotkeyRegistered = RegisterHotKey(Handle, HOTKEY_TOGGLE_ID, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, (uint)Keys.P);
            }
            else if (!_settings.GlobalHotkeyEnabled && _hotkeyRegistered)
            {
                UnregisterHotKey(Handle, HOTKEY_TOGGLE_ID);
                _hotkeyRegistered = false;
            }
        }

        private void SetupTrayIcon()
        {
            _trayMenu = new ContextMenuStrip();

            _menuToggleEnabled = new ToolStripMenuItem("Включить эффекты (Ctrl+Alt+P)");
            _menuToggleEnabled.Click += (s, e) => ToggleEnabled();

            _menuAutoStart = new ToolStripMenuItem("Запускать с Windows");
            _menuAutoStart.Click += (s, e) =>
            {
                bool next = !AutoStartManager.IsEnabled();
                AutoStartManager.SetEnabled(next);
                SyncTrayState();
            };

            _menuEffects = new ToolStripMenuItem("Эффект");

            ToolStripMenuItem menuSettings = new ToolStripMenuItem("Настройки...");
            menuSettings.Font = new Font(menuSettings.Font, FontStyle.Bold);
            menuSettings.Click += (s, e) => OpenSettings();

            ToolStripMenuItem menuExit = new ToolStripMenuItem("Выход");
            menuExit.Click += (s, e) => ExitApp();

            _trayMenu.Items.Add(_menuToggleEnabled);
            _trayMenu.Items.Add(_menuAutoStart);
            _trayMenu.Items.Add(_menuEffects);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(menuSettings);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(menuExit);

            _trayIcon = new NotifyIcon
            {
                ContextMenuStrip = _trayMenu,
                Visible = true,
                Text = "ParticleOnTextCursor"
            };
            _trayIcon.DoubleClick += (s, e) => OpenSettings();
            _trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Middle)
                {
                    ToggleEnabled();
                }
            };

            SyncTrayState();
        }

        private void SyncTrayState()
        {
            if (_trayIcon == null) return;

            string hk = _settings.GlobalHotkeyEnabled ? " (Ctrl+Alt+P)" : "";
            _menuToggleEnabled.Checked = _settings.Enabled;
            _menuToggleEnabled.Text = (_settings.Enabled ? "Эффекты включены" : "Эффекты выключены") + hk;
            _menuAutoStart.Checked = AutoStartManager.IsEnabled();

            _menuEffects.DropDownItems.Clear();
            List<EffectPreset> all = SettingsManager.GetAllEffects(_settings);
            foreach (EffectPreset preset in all)
            {
                EffectPreset captured = preset;
                ToolStripMenuItem item = new ToolStripMenuItem(preset.ToString())
                {
                    Checked = (preset.Id == _settings.ActiveEffectId)
                };
                item.Click += (s, e) =>
                {
                    _settings.ActiveEffectId = captured.Id;
                    SettingsManager.Save(_settings);
                    SyncTrayState();
                };
                _menuEffects.DropDownItems.Add(item);
            }

            Icon oldIcon = _trayIcon.Icon;
            _trayIcon.Icon = TrayIconHelper.CreateTrayIcon(_settings.Enabled);
            if (oldIcon != null)
            {
                oldIcon.Dispose();
            }

            EffectPreset active = SettingsManager.GetActiveEffect(_settings);
            string tooltip = string.Format("ParticleOnTextCursor ({0}) - {1}",
                _settings.Enabled ? "Вкл" : "Выкл",
                active.Name);
            if (tooltip.Length > 63)
            {
                tooltip = tooltip.Substring(0, 63);
            }
            _trayIcon.Text = tooltip;
        }

        private void ToggleEnabled()
        {
            _settings.Enabled = !_settings.Enabled;
            if (!_settings.Enabled)
            {
                _emitter.Clear();
                _combo.Reset();
                _renderTimer.Stop();
                _frameWatch.Reset();
                InvalidateDirtyRegion(Rectangle.Empty);
            }
            SettingsManager.Save(_settings);
            SyncTrayState();
        }

        public void OpenSettings()
        {
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.WindowState = FormWindowState.Normal;
                _settingsForm.BringToFront();
                _settingsForm.Activate();
                return;
            }

            _settingsForm = new SettingsForm(
                _settings,
                () =>
                {
                    SyncHotkeyRegistration();
                    if (!_settings.Enabled)
                    {
                        _emitter.Clear();
                        _combo.Reset();
                        _renderTimer.Stop();
                        _frameWatch.Reset();
                        InvalidateDirtyRegion(Rectangle.Empty);
                    }
                    SyncTrayState();
                },
                TriggerTestFirework);

            _settingsForm.Show();
            _settingsForm.BringToFront();
            _settingsForm.Activate();
        }

        private void TriggerTestFirework()
        {
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                Point center = new Point(_settingsForm.Left + _settingsForm.Width / 2, _settingsForm.Top + _settingsForm.Height / 2);
                UpdateActiveMonitorFromPoint(center);
            }
            else
            {
                UpdateActiveMonitorFromPoint(Cursor.Position);
            }
            _emitter.EmitFireworkShow(_activeMonitorLocalRect);
            _levelUpBanner.Trigger(_settings.Level);
            EnsureRenderTimerRunning();
        }

        private void EnsureRenderTimerRunning()
        {
            if (!_renderTimer.Enabled)
            {
                SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, TOPMOST_FLAGS);
                _frameWatch.Restart();
                _renderTimer.Start();
            }
        }

        private void FlushStatsIfDirty()
        {
            if (_statsDirty)
            {
                _statsDirty = false;
                SettingsManager.Save(_settings);
            }
        }

        private void KeyboardHook_KeyPressed(Keys key)
        {
            if (!_settings.Enabled || IsDisposed || !IsHandleCreated) return;

            BeginInvoke((Action)(() =>
            {
                if (!_settings.Enabled) return;

                Point screenPt;
                if (!CaretLocator.TryGetCaretScreenPoint(_settings.FallbackToMouseCursor, out screenPt))
                {
                    return;
                }

                UpdateActiveMonitorFromPoint(screenPt);

                float localX = screenPt.X - Left + _settings.OffsetX;
                float localY = screenPt.Y - Top + _settings.OffsetY;

                _combo.RegisterHit(screenPt.X - Left, screenPt.Y - Top);
                _settings.TotalKeystrokes++;
                if (_combo.Count > _settings.BestCombo)
                {
                    _settings.BestCombo = _combo.Count;
                }

                if (_settings.XpEnabled)
                {
                    _settings.CurrentXp++;
                    int req = AppSettings.GetXpRequiredForLevel(_settings.Level);
                    if (_settings.CurrentXp >= req)
                    {
                        _settings.CurrentXp -= req;
                        _settings.Level++;
                        if (_settings.FireworkOnLevelUp)
                        {
                            _emitter.EmitFireworkShow(_activeMonitorLocalRect);
                            _levelUpBanner.Trigger(_settings.Level);
                        }
                    }
                }
                _statsDirty = true;

                if (_combo.Count >= _settings.ComboThreshold)
                {
                    EffectPreset active = SettingsManager.GetActiveEffect(_settings);
                    _emitter.Emit(
                        localX,
                        localY,
                        active,
                        _settings.Density,
                        _settings.SpeedMultiplier,
                        _settings.ComboEnabled ? _combo.Count : 0,
                        _settings.ComboBoostParticles,
                        _settings.EmitDirectionDeg);
                }

                EnsureRenderTimerRunning();
            }));
        }

        private void RenderTimer_Tick(object sender, EventArgs e)
        {
            // Real elapsed time via Stopwatch prevents slow-motion on any FPS
            float dtMs = _frameWatch.IsRunning ? (float)_frameWatch.Elapsed.TotalMilliseconds : 16f;
            _frameWatch.Restart();
            if (dtMs < 1f) dtMs = 1f;
            if (dtMs > 64f) dtMs = 64f;

            _emitter.Update(dtMs);
            _levelUpBanner.Update(dtMs);
            _combo.Update(dtMs, _settings.ComboTimeoutSeconds);

            bool hasContent = _emitter.ActiveCount > 0
                || _levelUpBanner.IsActive
                || (_settings.ComboEnabled && _combo.Count >= 2);

            if (hasContent)
            {
                _topMostTick++;
                if (_topMostTick >= 60)
                {
                    _topMostTick = 0;
                    SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, TOPMOST_FLAGS);
                }

                Rectangle currRect = ComputeCurrentDirtyRect();
                InvalidateDirtyRegion(currRect);
                _wasDrawing = true;
            }
            else
            {
                if (_wasDrawing)
                {
                    InvalidateDirtyRegion(Rectangle.Empty);
                    _wasDrawing = false;
                }
                _frameWatch.Reset();
                _renderTimer.Stop();
            }
        }

        private Rectangle ComputeCurrentDirtyRect()
        {
            Rectangle union = _emitter.GetBounds();

            if (_settings.ComboEnabled && _combo.Count >= 2)
            {
                Rectangle comboEst = _combo.GetEstimatedBounds(_activeMonitorLocalRect, _settings.ComboPosition, _settings.XpEnabled);
                union = UnionNonEmpty(union, comboEst);
                union = UnionNonEmpty(union, _combo.LastBounds);
            }

            if (_levelUpBanner.IsActive)
            {
                Rectangle bannerEst = _levelUpBanner.GetEstimatedBounds(_activeMonitorLocalRect);
                union = UnionNonEmpty(union, bannerEst);
                union = UnionNonEmpty(union, _levelUpBanner.LastBounds);
            }

            return union;
        }

        private void InvalidateDirtyRegion(Rectangle currentRect)
        {
            Rectangle toRedraw = UnionNonEmpty(_prevDirtyRect, currentRect);
            if (!toRedraw.IsEmpty)
            {
                toRedraw.Inflate(8, 8);
                toRedraw.Intersect(ClientRectangle);
                if (!toRedraw.IsEmpty)
                {
                    Invalidate(toRedraw);
                }
            }
            _prevDirtyRect = currentRect;
        }

        private static Rectangle UnionNonEmpty(Rectangle a, Rectangle b)
        {
            if (a.IsEmpty) return b;
            if (b.IsEmpty) return a;
            return Rectangle.Union(a, b);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!_settings.Enabled && !_benchmarkMode) return;
            if (_benchmarkMode) _benchPaintCount++;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighSpeed;
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.PixelOffsetMode = PixelOffsetMode.HighSpeed;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;

            _emitter.Render(g);

            if ((_settings.ComboEnabled || _benchmarkMode) && _combo.Count >= 2)
            {
                int req = AppSettings.GetXpRequiredForLevel(_settings.Level);
                _combo.Render(
                    g,
                    _activeMonitorLocalRect,
                    _settings.ComboPosition,
                    _settings.ComboTimeoutSeconds,
                    _settings.XpEnabled,
                    _settings.Level,
                    _settings.CurrentXp,
                    req);
            }

            if (_levelUpBanner.IsActive)
            {
                _levelUpBanner.Render(g, _activeMonitorLocalRect);
            }
        }

        private void ExitApp()
        {
            FlushStatsIfDirty();
            _renderTimer.Stop();
            _statsSaveTimer.Stop();
            _keyboardHook.Stop();
            if (_hotkeyRegistered && IsHandleCreated)
            {
                UnregisterHotKey(Handle, HOTKEY_TOGGLE_ID);
                _hotkeyRegistered = false;
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_benchmarkMode)
            {
                FlushStatsIfDirty();
            }
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            _renderTimer.Stop();
            _renderTimer.Dispose();
            _statsSaveTimer.Stop();
            _statsSaveTimer.Dispose();
            if (_benchEmitTimer != null)
            {
                _benchEmitTimer.Stop();
                _benchEmitTimer.Dispose();
            }
            _keyboardHook.Dispose();
            _emitter.Dispose();
            _combo.Dispose();
            _levelUpBanner.Dispose();
            ImageEffectCache.Clear();

            if (_hotkeyRegistered && IsHandleCreated)
            {
                UnregisterHotKey(Handle, HOTKEY_TOGGLE_ID);
                _hotkeyRegistered = false;
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            base.OnFormClosing(e);
        }
    }
}
