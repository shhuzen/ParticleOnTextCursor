using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ParticleOnTextCursor
{
    public class Particle
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public Color Color;
        public float LifeMs;
        public float MaxLifeMs;
        public float Size;
        public float Gravity;
        public float Rotation;
        public float RotationSpeed;
        public ParticleShape Shape;
        public string Symbol;
        public bool ShrinkOverTime;
    }

    public class ParticleEmitter
    {
        private const int MaxParticles = 600;
        private readonly Random _random = new Random();
        private readonly List<Particle> _particles = new List<Particle>();

        public int ActiveCount
        {
            get { return _particles.Count; }
        }

        public void Clear()
        {
            _particles.Clear();
        }

        public void Emit(float x, float y, EffectPreset preset, int density, float speedMultiplier, int comboCount, bool comboBoost)
        {
            if (preset == null) return;

            List<Color> colors = preset.GetColors();
            string[] symbols = preset.GetSymbolList();

            int count = Math.Max(1, density);
            float comboSpeedFactor = 1.0f;
            if (comboBoost && comboCount > 1)
            {
                int bonus = Math.Min(18, comboCount / 5);
                count += bonus;
                comboSpeedFactor = 1.0f + Math.Min(0.6f, comboCount * 0.008f);
            }

            float finalSpeedMul = Math.Max(0.2f, speedMultiplier) * comboSpeedFactor;
            int minSize = Math.Max(2, Math.Min(preset.MinSize, preset.MaxSize));
            int maxSize = Math.Max(minSize, Math.Max(preset.MinSize, preset.MaxSize));
            int minLife = Math.Max(80, Math.Min(preset.MinLifeMs, preset.MaxLifeMs));
            int maxLife = Math.Max(minLife, Math.Max(preset.MinLifeMs, preset.MaxLifeMs));
            int spread = Math.Max(10, Math.Min(360, preset.SpreadAngle));
            float baseVel = Math.Max(40f, preset.BaseVelocity);

            for (int i = 0; i < count; i++)
            {
                if (_particles.Count >= MaxParticles)
                {
                    _particles.RemoveAt(0);
                }

                double angleDeg;
                if (spread >= 360)
                {
                    angleDeg = _random.NextDouble() * 360.0;
                }
                else
                {
                    // Centered around -90 deg (straight up)
                    angleDeg = -90.0 + (_random.NextDouble() - 0.5) * spread;
                }

                double rad = angleDeg * Math.PI / 180.0;
                float speed = baseVel * (float)(0.55 + _random.NextDouble() * 0.85) * finalSpeedMul;
                float vx = (float)(Math.Cos(rad) * speed);
                float vy = (float)(Math.Sin(rad) * speed);

                float life = _random.Next(minLife, maxLife + 1);
                float size = minSize + (float)_random.NextDouble() * (maxSize - minSize);
                Color color = colors[_random.Next(colors.Count)];
                string sym = symbols[_random.Next(symbols.Length)];

                Particle p = new Particle
                {
                    X = x + (float)(_random.NextDouble() * 6.0 - 3.0),
                    Y = y + (float)(_random.NextDouble() * 6.0 - 3.0),
                    Vx = vx,
                    Vy = vy,
                    Color = color,
                    LifeMs = life,
                    MaxLifeMs = life,
                    Size = size,
                    Gravity = preset.Gravity * 100.0f,
                    Rotation = (float)(_random.NextDouble() * 360.0),
                    RotationSpeed = (float)((_random.NextDouble() - 0.5) * 360.0),
                    Shape = preset.Shape,
                    Symbol = sym,
                    ShrinkOverTime = preset.ShrinkOverTime
                };
                _particles.Add(p);
            }
        }

        public void Update(float dtMs)
        {
            float dtSec = dtMs / 1000.0f;
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                Particle p = _particles[i];
                p.LifeMs -= dtMs;
                if (p.LifeMs <= 0)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                p.X += p.Vx * dtSec;
                p.Y += p.Vy * dtSec;
                p.Vy += p.Gravity * dtSec;
                p.Rotation += p.RotationSpeed * dtSec;
            }
        }

        public void Render(Graphics g)
        {
            if (_particles.Count == 0) return;

            for (int i = 0; i < _particles.Count; i++)
            {
                Particle p = _particles[i];
                float ratio = Math.Max(0.05f, p.LifeMs / p.MaxLifeMs);
                float size = p.ShrinkOverTime ? Math.Max(1.5f, p.Size * ratio) : p.Size;
                Color drawColor = EnsureVisibleColor(p.Color);

                switch (p.Shape)
                {
                    case ParticleShape.Square:
                        using (SolidBrush b = new SolidBrush(drawColor))
                        {
                            g.FillRectangle(b, p.X - size * 0.5f, p.Y - size * 0.5f, size, size);
                        }
                        break;

                    case ParticleShape.Circle:
                        using (SolidBrush b = new SolidBrush(drawColor))
                        {
                            g.FillEllipse(b, p.X - size * 0.5f, p.Y - size * 0.5f, size, size);
                        }
                        break;

                    case ParticleShape.Ring:
                        using (Pen pen = new Pen(drawColor, Math.Max(1.5f, size * 0.22f)))
                        {
                            g.DrawEllipse(pen, p.X - size * 0.5f, p.Y - size * 0.5f, size, size);
                        }
                        break;

                    case ParticleShape.SparkLine:
                        {
                            float len = size * 1.4f;
                            float speed = (float)Math.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy);
                            float dx = speed > 1f ? (p.Vx / speed) * len : 0f;
                            float dy = speed > 1f ? (p.Vy / speed) * len : -len;
                            using (Pen pen = new Pen(drawColor, Math.Max(1.5f, size * 0.25f)))
                            {
                                g.DrawLine(pen, p.X, p.Y, p.X - dx, p.Y - dy);
                            }
                        }
                        break;

                    case ParticleShape.Star:
                        using (SolidBrush b = new SolidBrush(drawColor))
                        {
                            PointF[] pts = CreateStarPoints(p.X, p.Y, size * 0.7f, size * 0.32f, 5, p.Rotation);
                            g.FillPolygon(b, pts);
                        }
                        break;

                    case ParticleShape.TextSymbol:
                        using (Font f = new Font("Segoe UI Symbol", Math.Max(7f, size), FontStyle.Bold, GraphicsUnit.Pixel))
                        using (SolidBrush b = new SolidBrush(drawColor))
                        {
                            g.DrawString(p.Symbol ?? "★", f, b, p.X - size * 0.5f, p.Y - size * 0.5f);
                        }
                        break;
                }
            }
        }

        private static Color EnsureVisibleColor(Color c)
        {
            // Avoid matching TransparencyKey RGB(1, 1, 1)
            if (c.R <= 2 && c.G <= 2 && c.B <= 2)
            {
                return Color.FromArgb(255, 24, 24, 24);
            }
            return Color.FromArgb(255, c.R, c.G, c.B);
        }

        private static PointF[] CreateStarPoints(float cx, float cy, float outerR, float innerR, int points, float rotationDeg)
        {
            PointF[] result = new PointF[points * 2];
            double angleStep = Math.PI / points;
            double angle = rotationDeg * Math.PI / 180.0 - Math.PI / 2.0;

            for (int i = 0; i < result.Length; i++)
            {
                float r = (i % 2 == 0) ? outerR : innerR;
                result[i] = new PointF(
                    cx + (float)(Math.Cos(angle) * r),
                    cy + (float)(Math.Sin(angle) * r));
                angle += angleStep;
            }
            return result;
        }
    }

    public class ComboTracker
    {
        public int Count { get; private set; }
        public int BestCombo { get; private set; }
        public float LastLocalX { get; private set; }
        public float LastLocalY { get; private set; }
        private DateTime _lastHitUtc = DateTime.MinValue;
        private float _popScale = 1.0f;

        public bool IsActive
        {
            get { return Count > 0; }
        }

        public void RegisterHit(float localX, float localY)
        {
            Count++;
            if (Count > BestCombo)
            {
                BestCombo = Count;
            }
            LastLocalX = localX;
            LastLocalY = localY;
            _lastHitUtc = DateTime.UtcNow;
            _popScale = 1.32f;
        }

        public void Reset()
        {
            Count = 0;
            _popScale = 1.0f;
        }

        public void Update(float dtMs, float timeoutSeconds)
        {
            if (Count <= 0) return;

            double elapsed = (DateTime.UtcNow - _lastHitUtc).TotalSeconds;
            if (elapsed >= timeoutSeconds)
            {
                Count = 0;
                _popScale = 1.0f;
                return;
            }

            if (_popScale > 1.0f)
            {
                _popScale = Math.Max(1.0f, _popScale - (dtMs / 1000.0f) * 2.4f);
            }
        }

        public void Render(Graphics g, Rectangle clientBounds, ComboPosition position, float timeoutSeconds)
        {
            if (Count < 2) return;

            double elapsed = (DateTime.UtcNow - _lastHitUtc).TotalSeconds;
            float remaining = (float)Math.Max(0.0, Math.Min(1.0, 1.0 - elapsed / Math.Max(0.2, timeoutSeconds)));
            if (remaining <= 0.01f) return;

            Color accent = GetComboColor(Count);
            float fontSize = 22f * _popScale;

            string numberText = string.Format("{0}x", Count);
            string labelText = Count >= 50 ? "UNSTOPPABLE!" : (Count >= 25 ? "ON FIRE!" : "COMBO");

            using (Font numFont = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font lblFont = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                SizeF numSize = g.MeasureString(numberText, numFont);
                SizeF lblSize = g.MeasureString(labelText, lblFont);
                float boxW = Math.Max(numSize.Width, lblSize.Width) + 22f;
                float boxH = numSize.Height + lblSize.Height + 16f;

                float x;
                float y;
                const float margin = 28f;

                switch (position)
                {
                    case ComboPosition.TopRight:
                        x = clientBounds.Width - boxW - margin;
                        y = margin;
                        break;
                    case ComboPosition.BottomRight:
                        x = clientBounds.Width - boxW - margin;
                        y = clientBounds.Height - boxH - margin - 40f;
                        break;
                    case ComboPosition.TopLeft:
                        x = margin;
                        y = margin;
                        break;
                    case ComboPosition.BottomLeft:
                        x = margin;
                        y = clientBounds.Height - boxH - margin - 40f;
                        break;
                    default: // NearCursor
                        x = LastLocalX + 18f;
                        y = LastLocalY - boxH - 12f;
                        if (x + boxW > clientBounds.Width - 10f) x = LastLocalX - boxW - 18f;
                        if (y < 10f) y = LastLocalY + 22f;
                        break;
                }

                // Clamp inside client bounds
                x = Math.Max(8f, Math.Min(clientBounds.Width - boxW - 8f, x));
                y = Math.Max(8f, Math.Min(clientBounds.Height - boxH - 8f, y));

                RectangleF bgRect = new RectangleF(x, y, boxW, boxH);

                // Solid dark badge (not 1,1,1 so TransparencyKey won't punch through)
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(255, 20, 23, 34)))
                using (Pen borderPen = new Pen(accent, 2f))
                {
                    g.FillRectangle(bgBrush, bgRect);
                    g.DrawRectangle(borderPen, x, y, boxW, boxH);
                }

                TextRenderingHint prevHint = g.TextRenderingHint;
                g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

                using (SolidBrush numBrush = new SolidBrush(accent))
                using (SolidBrush lblBrush = new SolidBrush(Color.FromArgb(255, 225, 232, 245)))
                {
                    g.DrawString(numberText, numFont, numBrush, x + 10f, y + 4f);
                    g.DrawString(labelText, lblFont, lblBrush, x + 11f, y + numSize.Height + 1f);
                }

                g.TextRenderingHint = prevHint;

                // Progress bar at bottom
                float barX = x + 6f;
                float barY = y + boxH - 7f;
                float barMaxW = boxW - 12f;
                using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(255, 45, 50, 68)))
                using (SolidBrush fillBrush = new SolidBrush(accent))
                {
                    g.FillRectangle(trackBrush, barX, barY, barMaxW, 4f);
                    g.FillRectangle(fillBrush, barX, barY, barMaxW * remaining, 4f);
                }
            }
        }

        private static Color GetComboColor(int count)
        {
            if (count >= 100) return Color.FromArgb(255, 255, 64, 255);
            if (count >= 50) return Color.FromArgb(255, 255, 61, 87);
            if (count >= 25) return Color.FromArgb(255, 255, 171, 0);
            if (count >= 10) return Color.FromArgb(255, 0, 230, 118);
            return Color.FromArgb(255, 0, 229, 255);
        }
    }
}
