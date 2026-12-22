using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ParticleOnTextCursor
{
    public class SettingsForm : Form
    {
        private readonly AppSettings _settings;
        private readonly Action _onSettingsChanged;
        private readonly Action _onTestFirework;

        private CheckBox _chkEnabled;
        private CheckBox _chkAutoStart;
        private CheckBox _chkFallbackMouse;
        private CheckBox _chkGlobalHotkey;
        private CheckBox _chkAutoUpdate;
        private Button _btnCheckUpdates;
        private Label _lblUpdateStatus;
        private Label _lblVersion;

        private ComboBox _cmbEffects;
        private Button _btnEditEffect;
        private Button _btnDeleteEffect;

        private TrackBar _trkDensity;
        private Label _lblDensityValue;
        private TrackBar _trkSpeed;
        private Label _lblSpeedValue;
        private NumericUpDown _numOffsetX;
        private NumericUpDown _numOffsetY;
        private TrackBar _trkDirection;
        private Label _lblDirectionValue;

        private CheckBox _chkComboEnabled;
        private CheckBox _chkComboBoost;
        private ComboBox _cmbComboPos;
        private NumericUpDown _numComboThreshold;
        private TrackBar _trkComboTimeout;
        private Label _lblComboTimeoutValue;

        private CheckBox _chkXpEnabled;
        private CheckBox _chkFireworkLevelUp;
        private Label _lblStats;

        private readonly Timer _statsRefreshTimer = new Timer();
        private bool _suppressEvents;

        public SettingsForm(AppSettings settings, Action onSettingsChanged, Action onTestFirework)
        {
            _settings = settings;
            _onSettingsChanged = onSettingsChanged;
            _onTestFirework = onTestFirework;

            BuildUi();
            LoadValues();

            _statsRefreshTimer.Interval = 500;
            _statsRefreshTimer.Tick += (s, e) => UpdateStatsLabel();
            _statsRefreshTimer.Start();
        }

        private void BuildUi()
        {
            Text = "Настройки - ParticleOnTextCursor";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(540, 824);
            Font = new Font("Segoe UI", 9F);

            try
            {
                Icon = TrayIconHelper.CreateTrayIcon(true);
            }
            catch
            {
            }

            int y = 12;

            // --- General Group ---
            GroupBox grpGeneral = new GroupBox
            {
                Text = "Основные",
                Location = new Point(14, y),
                Size = new Size(512, 146)
            };

            _chkEnabled = new CheckBox { Text = "Включить эффекты частиц", Location = new Point(14, 20), AutoSize = true };
            _chkAutoStart = new CheckBox { Text = "Запускать вместе с Windows", Location = new Point(250, 20), AutoSize = true };
            _chkGlobalHotkey = new CheckBox { Text = "Глобальный хоткей Ctrl+Alt+P (быстро вкл/выкл)", Location = new Point(14, 46), AutoSize = true };
            _chkFallbackMouse = new CheckBox { Text = "Курсор мыши, если окно не отдаёт текстовый курсор", Location = new Point(14, 72), AutoSize = true };
            _chkAutoUpdate = new CheckBox { Text = "Проверять обновления при запуске", Location = new Point(14, 98), AutoSize = true };
            _lblVersion = new Label { Text = "Версия " + Updater.CurrentVersion.ToString(), Location = new Point(290, 100), AutoSize = true, ForeColor = SystemColors.GrayText };

            _chkEnabled.CheckedChanged += ControlValueChanged;
            _chkAutoStart.CheckedChanged += AutoStart_CheckedChanged;
            _chkGlobalHotkey.CheckedChanged += ControlValueChanged;
            _chkFallbackMouse.CheckedChanged += ControlValueChanged;
            _chkAutoUpdate.CheckedChanged += ControlValueChanged;

            grpGeneral.Controls.AddRange(new Control[] { _chkEnabled, _chkAutoStart, _chkGlobalHotkey, _chkFallbackMouse, _chkAutoUpdate, _lblVersion });
            Controls.Add(grpGeneral);

            y += 154;

            // --- Effects Group ---
            GroupBox grpEffect = new GroupBox
            {
                Text = "Эффект частиц (включая свои GIF / PNG)",
                Location = new Point(14, y),
                Size = new Size(512, 92)
            };

            grpEffect.Controls.Add(new Label { Text = "Текущий эффект:", Location = new Point(14, 26), AutoSize = true });
            _cmbEffects = new ComboBox
            {
                Location = new Point(130, 22),
                Width = 364,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbEffects.SelectedIndexChanged += Effects_SelectedIndexChanged;
            grpEffect.Controls.Add(_cmbEffects);

            Button btnAddEffect = new Button { Text = "+ Свой эффект", Location = new Point(14, 54), Size = new Size(124, 28) };
            btnAddEffect.Click += BtnAddEffect_Click;

            Button btnCloneEffect = new Button { Text = "Дублировать", Location = new Point(144, 54), Size = new Size(108, 28) };
            btnCloneEffect.Click += BtnCloneEffect_Click;

            _btnEditEffect = new Button { Text = "Изменить", Location = new Point(258, 54), Size = new Size(112, 28) };
            _btnEditEffect.Click += BtnEditEffect_Click;

            _btnDeleteEffect = new Button { Text = "Удалить", Location = new Point(376, 54), Size = new Size(118, 28) };
            _btnDeleteEffect.Click += BtnDeleteEffect_Click;

            grpEffect.Controls.AddRange(new Control[] { btnAddEffect, btnCloneEffect, _btnEditEffect, _btnDeleteEffect });
            Controls.Add(grpEffect);

            y += 100;

            // --- Density, Speed & Direction Group ---
            GroupBox grpPhysics = new GroupBox
            {
                Text = "Густота, скорость, смещение и направление вылета",
                Location = new Point(14, y),
                Size = new Size(512, 174)
            };

            grpPhysics.Controls.Add(new Label { Text = "Густота (частиц):", Location = new Point(14, 24), AutoSize = true });
            _trkDensity = new TrackBar { Location = new Point(138, 18), Size = new Size(292, 28), AutoSize = false, Minimum = 1, Maximum = 40, TickFrequency = 5 };
            _lblDensityValue = new Label { Location = new Point(438, 24), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            _trkDensity.ValueChanged += ControlValueChanged;

            grpPhysics.Controls.Add(new Label { Text = "Скорость:", Location = new Point(14, 60), AutoSize = true });
            _trkSpeed = new TrackBar { Location = new Point(138, 54), Size = new Size(292, 28), AutoSize = false, Minimum = 20, Maximum = 300, TickFrequency = 20 };
            _lblSpeedValue = new Label { Location = new Point(438, 60), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            _trkSpeed.ValueChanged += ControlValueChanged;

            grpPhysics.Controls.Add(new Label { Text = "Смещение X (лево/право):", Location = new Point(14, 98), AutoSize = true });
            _numOffsetX = new NumericUpDown { Location = new Point(176, 95), Width = 68, Minimum = -150, Maximum = 150, Increment = 5 };
            _numOffsetX.ValueChanged += ControlValueChanged;

            grpPhysics.Controls.Add(new Label { Text = "Смещение Y (выше/ниже):", Location = new Point(256, 98), AutoSize = true });
            _numOffsetY = new NumericUpDown { Location = new Point(422, 95), Width = 68, Minimum = -150, Maximum = 150, Increment = 5 };
            _numOffsetY.ValueChanged += ControlValueChanged;

            grpPhysics.Controls.Add(new Label { Text = "Направление:", Location = new Point(14, 136), AutoSize = true });
            _trkDirection = new TrackBar { Location = new Point(108, 130), Size = new Size(256, 28), AutoSize = false, Minimum = -180, Maximum = 180, TickFrequency = 45 };
            _lblDirectionValue = new Label { Location = new Point(372, 136), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            _trkDirection.ValueChanged += ControlValueChanged;

            grpPhysics.Controls.AddRange(new Control[]
            {
                _trkDensity, _lblDensityValue, _trkSpeed, _lblSpeedValue,
                _numOffsetX, _numOffsetY, _trkDirection, _lblDirectionValue
            });
            Controls.Add(grpPhysics);

            y += 182;

            // --- Combo Counter Group ---
            GroupBox grpCombo = new GroupBox
            {
                Text = "Combo Counter и порог старта",
                Location = new Point(14, y),
                Size = new Size(512, 134)
            };

            _chkComboEnabled = new CheckBox { Text = "Включить Combo Counter", Location = new Point(14, 22), AutoSize = true };
            _chkComboBoost = new CheckBox { Text = "Усиливать частицы с ростом комбо", Location = new Point(225, 22), AutoSize = true };
            _chkComboEnabled.CheckedChanged += ControlValueChanged;
            _chkComboBoost.CheckedChanged += ControlValueChanged;

            grpCombo.Controls.Add(new Label { Text = "Позиция:", Location = new Point(14, 54), AutoSize = true });
            _cmbComboPos = new ComboBox
            {
                Location = new Point(80, 50),
                Width = 175,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbComboPos.Items.AddRange(new object[]
            {
                "Рядом с курсором",
                "Справа сверху",
                "Справа снизу",
                "Слева сверху",
                "Слева снизу"
            });
            _cmbComboPos.SelectedIndexChanged += ControlValueChanged;

            grpCombo.Controls.Add(new Label { Text = "Порог старта (0 = сразу):", Location = new Point(272, 54), AutoSize = true });
            _numComboThreshold = new NumericUpDown
            {
                Location = new Point(430, 50),
                Width = 64,
                Minimum = 0,
                Maximum = 30
            };
            _numComboThreshold.ValueChanged += ControlValueChanged;

            grpCombo.Controls.Add(new Label { Text = "Сброс комбо (сек):", Location = new Point(14, 92), AutoSize = true });
            _trkComboTimeout = new TrackBar { Location = new Point(138, 86), Width = 292, Minimum = 5, Maximum = 50, TickFrequency = 5 };
            _lblComboTimeoutValue = new Label { Location = new Point(438, 92), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            _trkComboTimeout.ValueChanged += ControlValueChanged;

            grpCombo.Controls.AddRange(new Control[]
            {
                _chkComboEnabled, _chkComboBoost, _cmbComboPos, _numComboThreshold, _trkComboTimeout, _lblComboTimeoutValue
            });
            Controls.Add(grpCombo);

            y += 142;

            // --- XP, Levels & Records Group ---
            GroupBox grpXp = new GroupBox
            {
                Text = "Система XP, уровни и рекорды",
                Location = new Point(14, y),
                Size = new Size(512, 114)
            };

            _chkXpEnabled = new CheckBox { Text = "Включить XP и уровни", Location = new Point(14, 22), AutoSize = true };
            _chkFireworkLevelUp = new CheckBox { Text = "Фейерверк и баннер на Level Up", Location = new Point(205, 22), AutoSize = true };
            _chkXpEnabled.CheckedChanged += ControlValueChanged;
            _chkFireworkLevelUp.CheckedChanged += ControlValueChanged;

            _lblStats = new Label
            {
                Location = new Point(14, 50),
                Size = new Size(484, 22),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 20, 90, 160)
            };

            Button btnTestFirework = new Button { Text = "Тест фейерверка", Location = new Point(14, 76), Size = new Size(140, 28) };
            btnTestFirework.Click += (s, e) =>
            {
                if (_onTestFirework != null) _onTestFirework();
            };

            Button btnResetStats = new Button { Text = "Сбросить рекорды / XP", Location = new Point(164, 76), Size = new Size(160, 28) };
            btnResetStats.Click += BtnResetStats_Click;

            grpXp.Controls.AddRange(new Control[] { _chkXpEnabled, _chkFireworkLevelUp, _lblStats, btnTestFirework, btnResetStats });
            Controls.Add(grpXp);

            y += 122;

            // --- Live Test Area ---
            Controls.Add(new Label { Text = "Поле для проверки (печатай здесь, чтобы сразу увидеть эффект и XP):", Location = new Point(14, y), AutoSize = true });
            TextBox txtTest = new TextBox
            {
                Location = new Point(14, y + 20),
                Width = 512,
                Text = ""
            };
            Controls.Add(txtTest);

            y += 52;

            // --- Footer Buttons ---
            Button btnReset = new Button { Text = "Сбросить настройки", Location = new Point(14, y), Size = new Size(155, 30) };
            btnReset.Click += BtnReset_Click;

            _btnCheckUpdates = new Button { Text = "Проверить обновления", Location = new Point(180, y), Size = new Size(165, 30) };
            _btnCheckUpdates.Click += BtnCheckUpdates_Click;

            Button btnClose = new Button { Text = "Готово", Location = new Point(426, y), Size = new Size(100, 30) };
            btnClose.Click += (s, e) => Close();

            _lblUpdateStatus = new Label { Location = new Point(14, y + 36), AutoSize = true, ForeColor = SystemColors.GrayText };

            Controls.Add(btnReset);
            Controls.Add(_btnCheckUpdates);
            Controls.Add(btnClose);
            Controls.Add(_lblUpdateStatus);
        }

        private void LoadValues()
        {
            _suppressEvents = true;

            _chkEnabled.Checked = _settings.Enabled;
            _chkAutoStart.Checked = AutoStartManager.IsEnabled();
            _chkGlobalHotkey.Checked = _settings.GlobalHotkeyEnabled;
            _chkFallbackMouse.Checked = _settings.FallbackToMouseCursor;
            _chkAutoUpdate.Checked = _settings.CheckUpdatesOnStart;

            RefreshEffectsList();

            _trkDensity.Value = Math.Max(_trkDensity.Minimum, Math.Min(_trkDensity.Maximum, _settings.Density));
            _trkSpeed.Value = Math.Max(_trkSpeed.Minimum, Math.Min(_trkSpeed.Maximum, (int)Math.Round(_settings.SpeedMultiplier * 100f)));
            _numOffsetX.Value = Math.Max(_numOffsetX.Minimum, Math.Min(_numOffsetX.Maximum, _settings.OffsetX));
            _numOffsetY.Value = Math.Max(_numOffsetY.Minimum, Math.Min(_numOffsetY.Maximum, _settings.OffsetY));
            _trkDirection.Value = Math.Max(_trkDirection.Minimum, Math.Min(_trkDirection.Maximum, _settings.EmitDirectionDeg));

            _chkComboEnabled.Checked = _settings.ComboEnabled;
            _chkComboBoost.Checked = _settings.ComboBoostParticles;
            _cmbComboPos.SelectedIndex = Math.Max(0, Math.Min(_cmbComboPos.Items.Count - 1, (int)_settings.ComboPosition));
            _numComboThreshold.Value = Math.Max(_numComboThreshold.Minimum, Math.Min(_numComboThreshold.Maximum, _settings.ComboThreshold));
            _trkComboTimeout.Value = Math.Max(_trkComboTimeout.Minimum, Math.Min(_trkComboTimeout.Maximum, (int)Math.Round(_settings.ComboTimeoutSeconds * 10f)));

            _chkXpEnabled.Checked = _settings.XpEnabled;
            _chkFireworkLevelUp.Checked = _settings.FireworkOnLevelUp;

            UpdateLabels();
            UpdateStatsLabel();
            _suppressEvents = false;
        }

        private void UpdateStatsLabel()
        {
            int req = AppSettings.GetXpRequiredForLevel(_settings.Level);
            _lblStats.Text = string.Format("Уровень: {0} ({1}/{2} XP)   |   Лучшее комбо: {3}x   |   Всего нажатий: {4}",
                _settings.Level, _settings.CurrentXp, req, _settings.BestCombo, _settings.TotalKeystrokes);
        }

        private void RefreshEffectsList()
        {
            bool prevSuppress = _suppressEvents;
            _suppressEvents = true;

            _cmbEffects.Items.Clear();
            List<EffectPreset> all = SettingsManager.GetAllEffects(_settings);
            int selectedIdx = 0;
            for (int i = 0; i < all.Count; i++)
            {
                _cmbEffects.Items.Add(all[i]);
                if (all[i].Id == _settings.ActiveEffectId)
                {
                    selectedIdx = i;
                }
            }
            if (_cmbEffects.Items.Count > 0)
            {
                _cmbEffects.SelectedIndex = selectedIdx;
            }
            UpdateEffectButtons();

            _suppressEvents = prevSuppress;
        }

        private void UpdateEffectButtons()
        {
            EffectPreset selected = _cmbEffects.SelectedItem as EffectPreset;
            bool isCustom = selected != null && !selected.IsBuiltIn;
            _btnEditEffect.Enabled = isCustom;
            _btnDeleteEffect.Enabled = isCustom;
        }

        private void UpdateLabels()
        {
            _lblDensityValue.Text = _trkDensity.Value.ToString();
            _lblSpeedValue.Text = string.Format("{0:0.0}x", _trkSpeed.Value / 100.0);
            _lblComboTimeoutValue.Text = string.Format("{0:0.0} с", _trkComboTimeout.Value / 10.0);
            _lblDirectionValue.Text = FormatDirection(_trkDirection.Value);
        }

        private static string FormatDirection(int deg)
        {
            if (deg >= -112 && deg <= -68) return string.Format("Вверх ({0}°)", deg);
            if (deg > -68 && deg < -22) return string.Format("Вверх-вправо ({0}°)", deg);
            if (deg >= -22 && deg <= 22) return string.Format("Вправо ({0}°)", deg);
            if (deg > 22 && deg < 68) return string.Format("Вниз-вправо ({0}°)", deg);
            if (deg >= 68 && deg <= 112) return string.Format("Вниз ({0}°)", deg);
            if (deg > 112 && deg < 158) return string.Format("Вниз-влево ({0}°)", deg);
            if (deg < -112 && deg > -158) return string.Format("Вверх-влево ({0}°)", deg);
            return string.Format("Влево ({0}°)", deg);
        }

        private void ControlValueChanged(object sender, EventArgs e)
        {
            if (_suppressEvents) return;

            _settings.Enabled = _chkEnabled.Checked;
            _settings.GlobalHotkeyEnabled = _chkGlobalHotkey.Checked;
            _settings.FallbackToMouseCursor = _chkFallbackMouse.Checked;
            _settings.Density = _trkDensity.Value;
            _settings.SpeedMultiplier = _trkSpeed.Value / 100.0f;
            _settings.OffsetX = (int)_numOffsetX.Value;
            _settings.OffsetY = (int)_numOffsetY.Value;
            _settings.EmitDirectionDeg = _trkDirection.Value;
            _settings.ComboEnabled = _chkComboEnabled.Checked;
            _settings.ComboBoostParticles = _chkComboBoost.Checked;
            _settings.ComboPosition = (ComboPosition)_cmbComboPos.SelectedIndex;
            _settings.ComboThreshold = (int)_numComboThreshold.Value;
            _settings.ComboTimeoutSeconds = _trkComboTimeout.Value / 10.0f;
            _settings.XpEnabled = _chkXpEnabled.Checked;
            _settings.FireworkOnLevelUp = _chkFireworkLevelUp.Checked;
            _settings.CheckUpdatesOnStart = _chkAutoUpdate.Checked;

            UpdateLabels();
            SaveAndNotify();
        }

        private void AutoStart_CheckedChanged(object sender, EventArgs e)
        {
            if (_suppressEvents) return;
            AutoStartManager.SetEnabled(_chkAutoStart.Checked);
            SaveAndNotify();
        }

        private void BtnCheckUpdates_Click(object sender, EventArgs e)
        {
            _btnCheckUpdates.Enabled = false;
            _lblUpdateStatus.ForeColor = SystemColors.GrayText;
            _lblUpdateStatus.Text = "Проверяю обновления...";

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                Updater.UpdateInfo found = null;
                string error = null;
                try
                {
                    found = Updater.CheckForUpdate();
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }

                Updater.UpdateInfo info = found;
                string errorMessage = error;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || !IsHandleCreated) return;

                    if (errorMessage != null)
                    {
                        _lblUpdateStatus.ForeColor = Color.Firebrick;
                        _lblUpdateStatus.Text = "Нет связи с GitHub: " + errorMessage;
                        _btnCheckUpdates.Enabled = true;
                        return;
                    }

                    if (info == null)
                    {
                        _lblUpdateStatus.Text = "У вас последняя версия (" + Updater.CurrentVersion.ToString() + ")";
                        _btnCheckUpdates.Enabled = true;
                        return;
                    }

                    _lblUpdateStatus.Text = "Доступна версия " + info.VersionText + ". Скачиваю...";
                    System.Threading.ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            string file = Updater.DownloadAsset(info);
                            Updater.ApplyUpdate(file, this);
                        }
                        catch (Exception ex)
                        {
                            BeginInvoke((Action)delegate
                            {
                                if (IsDisposed || !IsHandleCreated) return;
                                _lblUpdateStatus.ForeColor = Color.Firebrick;
                                _lblUpdateStatus.Text = "Ошибка обновления: " + ex.Message;
                                _btnCheckUpdates.Enabled = true;
                            });
                        }
                    });
                });
            });
        }

        private void Effects_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateEffectButtons();
            if (_suppressEvents) return;

            EffectPreset selected = _cmbEffects.SelectedItem as EffectPreset;
            if (selected != null)
            {
                _settings.ActiveEffectId = selected.Id;
                SaveAndNotify();
            }
        }

        private void BtnAddEffect_Click(object sender, EventArgs e)
        {
            using (EffectEditorForm dlg = new EffectEditorForm(new EffectPreset()))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _settings.CustomEffects.Add(dlg.EditedPreset);
                    _settings.ActiveEffectId = dlg.EditedPreset.Id;
                    RefreshEffectsList();
                    SaveAndNotify();
                }
            }
        }

        private void BtnCloneEffect_Click(object sender, EventArgs e)
        {
            EffectPreset selected = _cmbEffects.SelectedItem as EffectPreset;
            if (selected == null) return;

            EffectPreset copy = selected.Clone(true);
            using (EffectEditorForm dlg = new EffectEditorForm(copy))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _settings.CustomEffects.Add(dlg.EditedPreset);
                    _settings.ActiveEffectId = dlg.EditedPreset.Id;
                    RefreshEffectsList();
                    SaveAndNotify();
                }
            }
        }

        private void BtnEditEffect_Click(object sender, EventArgs e)
        {
            EffectPreset selected = _cmbEffects.SelectedItem as EffectPreset;
            if (selected == null || selected.IsBuiltIn) return;

            using (EffectEditorForm dlg = new EffectEditorForm(selected))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    int idx = _settings.CustomEffects.FindIndex(x => x.Id == selected.Id);
                    if (idx >= 0)
                    {
                        _settings.CustomEffects[idx] = dlg.EditedPreset;
                        _settings.ActiveEffectId = dlg.EditedPreset.Id;
                        RefreshEffectsList();
                        SaveAndNotify();
                    }
                }
            }
        }

        private void BtnDeleteEffect_Click(object sender, EventArgs e)
        {
            EffectPreset selected = _cmbEffects.SelectedItem as EffectPreset;
            if (selected == null || selected.IsBuiltIn) return;

            if (MessageBox.Show(this, "Удалить эффект «" + selected.Name + "»?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _settings.CustomEffects.RemoveAll(x => x.Id == selected.Id);
                _settings.ActiveEffectId = "neon-sparks";
                RefreshEffectsList();
                SaveAndNotify();
            }
        }

        private void BtnResetStats_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(this, "Сбросить уровень, XP, лучшее комбо и счётчик нажатий?", "Сброс статистики", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _settings.Level = 1;
                _settings.CurrentXp = 0;
                _settings.BestCombo = 0;
                _settings.TotalKeystrokes = 0;
                UpdateStatsLabel();
                SaveAndNotify();
            }
        }

        private void BtnReset_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(this, "Сбросить параметры (густота, скорость, комбо) на значения по умолчанию?\nВаши сохранённые эффекты и статистика останутся.", "Сброс", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                AppSettings defaults = new AppSettings();
                _settings.Enabled = defaults.Enabled;
                _settings.GlobalHotkeyEnabled = defaults.GlobalHotkeyEnabled;
                _settings.Density = defaults.Density;
                _settings.SpeedMultiplier = defaults.SpeedMultiplier;
                _settings.OffsetX = defaults.OffsetX;
                _settings.OffsetY = defaults.OffsetY;
                _settings.EmitDirectionDeg = defaults.EmitDirectionDeg;
                _settings.FallbackToMouseCursor = defaults.FallbackToMouseCursor;
                _settings.ComboEnabled = defaults.ComboEnabled;
                _settings.ComboTimeoutSeconds = defaults.ComboTimeoutSeconds;
                _settings.ComboBoostParticles = defaults.ComboBoostParticles;
                _settings.ComboPosition = defaults.ComboPosition;
                _settings.ComboThreshold = defaults.ComboThreshold;
                _settings.XpEnabled = defaults.XpEnabled;
                _settings.FireworkOnLevelUp = defaults.FireworkOnLevelUp;
                _settings.ActiveEffectId = defaults.ActiveEffectId;

                LoadValues();
                SaveAndNotify();
            }
        }

        private void SaveAndNotify()
        {
            SettingsManager.Save(_settings);
            if (_onSettingsChanged != null)
            {
                _onSettingsChanged();
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _statsRefreshTimer.Stop();
            _statsRefreshTimer.Dispose();
            base.OnFormClosed(e);
        }
    }
}
