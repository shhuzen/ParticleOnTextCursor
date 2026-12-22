using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ParticleOnTextCursor
{
    public class EffectEditorForm : Form
    {
        public EffectPreset EditedPreset { get; private set; }

        private TextBox _txtName;
        private ComboBox _cmbShape;
        private TextBox _txtSymbols;
        private TextBox _txtImagePath;
        private Button _btnBrowseImage;
        private NumericUpDown _numImageSize;
        private ListBox _lstColors;
        private NumericUpDown _numMinSize;
        private NumericUpDown _numMaxSize;
        private NumericUpDown _numGravity;
        private NumericUpDown _numSpread;
        private NumericUpDown _numVelocity;
        private NumericUpDown _numMinLife;
        private NumericUpDown _numMaxLife;
        private CheckBox _chkShrink;
        private Panel _previewPanel;

        private readonly ParticleEmitter _previewEmitter = new ParticleEmitter();
        private readonly Timer _previewTimer = new Timer();
        private int _emitTickCounter;
        private bool _suppressEvents;

        public EffectEditorForm(EffectPreset sourcePreset)
        {
            EditedPreset = sourcePreset != null ? sourcePreset.Clone(false) : new EffectPreset();
            if (string.IsNullOrEmpty(EditedPreset.Id))
            {
                EditedPreset.Id = Guid.NewGuid().ToString("N");
            }
            EditedPreset.IsBuiltIn = false;

            BuildUi();
            LoadPresetToControls();

            _previewTimer.Interval = 22;
            _previewTimer.Tick += PreviewTimer_Tick;
            _previewTimer.Start();
        }

        private void BuildUi()
        {
            Text = "Конструктор своего эффекта";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(575, 560);
            Font = new Font("Segoe UI", 9F);

            int leftLabel = 16;
            int leftInput = 165;
            int y = 16;

            Controls.Add(new Label { Text = "Название эффекта:", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _txtName = new TextBox { Location = new Point(leftInput, y), Width = 200 };
            Controls.Add(_txtName);

            Controls.Add(new Label { Text = "Предпросмотр:", Location = new Point(382, 16), AutoSize = true });
            _previewPanel = new DoubleBufferedPanel
            {
                Location = new Point(382, 38),
                Size = new Size(176, 176),
                BackColor = Color.FromArgb(255, 18, 22, 32),
                BorderStyle = BorderStyle.FixedSingle
            };
            _previewPanel.Paint += PreviewPanel_Paint;
            Controls.Add(_previewPanel);

            y += 32;
            Controls.Add(new Label { Text = "Форма частиц:", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _cmbShape = new ComboBox
            {
                Location = new Point(leftInput, y),
                Width = 200,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbShape.Items.AddRange(new object[]
            {
                "Квадрат",
                "Круг",
                "Звезда",
                "Искра-луч",
                "Кольцо",
                "Свои символы / текст",
                "Своя картинка / GIF"
            });
            _cmbShape.SelectedIndexChanged += (s, e) =>
            {
                UpdateShapeSpecificControls();
                SyncControlsToPreset();
            };
            Controls.Add(_cmbShape);

            y += 32;
            Controls.Add(new Label { Text = "Символы (через пробел):", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _txtSymbols = new TextBox { Location = new Point(leftInput, y), Width = 200 };
            _txtSymbols.TextChanged += (s, e) => SyncControlsToPreset();
            Controls.Add(_txtSymbols);

            y += 32;
            Controls.Add(new Label { Text = "Файл GIF / PNG:", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _txtImagePath = new TextBox { Location = new Point(leftInput, y), Width = 148, ReadOnly = true };
            _btnBrowseImage = new Button { Text = "...", Location = new Point(leftInput + 154, y - 1), Size = new Size(46, 24) };
            _btnBrowseImage.Click += BtnBrowseImage_Click;
            Controls.Add(_txtImagePath);
            Controls.Add(_btnBrowseImage);

            y += 32;
            Controls.Add(new Label { Text = "Размер GIF / PNG (px):", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _numImageSize = new NumericUpDown { Location = new Point(leftInput, y), Width = 85, Minimum = 16, Maximum = 160, Increment = 4 };
            _numImageSize.ValueChanged += (s, e) => SyncControlsToPreset();
            Controls.Add(_numImageSize);

            y += 34;
            Controls.Add(new Label { Text = "Размер частиц от / до:", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _numMinSize = new NumericUpDown { Location = new Point(leftInput, y), Width = 75, Minimum = 2, Maximum = 40 };
            _numMaxSize = new NumericUpDown { Location = new Point(leftInput + 90, y), Width = 75, Minimum = 2, Maximum = 50 };
            _numMinSize.ValueChanged += (s, e) => SyncControlsToPreset();
            _numMaxSize.ValueChanged += (s, e) => SyncControlsToPreset();
            Controls.Add(_numMinSize);
            Controls.Add(_numMaxSize);

            y += 32;
            Controls.Add(new Label { Text = "Гравитация (-15..30):", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _numGravity = new NumericUpDown { Location = new Point(leftInput, y), Width = 85, Minimum = -15, Maximum = 30, DecimalPlaces = 1, Increment = 1 };
            _numGravity.ValueChanged += (s, e) => SyncControlsToPreset();
            Controls.Add(_numGravity);

            y += 32;
            Controls.Add(new Label { Text = "Угол разлёта (10..360°):", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _numSpread = new NumericUpDown { Location = new Point(leftInput, y), Width = 85, Minimum = 10, Maximum = 360, Increment = 10 };
            _numSpread.ValueChanged += (s, e) => SyncControlsToPreset();
            Controls.Add(_numSpread);

            y += 32;
            Controls.Add(new Label { Text = "Базовая скорость:", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _numVelocity = new NumericUpDown { Location = new Point(leftInput, y), Width = 85, Minimum = 50, Maximum = 1200, Increment = 25 };
            _numVelocity.ValueChanged += (s, e) => SyncControlsToPreset();
            Controls.Add(_numVelocity);

            y += 32;
            Controls.Add(new Label { Text = "Жизнь (мс) от / до:", Location = new Point(leftLabel, y + 3), AutoSize = true });
            _numMinLife = new NumericUpDown { Location = new Point(leftInput, y), Width = 75, Minimum = 80, Maximum = 2000, Increment = 20 };
            _numMaxLife = new NumericUpDown { Location = new Point(leftInput + 90, y), Width = 75, Minimum = 100, Maximum = 3000, Increment = 20 };
            _numMinLife.ValueChanged += (s, e) => SyncControlsToPreset();
            _numMaxLife.ValueChanged += (s, e) => SyncControlsToPreset();
            Controls.Add(_numMinLife);
            Controls.Add(_numMaxLife);

            y += 32;
            _chkShrink = new CheckBox
            {
                Text = "Уменьшать размер частиц к концу жизни",
                Location = new Point(leftLabel, y),
                AutoSize = true
            };
            _chkShrink.CheckedChanged += (s, e) => SyncControlsToPreset();
            Controls.Add(_chkShrink);

            y += 28;
            Controls.Add(new Label { Text = "Палитра цветов:", Location = new Point(leftLabel, y), AutoSize = true });
            y += 22;

            _lstColors = new ListBox
            {
                Location = new Point(leftLabel, y),
                Size = new Size(348, 108),
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 22
            };
            _lstColors.DrawItem += LstColors_DrawItem;
            Controls.Add(_lstColors);

            Button btnAddColor = new Button { Text = "+ Добавить цвет", Location = new Point(382, y), Size = new Size(176, 32) };
            btnAddColor.Click += BtnAddColor_Click;
            Controls.Add(btnAddColor);

            Button btnRemoveColor = new Button { Text = "Удалить цвет", Location = new Point(382, y + 40), Size = new Size(176, 32) };
            btnRemoveColor.Click += BtnRemoveColor_Click;
            Controls.Add(btnRemoveColor);

            Button btnOk = new Button
            {
                Text = "Сохранить эффект",
                Location = new Point(328, 514),
                Size = new Size(134, 32),
                DialogResult = DialogResult.OK
            };
            btnOk.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtName.Text))
                {
                    MessageBox.Show(this, "Укажите название эффекта.", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
                if (_cmbShape.SelectedIndex == (int)ParticleShape.CustomImage && string.IsNullOrWhiteSpace(_txtImagePath.Text))
                {
                    MessageBox.Show(this, "Выберите файл GIF или PNG для этого эффекта.", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
                SyncControlsToPreset();
            };

            Button btnCancel = new Button
            {
                Text = "Отмена",
                Location = new Point(468, 514),
                Size = new Size(90, 32),
                DialogResult = DialogResult.Cancel
            };

            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        private void UpdateShapeSpecificControls()
        {
            bool isSym = (_cmbShape.SelectedIndex == (int)ParticleShape.TextSymbol);
            bool isImg = (_cmbShape.SelectedIndex == (int)ParticleShape.CustomImage);
            _txtSymbols.Enabled = isSym;
            _txtImagePath.Enabled = isImg;
            _btnBrowseImage.Enabled = isImg;
            _numImageSize.Enabled = isImg;
        }

        private void LoadPresetToControls()
        {
            _suppressEvents = true;
            try
            {
                _txtName.Text = EditedPreset.Name;
                _cmbShape.SelectedIndex = Math.Max(0, Math.Min(_cmbShape.Items.Count - 1, (int)EditedPreset.Shape));
                _txtSymbols.Text = EditedPreset.Symbols ?? "★ ✦ ⚡";
                _txtImagePath.Text = EditedPreset.ImagePath ?? "";
                _numImageSize.Value = ClampDecimal(EditedPreset.ImageSize > 0 ? EditedPreset.ImageSize : 48, _numImageSize.Minimum, _numImageSize.Maximum);

                _numMinSize.Value = ClampDecimal(EditedPreset.MinSize, _numMinSize.Minimum, _numMinSize.Maximum);
                _numMaxSize.Value = ClampDecimal(EditedPreset.MaxSize, _numMaxSize.Minimum, _numMaxSize.Maximum);
                _numGravity.Value = ClampDecimal((decimal)EditedPreset.Gravity, _numGravity.Minimum, _numGravity.Maximum);
                _numSpread.Value = ClampDecimal(EditedPreset.SpreadAngle, _numSpread.Minimum, _numSpread.Maximum);
                _numVelocity.Value = ClampDecimal((decimal)EditedPreset.BaseVelocity, _numVelocity.Minimum, _numVelocity.Maximum);
                _numMinLife.Value = ClampDecimal(EditedPreset.MinLifeMs, _numMinLife.Minimum, _numMinLife.Maximum);
                _numMaxLife.Value = ClampDecimal(EditedPreset.MaxLifeMs, _numMaxLife.Minimum, _numMaxLife.Maximum);
                _chkShrink.Checked = EditedPreset.ShrinkOverTime;

                _lstColors.Items.Clear();
                if (EditedPreset.ColorsHex != null)
                {
                    foreach (string hex in EditedPreset.ColorsHex)
                    {
                        _lstColors.Items.Add(hex);
                    }
                }
                if (_lstColors.Items.Count == 0)
                {
                    _lstColors.Items.Add("#00E5FF");
                }

                UpdateShapeSpecificControls();
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void SyncControlsToPreset()
        {
            if (_suppressEvents) return;
            EditedPreset.Name = _txtName.Text.Trim();
            EditedPreset.Shape = (ParticleShape)_cmbShape.SelectedIndex;
            EditedPreset.Symbols = _txtSymbols.Text;
            EditedPreset.ImagePath = _txtImagePath.Text;
            EditedPreset.ImageSize = (int)_numImageSize.Value;
            EditedPreset.MinSize = (int)_numMinSize.Value;
            EditedPreset.MaxSize = (int)_numMaxSize.Value;
            EditedPreset.Gravity = (float)_numGravity.Value;
            EditedPreset.SpreadAngle = (int)_numSpread.Value;
            EditedPreset.BaseVelocity = (float)_numVelocity.Value;
            EditedPreset.MinLifeMs = (int)_numMinLife.Value;
            EditedPreset.MaxLifeMs = (int)_numMaxLife.Value;
            EditedPreset.ShrinkOverTime = _chkShrink.Checked;

            EditedPreset.ColorsHex = new List<string>();
            foreach (object item in _lstColors.Items)
            {
                EditedPreset.ColorsHex.Add(item.ToString());
            }
        }

        private void BtnBrowseImage_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Выберите GIF или PNG для эффекта";
                dlg.Filter = "Анимация и картинки (*.gif;*.png)|*.gif;*.png|Все файлы (*.*)|*.*";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _txtImagePath.Text = dlg.FileName;
                    SyncControlsToPreset();
                }
            }
        }

        private void BtnAddColor_Click(object sender, EventArgs e)
        {
            using (ColorDialog dlg = new ColorDialog())
            {
                dlg.FullOpen = true;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string hex = string.Format("#{0:X2}{1:X2}{2:X2}", dlg.Color.R, dlg.Color.G, dlg.Color.B);
                    _lstColors.Items.Add(hex);
                    SyncControlsToPreset();
                }
            }
        }

        private void BtnRemoveColor_Click(object sender, EventArgs e)
        {
            if (_lstColors.SelectedIndex >= 0 && _lstColors.Items.Count > 1)
            {
                _lstColors.Items.RemoveAt(_lstColors.SelectedIndex);
                SyncControlsToPreset();
            }
        }

        private void LstColors_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            e.DrawBackground();
            string hex = _lstColors.Items[e.Index].ToString();
            Color c = Color.DeepSkyBlue;
            try { c = ColorTranslator.FromHtml(hex); } catch { }

            Rectangle swatch = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top + 3, 28, e.Bounds.Height - 6);
            using (SolidBrush b = new SolidBrush(c))
            using (Pen p = new Pen(Color.Gray))
            {
                e.Graphics.FillRectangle(b, swatch);
                e.Graphics.DrawRectangle(p, swatch);
            }
            using (SolidBrush tb = new SolidBrush(e.ForeColor))
            {
                e.Graphics.DrawString(hex, e.Font, tb, e.Bounds.Left + 40, e.Bounds.Top + 3);
            }
            e.DrawFocusRectangle();
        }

        private void PreviewTimer_Tick(object sender, EventArgs e)
        {
            _emitTickCounter++;
            if (_emitTickCounter >= 20)
            {
                _emitTickCounter = 0;
                _previewEmitter.Emit(_previewPanel.Width * 0.5f, _previewPanel.Height * 0.6f, EditedPreset, 8, 0.7f, 0, false, -90);
            }
            _previewEmitter.Update(_previewTimer.Interval);
            _previewPanel.Invalidate();
        }

        private void PreviewPanel_Paint(object sender, PaintEventArgs e)
        {
            _previewEmitter.Render(e.Graphics);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _previewTimer.Stop();
            _previewTimer.Dispose();
            _previewEmitter.Dispose();
            base.OnFormClosed(e);
        }

        private static decimal ClampDecimal(decimal val, decimal min, decimal max)
        {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        private class DoubleBufferedPanel : Panel
        {
            public DoubleBufferedPanel()
            {
                DoubleBuffered = true;
            }
        }
    }
}
