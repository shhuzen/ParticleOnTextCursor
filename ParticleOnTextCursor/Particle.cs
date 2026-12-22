using System;
using System.Collections.Generic;
using System.Drawing;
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

    public class ActiveImageSprite
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public CachedSpriteFrames Sprite;
        public float ElapsedMs;
        public float MaxLifeMs;
    }

    public class LevelUpBanner : IDisposable
    {
        public int NewLevel { get; private set; }
        private float _remainingMs;
        private const float DurationMs = 2400f;

        private readonly Font _fTitle = new Font("Segoe UI", 28f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _fSub = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly SolidBrush _bg = new SolidBrush(Color.FromArgb(255, 22, 26, 40));
        private readonly Pen _border = new Pen(Color.FromArgb(255, 255, 215, 64), 3f);
        private readonly SolidBrush _titleBrush = new SolidBrush(Color.FromArgb(255, 255, 215, 64));
        private readonly SolidBrush _subBrush = new SolidBrush(Color.FromArgb(255, 0, 229, 255));

        public Rectangle LastBounds { get; private set; }

        public bool IsActive
        {
            get { return _remainingMs > 0f; }
        }

        public void Trigger(int newLevel)
        {
            NewLevel = newLevel;
            _remainingMs = DurationMs;
        }

        public void Update(float dtMs)
        {
            if (_remainingMs > 0f)
            {
                _remainingMs = Math.Max(0f, _remainingMs - dtMs);
            }
        }

        public Rectangle GetEstimatedBounds(Rectangle monitorBounds)
        {
            if (_remainingMs <= 0f) return Rectangle.Empty;
            int w = 260;
            int h = 96;
            int x = monitorBounds.Left + (monitorBounds.Width - w) / 2;
            int y = monitorBounds.Top + 12;
            return new Rectangle(x - 10, y - 10, w + 20, h + 30);
        }

        public void Render(Graphics g, Rectangle monitorBounds)
        {
            if (_remainingMs <= 0f)
            {
                LastBounds = Rectangle.Empty;
                return;
            }

            string title = "LEVEL UP!";
            string sub = string.Format("УРОВЕНЬ {0}", NewLevel);

            SizeF sTitle = g.MeasureString(title, _fTitle);
            SizeF sSub = g.MeasureString(sub, _fSub);
            float boxW = Math.Max(sTitle.Width, sSub.Width) + 44f;
            float boxH = sTitle.Height + sSub.Height + 22f;

            float x = monitorBounds.Left + (monitorBounds.Width - boxW) * 0.5f;
            float progress = 1.0f - (_remainingMs / DurationMs);
            float yOffset = progress < 0.12f ? (1.0f - progress / 0.12f) * -20f : 0f;
            float y = monitorBounds.Top + 36f + yOffset;

            g.FillRectangle(_bg, x, y, boxW, boxH);
            g.DrawRectangle(_border, x, y, boxW, boxH);

            TextRenderingHint prev = g.TextRenderingHint;
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            g.DrawString(title, _fTitle, _titleBrush, x + (boxW - sTitle.Width) * 0.5f, y + 8f);
            g.DrawString(sub, _fSub, _subBrush, x + (boxW - sSub.Width) * 0.5f, y + sTitle.Height + 8f);
            g.TextRenderingHint = prev;

            LastBounds = new Rectangle((int)x - 6, (int)y - 6, (int)boxW + 12, (int)boxH + 12);
        }

        public void Dispose()
        {
            _fTitle.Dispose();
            _fSub.Dispose();
            _bg.Dispose();
            _border.Dispose();
            _titleBrush.Dispose();
            _subBrush.Dispose();
        }
    }

    public class ParticleEmitter : IDisposable
    {
        private const int MaxParticles = 320;
        private const int MaxSprites = 10;

        private readonly Random _random = new Random();
        private readonly List<Particle> _particles = new List<Particle>(128);
        private readonly List<ActiveImageSprite> _sprites = new List<ActiveImageSprite>(12);

        // Cached GDI resources: 0 per-frame allocations
        private readonly Dictionary<int, SolidBrush> _brushCache = new Dictionary<int, SolidBrush>();
        private readonly Dictionary<long, Pen> _penCache = new Dictionary<long, Pen>();
        private readonly Dictionary<int, Font> _symbolFontCache = new Dictionary<int, Font>();
        private readonly PointF[] _starBuffer = new PointF[10];

        public int ActiveCount
        {
            get { return _particles.Count + _sprites.Count; }
        }

        public void Clear()
        {
            _particles.Clear();
            _sprites.Clear();
        }

        public Rectangle GetBounds()
        {
            if (_particles.Count == 0 && _sprites.Count == 0)
            {
                return Rectangle.Empty;
            }

            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;

            for (int i = 0; i < _particles.Count; i++)
            {
                Particle p = _particles[i];
                float pad = p.Size * 1.8f + 6f;
                if (p.X - pad < minX) minX = p.X - pad;
                if (p.Y - pad < minY) minY = p.Y - pad;
                if (p.X + pad > maxX) maxX = p.X + pad;
                if (p.Y + pad > maxY) maxY = p.Y + pad;
            }

            for (int i = 0; i < _sprites.Count; i++)
            {
                ActiveImageSprite s = _sprites[i];
                float halfW = 48f;
                float halfH = 48f;
                if (s.Sprite != null && s.Sprite.Frames != null && s.Sprite.Frames.Length > 0 && s.Sprite.Frames[0] != null)
                {
                    halfW = s.Sprite.Frames[0].Width * 0.5f + 4f;
                    halfH = s.Sprite.Frames[0].Height * 0.5f + 4f;
                }
                if (s.X - halfW < minX) minX = s.X - halfW;
                if (s.Y - halfH < minY) minY = s.Y - halfH;
                if (s.X + halfW > maxX) maxX = s.X + halfW;
                if (s.Y + halfH > maxY) maxY = s.Y + halfH;
            }

            int x = (int)Math.Floor(minX);
            int y = (int)Math.Floor(minY);
            int w = (int)Math.Ceiling(maxX - minX);
            int h = (int)Math.Ceiling(maxY - minY);
            if (w <= 0 || h <= 0) return Rectangle.Empty;
            return new Rectangle(x, y, w, h);
        }

        public void Emit(float x, float y, EffectPreset preset, int density, float speedMultiplier, int comboCount, bool comboBoost, int directionDeg)
        {
            if (preset == null) return;

            if (preset.Shape == ParticleShape.CustomImage)
            {
                CachedSpriteFrames frames = ImageEffectCache.GetFrames(preset.ImagePath, preset.ImageSize);
                if (frames != null)
                {
                    if (_sprites.Count >= MaxSprites)
                    {
                        _sprites.RemoveAt(0);
                    }
                    int duration = frames.Frames.Length > 1
                        ? frames.TotalDurationMs
                        : Math.Max(200, preset.MaxLifeMs);

                    double dirRad = directionDeg * Math.PI / 180.0;
                    float moveSpeed = (frames.Frames.Length > 1 ? 26f : 90f) * speedMultiplier;

                    _sprites.Add(new ActiveImageSprite
                    {
                        X = x,
                        Y = y,
                        Vx = (float)(Math.Cos(dirRad) * moveSpeed),
                        Vy = (float)(Math.Sin(dirRad) * moveSpeed),
                        Sprite = frames,
                        ElapsedMs = 0f,
                        MaxLifeMs = duration / Math.Max(0.4f, speedMultiplier)
                    });
                    return;
                }
            }

            List<Color> colors = preset.GetColors();
            string[] symbols = preset.GetSymbolList();

            int count = Math.Max(1, density);
            float comboSpeedFactor = 1.0f;
            if (comboBoost && comboCount > 1)
            {
                int bonus = Math.Min(12, comboCount / 6);
                count += bonus;
                comboSpeedFactor = 1.0f + Math.Min(0.55f, comboCount * 0.007f);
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

                double angleDeg = spread >= 360
                    ? _random.NextDouble() * 360.0
                    : directionDeg + (_random.NextDouble() - 0.5) * spread;

                double rad = angleDeg * Math.PI / 180.0;
                float speed = baseVel * (float)(0.6 + _random.NextDouble() * 0.85) * finalSpeedMul;
                float vx = (float)(Math.Cos(rad) * speed);
                float vy = (float)(Math.Sin(rad) * speed);

                float life = _random.Next(minLife, maxLife + 1);
                float size = minSize + (float)_random.NextDouble() * (maxSize - minSize);
                Color color = colors[_random.Next(colors.Count)];
                string sym = symbols[_random.Next(symbols.Length)];

                ParticleShape shape = preset.Shape == ParticleShape.CustomImage ? ParticleShape.Star : preset.Shape;

                _particles.Add(new Particle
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
                    RotationSpeed = (float)((_random.NextDouble() - 0.5) * 320.0),
                    Shape = shape,
                    Symbol = sym,
                    ShrinkOverTime = preset.ShrinkOverTime
                });
            }
        }

        public void EmitFireworkShow(Rectangle monitorBounds)
        {
            Color[] palette = new[]
            {
                Color.FromArgb(255, 255, 215, 64),
                Color.FromArgb(255, 0, 229, 255),
                Color.FromArgb(255, 255, 46, 147),
                Color.FromArgb(255, 0, 230, 118),
                Color.FromArgb(255, 255, 145, 0),
                Color.FromArgb(255, 234, 128, 252)
            };

            int bursts = 4;
            int w = Math.Max(400, monitorBounds.Width);
            int h = Math.Max(300, monitorBounds.Height);

            for (int b = 0; b < bursts; b++)
            {
                float cx = monitorBounds.Left + w * (0.2f + 0.6f * (float)_random.NextDouble());
                float cy = monitorBounds.Top + h * (0.18f + 0.35f * (float)_random.NextDouble());
                Color c1 = palette[_random.Next(palette.Length)];
                Color c2 = palette[_random.Next(palette.Length)];

                int sparks = 30;
                for (int i = 0; i < sparks; i++)
                {
                    if (_particles.Count >= MaxParticles) _particles.RemoveAt(0);

                    double rad = (2.0 * Math.PI * i / sparks) + (_random.NextDouble() - 0.5) * 0.25;
                    float speed = 220f + (float)_random.NextDouble() * 360f;
                    bool isStar = (i % 3 == 0);

                    _particles.Add(new Particle
                    {
                        X = cx,
                        Y = cy,
                        Vx = (float)(Math.Cos(rad) * speed),
                        Vy = (float)(Math.Sin(rad) * speed),
                        Color = (i % 2 == 0) ? c1 : c2,
                        LifeMs = 680f + _random.Next(420),
                        MaxLifeMs = 1100f,
                        Size = isStar ? 12f : 7f,
                        Gravity = 420f,
                        Rotation = (float)(_random.NextDouble() * 360.0),
                        RotationSpeed = (float)((_random.NextDouble() - 0.5) * 280.0),
                        Shape = isStar ? ParticleShape.Star : ParticleShape.SparkLine,
                        ShrinkOverTime = true
                    });
                }
            }
        }

        public void Update(float dtMs)
        {
            float dtSec = dtMs / 1000.0f;
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                Particle p = _particles[i];
                p.LifeMs -= dtMs;
                if (p.LifeMs <= 0f)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                p.X += p.Vx * dtSec;
                p.Y += p.Vy * dtSec;
                p.Vy += p.Gravity * dtSec;
                p.Rotation += p.RotationSpeed * dtSec;
            }

            for (int i = _sprites.Count - 1; i >= 0; i--)
            {
                ActiveImageSprite s = _sprites[i];
                s.ElapsedMs += dtMs;
                if (s.ElapsedMs >= s.MaxLifeMs)
                {
                    _sprites.RemoveAt(i);
                    continue;
                }
                s.X += s.Vx * dtSec;
                s.Y += s.Vy * dtSec;
            }
        }

        public void Render(Graphics g)
        {
            for (int i = 0; i < _sprites.Count; i++)
            {
                ActiveImageSprite s = _sprites[i];
                if (s.Sprite == null || s.Sprite.Frames == null || s.Sprite.Frames.Length == 0) continue;

                int frameIdx = 0;
                if (s.Sprite.Frames.Length > 1)
                {
                    float t = s.ElapsedMs % s.Sprite.TotalDurationMs;
                    float acc = 0f;
                    for (int f = 0; f < s.Sprite.DelaysMs.Length; f++)
                    {
                        acc += s.Sprite.DelaysMs[f];
                        if (t <= acc)
                        {
                            frameIdx = f;
                            break;
                        }
                    }
                }

                Bitmap bmp = s.Sprite.Frames[frameIdx];
                if (bmp != null)
                {
                    g.DrawImageUnscaled(bmp, (int)(s.X - bmp.Width * 0.5f), (int)(s.Y - bmp.Height * 0.5f));
                }
            }

            if (_particles.Count == 0) return;

            for (int i = 0; i < _particles.Count; i++)
            {
                Particle p = _particles[i];
                float ratio = Math.Max(0.08f, p.LifeMs / p.MaxLifeMs);
                float size = p.ShrinkOverTime ? Math.Max(1.5f, p.Size * ratio) : p.Size;
                Color drawColor = EnsureVisibleColor(p.Color);

                switch (p.Shape)
                {
                    case ParticleShape.Square:
                        g.FillRectangle(GetCachedBrush(drawColor), p.X - size * 0.5f, p.Y - size * 0.5f, size, size);
                        break;

                    case ParticleShape.Circle:
                        g.FillEllipse(GetCachedBrush(drawColor), p.X - size * 0.5f, p.Y - size * 0.5f, size, size);
                        break;

                    case ParticleShape.Ring:
                        {
                            int pw = Math.Max(1, Math.Min(6, (int)Math.Round(size * 0.22f)));
                            g.DrawEllipse(GetCachedPen(drawColor, pw), p.X - size * 0.5f, p.Y - size * 0.5f, size, size);
                        }
                        break;

                    case ParticleShape.SparkLine:
                        {
                            float len = size * 1.4f;
                            float speed = (float)Math.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy);
                            float dx = speed > 1f ? (p.Vx / speed) * len : 0f;
                            float dy = speed > 1f ? (p.Vy / speed) * len : -len;
                            int pw = Math.Max(1, Math.Min(6, (int)Math.Round(size * 0.25f)));
                            g.DrawLine(GetCachedPen(drawColor, pw), p.X, p.Y, p.X - dx, p.Y - dy);
                        }
                        break;

                    case ParticleShape.Star:
                        {
                            FillStarPoints(_starBuffer, p.X, p.Y, size * 0.7f, size * 0.32f, p.Rotation);
                            g.FillPolygon(GetCachedBrush(drawColor), _starBuffer);
                        }
                        break;

                    case ParticleShape.TextSymbol:
                        {
                            int px = Math.Max(8, Math.Min(36, (int)Math.Round(size)));
                            g.DrawString(p.Symbol ?? "★", GetCachedSymbolFont(px), GetCachedBrush(drawColor), p.X - size * 0.5f, p.Y - size * 0.5f);
                        }
                        break;
                }
            }
        }

        private SolidBrush GetCachedBrush(Color c)
        {
            int argb = c.ToArgb();
            SolidBrush brush;
            if (!_brushCache.TryGetValue(argb, out brush))
            {
                if (_brushCache.Count > 64)
                {
                    foreach (var kv in _brushCache) kv.Value.Dispose();
                    _brushCache.Clear();
                }
                brush = new SolidBrush(c);
                _brushCache[argb] = brush;
            }
            return brush;
        }

        private Pen GetCachedPen(Color c, int widthPx)
        {
            long key = ((long)c.ToArgb() << 8) | (uint)(widthPx & 0xFF);
            Pen pen;
            if (!_penCache.TryGetValue(key, out pen))
            {
                if (_penCache.Count > 96)
                {
                    foreach (var kv in _penCache) kv.Value.Dispose();
                    _penCache.Clear();
                }
                pen = new Pen(c, widthPx);
                _penCache[key] = pen;
            }
            return pen;
        }

        private Font GetCachedSymbolFont(int pixelSize)
        {
            Font font;
            if (!_symbolFontCache.TryGetValue(pixelSize, out font))
            {
                font = new Font("Segoe UI Symbol", pixelSize, FontStyle.Bold, GraphicsUnit.Pixel);
                _symbolFontCache[pixelSize] = font;
            }
            return font;
        }

        private static Color EnsureVisibleColor(Color c)
        {
            if (c.R <= 2 && c.G <= 2 && c.B <= 2)
            {
                return Color.FromArgb(255, 24, 24, 24);
            }
            return Color.FromArgb(255, c.R, c.G, c.B);
        }

        private static void FillStarPoints(PointF[] buffer, float cx, float cy, float outerR, float innerR, float rotationDeg)
        {
            const double angleStep = Math.PI / 5.0;
            double angle = rotationDeg * Math.PI / 180.0 - Math.PI / 2.0;

            for (int i = 0; i < 10; i++)
            {
                float r = (i % 2 == 0) ? outerR : innerR;
                buffer[i] = new PointF(
                    cx + (float)(Math.Cos(angle) * r),
                    cy + (float)(Math.Sin(angle) * r));
                angle += angleStep;
            }
        }

        public void Dispose()
        {
            foreach (var kv in _brushCache) kv.Value.Dispose();
            _brushCache.Clear();
            foreach (var kv in _penCache) kv.Value.Dispose();
            _penCache.Clear();
            foreach (var kv in _symbolFontCache) kv.Value.Dispose();
            _symbolFontCache.Clear();
        }
    }

    public class ComboTracker : IDisposable
    {
        public int Count { get; private set; }
        public float LastLocalX { get; private set; }
        public float LastLocalY { get; private set; }
        public Rectangle LastBounds { get; private set; }
        private DateTime _lastHitUtc = DateTime.MinValue;
        private float _popScale = 1.0f;

        private readonly Font _lblFont = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _xpFont = new Font("Segoe UI", 10f, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly SolidBrush _bgBrush = new SolidBrush(Color.FromArgb(255, 20, 23, 34));
        private readonly SolidBrush _lblBrush = new SolidBrush(Color.FromArgb(255, 225, 232, 245));
        private readonly SolidBrush _xpTextBrush = new SolidBrush(Color.FromArgb(255, 170, 195, 235));
        private readonly SolidBrush _trackBrush = new SolidBrush(Color.FromArgb(255, 45, 50, 68));
        private readonly SolidBrush _xpFillBrush = new SolidBrush(Color.FromArgb(255, 130, 177, 255));
        private readonly Dictionary<int, Font> _numFontCache = new Dictionary<int, Font>();
        private readonly Dictionary<int, SolidBrush> _accentBrushCache = new Dictionary<int, SolidBrush>();
        private readonly Dictionary<int, Pen> _accentPenCache = new Dictionary<int, Pen>();

        public bool IsActive
        {
            get { return Count > 0; }
        }

        public void RegisterHit(float localX, float localY)
        {
            Count++;
            LastLocalX = localX;
            LastLocalY = localY;
            _lastHitUtc = DateTime.UtcNow;
            _popScale = 1.28f;
        }

        public void Reset()
        {
            Count = 0;
            _popScale = 1.0f;
            LastBounds = Rectangle.Empty;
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

        public Rectangle GetEstimatedBounds(Rectangle monitorBounds, ComboPosition position, bool showXp)
        {
            if (Count < 2) return Rectangle.Empty;
            int boxW = 165;
            int boxH = showXp ? 96 : 70;
            const int margin = 24;
            int x;
            int y;

            switch (position)
            {
                case ComboPosition.TopRight:
                    x = monitorBounds.Right - boxW - margin;
                    y = monitorBounds.Top + margin;
                    break;
                case ComboPosition.BottomRight:
                    x = monitorBounds.Right - boxW - margin;
                    y = monitorBounds.Bottom - boxH - margin;
                    break;
                case ComboPosition.TopLeft:
                    x = monitorBounds.Left + margin;
                    y = monitorBounds.Top + margin;
                    break;
                case ComboPosition.BottomLeft:
                    x = monitorBounds.Left + margin;
                    y = monitorBounds.Bottom - boxH - margin;
                    break;
                default:
                    x = (int)LastLocalX + 18;
                    y = (int)LastLocalY - boxH - 12;
                    if (x + boxW > monitorBounds.Right - 10) x = (int)LastLocalX - boxW - 18;
                    if (y < monitorBounds.Top + 10) y = (int)LastLocalY + 22;
                    break;
            }

            x = Math.Max(monitorBounds.Left + 4, Math.Min(monitorBounds.Right - boxW - 4, x));
            y = Math.Max(monitorBounds.Top + 4, Math.Min(monitorBounds.Bottom - boxH - 4, y));
            return new Rectangle(x - 8, y - 8, boxW + 16, boxH + 16);
        }

        public void Render(Graphics g, Rectangle monitorBounds, ComboPosition position, float timeoutSeconds, bool showXp, int level, int currentXp, int xpRequired)
        {
            if (Count < 2)
            {
                LastBounds = Rectangle.Empty;
                return;
            }

            double elapsed = (DateTime.UtcNow - _lastHitUtc).TotalSeconds;
            float remaining = (float)Math.Max(0.0, Math.Min(1.0, 1.0 - elapsed / Math.Max(0.2, timeoutSeconds)));
            if (remaining <= 0.01f)
            {
                LastBounds = Rectangle.Empty;
                return;
            }

            Color accent = GetComboColor(Count);
            int numPx = Math.Max(20, Math.Min(32, (int)Math.Round(22f * _popScale)));
            Font numFont = GetNumFont(numPx);

            string numberText = string.Format("{0}x", Count);
            string labelText = GetComboLabel(Count);
            string xpText = showXp ? string.Format("LVL {0}  {1}/{2} XP", level, currentXp, xpRequired) : "";

            SizeF numSize = g.MeasureString(numberText, numFont);
            SizeF lblSize = g.MeasureString(labelText, _lblFont);
            SizeF xpSize = showXp ? g.MeasureString(xpText, _xpFont) : SizeF.Empty;

            float boxW = Math.Max(Math.Max(numSize.Width, lblSize.Width), xpSize.Width) + 22f;
            float boxH = numSize.Height + lblSize.Height + (showXp ? (xpSize.Height + 10f) : 0f) + 16f;

            float x;
            float y;
            const float margin = 24f;

            switch (position)
            {
                case ComboPosition.TopRight:
                    x = monitorBounds.Right - boxW - margin;
                    y = monitorBounds.Top + margin;
                    break;
                case ComboPosition.BottomRight:
                    x = monitorBounds.Right - boxW - margin;
                    y = monitorBounds.Bottom - boxH - margin;
                    break;
                case ComboPosition.TopLeft:
                    x = monitorBounds.Left + margin;
                    y = monitorBounds.Top + margin;
                    break;
                case ComboPosition.BottomLeft:
                    x = monitorBounds.Left + margin;
                    y = monitorBounds.Bottom - boxH - margin;
                    break;
                default:
                    x = LastLocalX + 18f;
                    y = LastLocalY - boxH - 12f;
                    if (x + boxW > monitorBounds.Right - 10f) x = LastLocalX - boxW - 18f;
                    if (y < monitorBounds.Top + 10f) y = LastLocalY + 22f;
                    break;
            }

            x = Math.Max(monitorBounds.Left + 8f, Math.Min(monitorBounds.Right - boxW - 8f, x));
            y = Math.Max(monitorBounds.Top + 8f, Math.Min(monitorBounds.Bottom - boxH - 8f, y));

            SolidBrush accentBrush = GetAccentBrush(accent);
            Pen borderPen = GetAccentPen(accent);

            g.FillRectangle(_bgBrush, x, y, boxW, boxH);
            g.DrawRectangle(borderPen, x, y, boxW, boxH);

            TextRenderingHint prevHint = g.TextRenderingHint;
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

            g.DrawString(numberText, numFont, accentBrush, x + 10f, y + 4f);
            g.DrawString(labelText, _lblFont, _lblBrush, x + 11f, y + numSize.Height + 1f);

            float barX = x + 6f;
            float barMaxW = boxW - 12f;
            float comboBarY = y + numSize.Height + lblSize.Height + 5f;

            g.FillRectangle(_trackBrush, barX, comboBarY, barMaxW, 4f);
            g.FillRectangle(accentBrush, barX, comboBarY, barMaxW * remaining, 4f);

            if (showXp)
            {
                float xpTextY = comboBarY + 6f;
                g.DrawString(xpText, _xpFont, _xpTextBrush, x + 10f, xpTextY);

                float xpBarY = xpTextY + xpSize.Height + 1f;
                float xpRatio = xpRequired > 0 ? Math.Max(0f, Math.Min(1f, (float)currentXp / xpRequired)) : 0f;
                g.FillRectangle(_trackBrush, barX, xpBarY, barMaxW, 3f);
                g.FillRectangle(_xpFillBrush, barX, xpBarY, barMaxW * xpRatio, 3f);
            }

            g.TextRenderingHint = prevHint;
            LastBounds = new Rectangle((int)x - 6, (int)y - 6, (int)boxW + 12, (int)boxH + 12);
        }

        private Font GetNumFont(int px)
        {
            Font f;
            if (!_numFontCache.TryGetValue(px, out f))
            {
                f = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel);
                _numFontCache[px] = f;
            }
            return f;
        }

        private SolidBrush GetAccentBrush(Color c)
        {
            int argb = c.ToArgb();
            SolidBrush b;
            if (!_accentBrushCache.TryGetValue(argb, out b))
            {
                b = new SolidBrush(c);
                _accentBrushCache[argb] = b;
            }
            return b;
        }

        private Pen GetAccentPen(Color c)
        {
            int argb = c.ToArgb();
            Pen p;
            if (!_accentPenCache.TryGetValue(argb, out p))
            {
                p = new Pen(c, 2f);
                _accentPenCache[argb] = p;
            }
            return p;
        }

        private static string GetComboLabel(int count)
        {
            if (count >= 100) return "TURBO MAX!";
            if (count >= 50) return "UNSTOPPABLE!";
            if (count >= 25) return "ON FIRE!";
            if (count >= 10) return "FAST!";
            return "COMBO";
        }

        private static Color GetComboColor(int count)
        {
            if (count >= 100) return Color.FromArgb(255, 255, 64, 255);
            if (count >= 50) return Color.FromArgb(255, 255, 61, 87);
            if (count >= 25) return Color.FromArgb(255, 255, 171, 0);
            if (count >= 10) return Color.FromArgb(255, 0, 230, 118);
            return Color.FromArgb(255, 0, 229, 255);
        }

        public void Dispose()
        {
            _lblFont.Dispose();
            _xpFont.Dispose();
            _bgBrush.Dispose();
            _lblBrush.Dispose();
            _xpTextBrush.Dispose();
            _trackBrush.Dispose();
            _xpFillBrush.Dispose();
            foreach (var kv in _numFontCache) kv.Value.Dispose();
            _numFontCache.Clear();
            foreach (var kv in _accentBrushCache) kv.Value.Dispose();
            _accentBrushCache.Clear();
            foreach (var kv in _accentPenCache) kv.Value.Dispose();
            _accentPenCache.Clear();
        }
    }
}
