using System;
using System.Collections.Generic;
using System.Drawing;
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

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint TOPMOST_FLAGS = SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private readonly AppSettings _settings;
        private readonly ParticleEmitter _emitter = new ParticleEmitter();
        private readonly ComboTracker _combo = new ComboTracker();
        private readonly GlobalKeyboardHook _keyboardHook = new GlobalKeyboardHook();
        private readonly Timer _renderTimer = new Timer();

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _menuToggleEnabled;
        private ToolStripMenuItem _menuAutoStart;
        private ToolStripMenuItem _menuEffects;
        private SettingsForm _settingsForm;
        private bool _wasDrawing;
        private int _topMostTick;

        public ParticleForm(bool openSettingsOnStart)
        {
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
            SetupTrayIcon();

            _keyboardHook.KeyPressed += KeyboardHook_KeyPressed;
            _keyboardHook.Start();

            _renderTimer.Interval = 16;
            _renderTimer.Tick += RenderTimer_Tick;
            _renderTimer.Start();

            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;

            if (openSettingsOnStart)
            {
                Shown += (s, e) => OpenSettings();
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

        private void FitToVirtualScreen()
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            Bounds = vs;
        }

        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            BeginInvoke((Action)FitToVirtualScreen);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, TOPMOST_FLAGS);
        }

        private void SetupTrayIcon()
        {
            _trayMenu = new ContextMenuStrip();

            _menuToggleEnabled = new ToolStripMenuItem("Включить эффекты");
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
            _menuToggleEnabled.Checked = _settings.Enabled;
            _menuToggleEnabled.Text = _settings.Enabled ? "Эффекты включены" : "Эффекты выключены (включить)";
            _menuAutoStart.Checked = AutoStartManager.IsEnabled();

            // Rebuild effects submenu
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
                Invalidate();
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

            _settingsForm = new SettingsForm(_settings, () =>
            {
                if (!_settings.Enabled)
                {
                    _emitter.Clear();
                    _combo.Reset();
                    Invalidate();
                }
                SyncTrayState();
            });
            _settingsForm.Show();
            _settingsForm.BringToFront();
            _settingsForm.Activate();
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

                float localX = screenPt.X - Left;
                float localY = screenPt.Y - Top;

                if (_settings.ComboEnabled)
                {
                    _combo.RegisterHit(localX, localY);
                }

                EffectPreset active = SettingsManager.GetActiveEffect(_settings);
                _emitter.Emit(
                    localX,
                    localY,
                    active,
                    _settings.Density,
                    _settings.SpeedMultiplier,
                    _settings.ComboEnabled ? _combo.Count : 0,
                    _settings.ComboBoostParticles);
            }));
        }

        private void RenderTimer_Tick(object sender, EventArgs e)
        {
            _emitter.Update(_renderTimer.Interval);
            if (_settings.ComboEnabled)
            {
                _combo.Update(_renderTimer.Interval, _settings.ComboTimeoutSeconds);
            }
            else if (_combo.IsActive)
            {
                _combo.Reset();
            }

            bool hasContent = _emitter.ActiveCount > 0 || (_settings.ComboEnabled && _combo.Count >= 2);
            if (hasContent)
            {
                _topMostTick++;
                if (_topMostTick >= 30)
                {
                    _topMostTick = 0;
                    SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, TOPMOST_FLAGS);
                }
                Invalidate();
                _wasDrawing = true;
            }
            else if (_wasDrawing)
            {
                // Clear last frame once
                Invalidate();
                _wasDrawing = false;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!_settings.Enabled) return;

            Graphics g = e.Graphics;
            _emitter.Render(g);
            if (_settings.ComboEnabled && _combo.Count >= 2)
            {
                _combo.Render(g, ClientRectangle, _settings.ComboPosition, _settings.ComboTimeoutSeconds);
            }
        }

        private void ExitApp()
        {
            _renderTimer.Stop();
            _keyboardHook.Stop();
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
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            _renderTimer.Stop();
            _renderTimer.Dispose();
            _keyboardHook.Dispose();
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
