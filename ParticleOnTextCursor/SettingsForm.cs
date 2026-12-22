using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ParticleOnTextCursor
{
    public class SettingsForm : Form
    {
        private readonly AppSettings _settings;
        private readonly Action _onSettingsChanged;

        private CheckBox _chkEnabled;
        private CheckBox _chkAutoStart;
        private CheckBox _chkFallbackMouse;

        private ComboBox _cmbEffects;
        private Button _btnEditEffect;
        private Button _btnDeleteEffect;

        private TrackBar _trkDensity;
        private Label _lblDensityValue;
        private TrackBar _trkSpeed;
        private Label _lblSpeedValue;

        private CheckBox _chkComboEnabled;
        private CheckBox _chkComboBoost;
        private ComboBox _cmbComboPos;
        private TrackBar _trkComboTimeout;
        private Label _lblComboTimeoutValue;

        private bool _suppressEvents;

        public SettingsForm(AppSettings settings, Action onSettingsChanged)
        {
            _settings = settings;
            _onSettingsChanged = onSettingsChanged;

            BuildUi();
            LoadValues();
        }

        private void BuildUi()
        {
            Text = "Настройки - ParticleOnTextCursor";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(520, 560);
            Font = new Font("Segoe UI", 9F);

            try
            {
                Icon = TrayIconHelper.CreateTrayIcon(true);
            }
            catch
            {
            }

            int y = 14;

            // --- General Group ---
            GroupBox grpGeneral = new GroupBox
            {
                Text = "Основные",
                Location = new Point(14, y),
                Size = new Size(492, 96)
            };

            _chkEnabled = new CheckBox { Text = "Включить эффекты частиц", Location = new Point(14, 22), AutoSize = true };
            _chkAutoStart = new CheckBox { Text = "Запускать вместе с Windows", Location = new Point(14, 46), AutoSize = true };
            _chkFallbackMouse = new CheckBox { Text = "Использовать курсор мыши, если окно не отдаёт текстовый курсор", Location = new Point(14, 70), AutoSize = true };

            _chkEnabled.CheckedChanged += ControlValueChanged;
            _chkAutoStart.CheckedChanged += AutoStart_CheckedChanged;
            _chkFallbackMouse.CheckedChanged += ControlValueChanged;

            grpGeneral.Controls.AddRange(new Control[] { _chkEnabled, _chkAutoStart, _chkFallbackMouse });
            Controls.Add(grpGeneral);

            y += 106;

            // --- Effects Group ---
            GroupBox grpEffect = new GroupBox
            {
                Text = "Эффект частиц",
                Location = new Point(14, y),
                Size = new Size(492, 92)
            };

            grpEffect.Controls.Add(new Label { Text = "Текущий эффект:", Location = new Point(14, 26), AutoSize = true });
            _cmbEffects = new ComboBox
            {
                Location = new Point(130, 22),
                Width = 344,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbEffects.SelectedIndexChanged += Effects_SelectedIndexChanged;
            grpEffect.Controls.Add(_cmbEffects);

            Button btnAddEffect = new Button { Text = "+ Свой эффект", Location = new Point(14, 54), Size = new Size(120, 28) };
            btnAddEffect.Click += BtnAddEffect_Click;

            Button btnCloneEffect = new Button { Text = "Дублировать", Location = new Point(140, 54), Size = new Size(105, 28) };
            btnCloneEffect.Click += BtnCloneEffect_Click;

            _btnEditEffect = new Button { Text = "Изменить", Location = new Point(251, 54), Size = new Size(105, 28) };
            _btnEditEffect.Click += BtnEditEffect_Click;

            _btnDeleteEffect = new Button { Text = "Удалить", Location = new Point(362, 54), Size = new Size(112, 28) };
            _btnDeleteEffect.Click += BtnDeleteEffect_Click;

            grpEffect.Controls.AddRange(new Control[] { btnAddEffect, btnCloneEffect, _btnEditEffect, _btnDeleteEffect });
            Controls.Add(grpEffect);

            y += 102;

            // --- Density & Speed Group ---
            GroupBox grpPhysics = new GroupBox
            {
                Text = "Густота и скорость",
                Location = new Point(14, y),
                Size = new Size(492, 104)
            };

            grpPhysics.Controls.Add(new Label { Text = "Густота (частиц):", Location = new Point(14, 26), AutoSize = true });
            _trkDensity = new TrackBar { Location = new Point(135, 20), Width = 280, Minimum = 1, Maximum = 40, TickFrequency = 5 };
            _lblDensityValue = new Label { Location = new Point(422, 26), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            _trkDensity.ValueChanged += ControlValueChanged;

            grpPhysics.Controls.Add(new Label { Text = "Скорость:", Location = new Point(14, 66), AutoSize = true });
            _trkSpeed = new TrackBar { Location = new Point(135, 60), Width = 280, Minimum = 20, Maximum = 300, TickFrequency = 20 };
            _lblSpeedValue = new Label { Location = new Point(422, 66), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            _trkSpeed.ValueChanged += ControlValueChanged;

            grpPhysics.Controls.AddRange(new Control[] { _trkDensity, _lblDensityValue, _trkSpeed, _lblSpeedValue });
            Controls.Add(grpPhysics);

            y += 114;

            // --- Combo Counter Group ---
            GroupBox grpCombo = new GroupBox
            {
                Text = "Combo Counter (счётчик комбо)",
                Location = new Point(14, y),
                Size = new Size(492, 134)
            };

            _chkComboEnabled = new CheckBox { Text = "Включить Combo Counter", Location = new Point(14, 22), AutoSize = true };
            _chkComboBoost = new CheckBox { Text = "Усиливать частицы с ростом комбо", Location = new Point(220, 22), AutoSize = true };
            _chkComboEnabled.CheckedChanged += ControlValueChanged;
            _chkComboBoost.CheckedChanged += ControlValueChanged;

            grpCombo.Controls.Add(new Label { Text = "Позиция на экране:", Location = new Point(14, 54), AutoSize = true });
            _cmbComboPos = new ComboBox
            {
                Location = new Point(140, 50),
                Width = 220,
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

            grpCombo.Controls.Add(new Label { Text = "Сброс комбо (сек):", Location = new Point(14, 92), AutoSize = true });
            _trkComboTimeout = new TrackBar { Location = new Point(135, 86), Width = 280, Minimum = 5, Maximum = 50, TickFrequency = 5 };
            _lblComboTimeoutValue = new Label { Location = new Point(422, 92), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            _trkComboTimeout.ValueChanged += ControlValueChanged;

            grpCombo.Controls.AddRange(new Control[] { _chkComboEnabled, _chkComboBoost, _cmbComboPos, _trkComboTimeout, _lblComboTimeoutValue });
            Controls.Add(grpCombo);

            y += 144;

            // --- Live Test Area ---
            Controls.Add(new Label { Text = "Поле для проверки (печатай здесь, чтобы сразу увидеть эффект):", Location = new Point(14, y), AutoSize = true });
            TextBox txtTest = new TextBox
            {
                Location = new Point(14, y + 20),
                Width = 492,
                Text = ""
            };
            Controls.Add(txtTest);

            y += 52;

            // --- Footer Buttons ---
            Button btnReset = new Button { Text = "Сбросить по умолчанию", Location = new Point(14, y), Size = new Size(165, 30) };
            btnReset.Click += BtnReset_Click;

            Button btnClose = new Button { Text = "Готово", Location = new Point(406, y), Size = new Size(100, 30) };
            btnClose.Click += (s, e) => Close();

            Controls.Add(btnReset);
            Controls.Add(btnClose);
        }

        private void LoadValues()
        {
            _suppressEvents = true;

            _chkEnabled.Checked = _settings.Enabled;
            _chkAutoStart.Checked = AutoStartManager.IsEnabled();
            _chkFallbackMouse.Checked = _settings.FallbackToMouseCursor;

            RefreshEffectsList();

            _trkDensity.Value = Math.Max(_trkDensity.Minimum, Math.Min(_trkDensity.Maximum, _settings.Density));
            _trkSpeed.Value = Math.Max(_trkSpeed.Minimum, Math.Min(_trkSpeed.Maximum, (int)Math.Round(_settings.SpeedMultiplier * 100f)));

            _chkComboEnabled.Checked = _settings.ComboEnabled;
            _chkComboBoost.Checked = _settings.ComboBoostParticles;
            _cmbComboPos.SelectedIndex = Math.Max(0, Math.Min(_cmbComboPos.Items.Count - 1, (int)_settings.ComboPosition));
            _trkComboTimeout.Value = Math.Max(_trkComboTimeout.Minimum, Math.Min(_trkComboTimeout.Maximum, (int)Math.Round(_settings.ComboTimeoutSeconds * 10f)));

            UpdateLabels();
            _suppressEvents = false;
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
        }

        private void ControlValueChanged(object sender, EventArgs e)
        {
            if (_suppressEvents) return;

            _settings.Enabled = _chkEnabled.Checked;
            _settings.FallbackToMouseCursor = _chkFallbackMouse.Checked;
            _settings.Density = _trkDensity.Value;
            _settings.SpeedMultiplier = _trkSpeed.Value / 100.0f;
            _settings.ComboEnabled = _chkComboEnabled.Checked;
            _settings.ComboBoostParticles = _chkComboBoost.Checked;
            _settings.ComboPosition = (ComboPosition)_cmbComboPos.SelectedIndex;
            _settings.ComboTimeoutSeconds = _trkComboTimeout.Value / 10.0f;

            UpdateLabels();
            SaveAndNotify();
        }

        private void AutoStart_CheckedChanged(object sender, EventArgs e)
        {
            if (_suppressEvents) return;
            AutoStartManager.SetEnabled(_chkAutoStart.Checked);
            SaveAndNotify();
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

        private void BtnReset_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(this, "Сбросить параметры (густота, скорость, комбо) на значения по умолчанию?\nВаши сохранённые эффекты останутся.", "Сброс", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                AppSettings defaults = new AppSettings();
                _settings.Enabled = defaults.Enabled;
                _settings.Density = defaults.Density;
                _settings.SpeedMultiplier = defaults.SpeedMultiplier;
                _settings.FallbackToMouseCursor = defaults.FallbackToMouseCursor;
                _settings.ComboEnabled = defaults.ComboEnabled;
                _settings.ComboTimeoutSeconds = defaults.ComboTimeoutSeconds;
                _settings.ComboBoostParticles = defaults.ComboBoostParticles;
                _settings.ComboPosition = defaults.ComboPosition;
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
    }
}
