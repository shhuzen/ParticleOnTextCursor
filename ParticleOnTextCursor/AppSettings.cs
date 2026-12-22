using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace ParticleOnTextCursor
{
    public enum ParticleShape
    {
        Square = 0,
        Circle = 1,
        Star = 2,
        SparkLine = 3,
        Ring = 4,
        TextSymbol = 5,
        CustomImage = 6
    }

    public enum ComboPosition
    {
        NearCursor = 0,
        TopRight = 1,
        BottomRight = 2,
        TopLeft = 3,
        BottomLeft = 4
    }

    public class EffectPreset
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool IsBuiltIn { get; set; }
        public ParticleShape Shape { get; set; }
        public List<string> ColorsHex { get; set; }
        public string Symbols { get; set; }
        public string ImagePath { get; set; }
        public int ImageSize { get; set; }
        public int MinSize { get; set; }
        public int MaxSize { get; set; }
        public float Gravity { get; set; }
        public int SpreadAngle { get; set; }
        public int MinLifeMs { get; set; }
        public int MaxLifeMs { get; set; }
        public float BaseVelocity { get; set; }
        public bool ShrinkOverTime { get; set; }

        public EffectPreset()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "Мой эффект";
            IsBuiltIn = false;
            Shape = ParticleShape.Circle;
            ColorsHex = new List<string> { "#00E5FF", "#FF2E93", "#FFE600" };
            Symbols = "★ ✦ ⚡";
            ImagePath = "";
            ImageSize = 48;
            MinSize = 4;
            MaxSize = 8;
            Gravity = 12f;
            SpreadAngle = 120;
            MinLifeMs = 220;
            MaxLifeMs = 480;
            BaseVelocity = 420f;
            ShrinkOverTime = true;
        }

        public EffectPreset Clone(bool asCustom)
        {
            return new EffectPreset
            {
                Id = asCustom ? Guid.NewGuid().ToString("N") : Id,
                Name = asCustom ? (Name + " (копия)") : Name,
                IsBuiltIn = asCustom ? false : IsBuiltIn,
                Shape = Shape,
                ColorsHex = ColorsHex != null ? new List<string>(ColorsHex) : new List<string>(),
                Symbols = Symbols ?? "",
                ImagePath = ImagePath ?? "",
                ImageSize = ImageSize > 0 ? ImageSize : 48,
                MinSize = MinSize,
                MaxSize = MaxSize,
                Gravity = Gravity,
                SpreadAngle = SpreadAngle,
                MinLifeMs = MinLifeMs,
                MaxLifeMs = MaxLifeMs,
                BaseVelocity = BaseVelocity,
                ShrinkOverTime = ShrinkOverTime
            };
        }

        public List<Color> GetColors()
        {
            var result = new List<Color>();
            if (ColorsHex != null)
            {
                foreach (string hex in ColorsHex)
                {
                    try
                    {
                        Color c = ColorTranslator.FromHtml(hex);
                        result.Add(c);
                    }
                    catch
                    {
                    }
                }
            }
            if (result.Count == 0)
            {
                result.Add(Color.DeepSkyBlue);
            }
            return result;
        }

        public string[] GetSymbolList()
        {
            if (string.IsNullOrWhiteSpace(Symbols))
            {
                return new[] { "★" };
            }
            string[] parts = Symbols.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 0)
            {
                return parts;
            }
            return new[] { Symbols.Trim() };
        }

        public override string ToString()
        {
            return IsBuiltIn ? Name : (Name + " [свой]");
        }
    }

    public class AppSettings
    {
        public bool Enabled { get; set; }
        public int Density { get; set; }
        public float SpeedMultiplier { get; set; }
        public int OffsetX { get; set; }
        public int OffsetY { get; set; }
        public int EmitDirectionDeg { get; set; }
        public bool FallbackToMouseCursor { get; set; }

        public bool ComboEnabled { get; set; }
        public float ComboTimeoutSeconds { get; set; }
        public bool ComboBoostParticles { get; set; }
        public ComboPosition ComboPosition { get; set; }
        public int ComboThreshold { get; set; }

        public bool XpEnabled { get; set; }
        public bool FireworkOnLevelUp { get; set; }
        public bool GlobalHotkeyEnabled { get; set; }
        public bool CheckUpdatesOnStart { get; set; }

        public int Level { get; set; }
        public int CurrentXp { get; set; }
        public long TotalKeystrokes { get; set; }
        public int BestCombo { get; set; }

        public string ActiveEffectId { get; set; }
        public List<EffectPreset> CustomEffects { get; set; }

        public AppSettings()
        {
            Enabled = true;
            Density = 8;
            SpeedMultiplier = 1.2f;
            OffsetX = 0;
            OffsetY = 0;
            EmitDirectionDeg = -90;
            FallbackToMouseCursor = true;
            ComboEnabled = true;
            ComboTimeoutSeconds = 2.0f;
            ComboBoostParticles = true;
            ComboPosition = ComboPosition.NearCursor;
            ComboThreshold = 0;

            XpEnabled = true;
            FireworkOnLevelUp = true;
            GlobalHotkeyEnabled = true;
            CheckUpdatesOnStart = true;

            Level = 1;
            CurrentXp = 0;
            TotalKeystrokes = 0;
            BestCombo = 0;

            ActiveEffectId = "neon-sparks";
            CustomEffects = new List<EffectPreset>();
        }

        public static int GetXpRequiredForLevel(int level)
        {
            int safeLevel = Math.Max(1, level);
            return 40 + (safeLevel - 1) * 25;
        }
    }

    public static class SettingsManager
    {
        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ParticleOnTextCursor");

        public static string ConfigPath
        {
            get { return Path.Combine(ConfigDir, "settings.json"); }
        }

        public static List<EffectPreset> GetBuiltInEffects()
        {
            return new List<EffectPreset>
            {
                new EffectPreset
                {
                    Id = "neon-sparks",
                    Name = "Неоновые искры",
                    IsBuiltIn = true,
                    Shape = ParticleShape.Square,
                    ColorsHex = new List<string> { "#00E5FF", "#3D5AFE", "#FF2E93", "#00FA9A", "#FFD600" },
                    MinSize = 4,
                    MaxSize = 7,
                    Gravity = 14f,
                    SpreadAngle = 110,
                    MinLifeMs = 200,
                    MaxLifeMs = 420,
                    BaseVelocity = 480f,
                    ShrinkOverTime = true
                },
                new EffectPreset
                {
                    Id = "fire-embers",
                    Name = "Огонь",
                    IsBuiltIn = true,
                    Shape = ParticleShape.Circle,
                    ColorsHex = new List<string> { "#FF3D00", "#FF6D00", "#FFAB00", "#FFD600", "#FFF176" },
                    MinSize = 4,
                    MaxSize = 9,
                    Gravity = -6f,
                    SpreadAngle = 80,
                    MinLifeMs = 260,
                    MaxLifeMs = 560,
                    BaseVelocity = 260f,
                    ShrinkOverTime = true
                },
                new EffectPreset
                {
                    Id = "confetti-burst",
                    Name = "Конфетти",
                    IsBuiltIn = true,
                    Shape = ParticleShape.Square,
                    ColorsHex = new List<string> { "#FF1744", "#00E676", "#2979FF", "#FFC400", "#D500F9", "#00E5FF" },
                    MinSize = 5,
                    MaxSize = 9,
                    Gravity = 8f,
                    SpreadAngle = 360,
                    MinLifeMs = 350,
                    MaxLifeMs = 700,
                    BaseVelocity = 340f,
                    ShrinkOverTime = false
                },
                new EffectPreset
                {
                    Id = "star-dust",
                    Name = "Звёздная пыль",
                    IsBuiltIn = true,
                    Shape = ParticleShape.Star,
                    ColorsHex = new List<string> { "#FFE57F", "#FFD740", "#FFFFFF", "#80D8FF", "#EA80FC" },
                    MinSize = 7,
                    MaxSize = 13,
                    Gravity = 4f,
                    SpreadAngle = 360,
                    MinLifeMs = 300,
                    MaxLifeMs = 620,
                    BaseVelocity = 280f,
                    ShrinkOverTime = true
                },
                new EffectPreset
                {
                    Id = "laser-sparks",
                    Name = "Искры-лучи",
                    IsBuiltIn = true,
                    Shape = ParticleShape.SparkLine,
                    ColorsHex = new List<string> { "#00FFCC", "#00B0FF", "#FFFFFF", "#FFEA00" },
                    MinSize = 8,
                    MaxSize = 16,
                    Gravity = 16f,
                    SpreadAngle = 160,
                    MinLifeMs = 160,
                    MaxLifeMs = 340,
                    BaseVelocity = 620f,
                    ShrinkOverTime = true
                },
                new EffectPreset
                {
                    Id = "matrix-code",
                    Name = "Матрица",
                    IsBuiltIn = true,
                    Shape = ParticleShape.TextSymbol,
                    Symbols = "0 1 ｱ ｶ ｻ ﾀ ﾅ ﾊ",
                    ColorsHex = new List<string> { "#00FF41", "#00C853", "#69F0AE", "#B9F6CA" },
                    MinSize = 10,
                    MaxSize = 15,
                    Gravity = 9f,
                    SpreadAngle = 90,
                    MinLifeMs = 320,
                    MaxLifeMs = 680,
                    BaseVelocity = 220f,
                    ShrinkOverTime = false
                }
            };
        }

        public static List<EffectPreset> GetAllEffects(AppSettings settings)
        {
            var list = GetBuiltInEffects();
            if (settings != null && settings.CustomEffects != null)
            {
                foreach (var custom in settings.CustomEffects)
                {
                    custom.IsBuiltIn = false;
                    if (custom.ImageSize <= 0) custom.ImageSize = 48;
                    list.Add(custom);
                }
            }
            return list;
        }

        public static EffectPreset GetActiveEffect(AppSettings settings)
        {
            var all = GetAllEffects(settings);
            if (settings != null && !string.IsNullOrEmpty(settings.ActiveEffectId))
            {
                var found = all.FirstOrDefault(e => e.Id == settings.ActiveEffectId);
                if (found != null)
                {
                    return found;
                }
            }
            return all[0];
        }

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var serializer = new JavaScriptSerializer();
                    var settings = serializer.Deserialize<AppSettings>(json);
                    if (settings != null)
                    {
                        if (settings.CustomEffects == null) settings.CustomEffects = new List<EffectPreset>();
                        if (settings.Density < 1) settings.Density = 1;
                        if (settings.Density > 40) settings.Density = 40;
                        if (settings.SpeedMultiplier < 0.2f) settings.SpeedMultiplier = 0.2f;
                        if (settings.SpeedMultiplier > 3.0f) settings.SpeedMultiplier = 3.0f;
                        if (settings.OffsetX < -150) settings.OffsetX = -150;
                        if (settings.OffsetX > 150) settings.OffsetX = 150;
                        if (settings.OffsetY < -150) settings.OffsetY = -150;
                        if (settings.OffsetY > 150) settings.OffsetY = 150;
                        if (settings.EmitDirectionDeg < -180) settings.EmitDirectionDeg = -180;
                        if (settings.EmitDirectionDeg > 180) settings.EmitDirectionDeg = 180;
                        if (settings.EmitDirectionDeg == 0 && json.IndexOf("EmitDirectionDeg", StringComparison.Ordinal) < 0)
                        {
                            settings.EmitDirectionDeg = -90;
                        }
                        if (settings.ComboTimeoutSeconds < 0.5f) settings.ComboTimeoutSeconds = 0.5f;
                        if (settings.ComboTimeoutSeconds > 10.0f) settings.ComboTimeoutSeconds = 10.0f;
                        if (settings.ComboThreshold < 0) settings.ComboThreshold = 0;
                        if (settings.ComboThreshold > 30) settings.ComboThreshold = 30;
                        if (settings.Level < 1) settings.Level = 1;
                        if (settings.CurrentXp < 0) settings.CurrentXp = 0;
                        if (settings.TotalKeystrokes < 0) settings.TotalKeystrokes = 0;
                        if (settings.BestCombo < 0) settings.BestCombo = 0;
                        return settings;
                    }
                }
            }
            catch
            {
            }
            return new AppSettings();
        }

        public static void Save(AppSettings settings)
        {
            try
            {
                if (!Directory.Exists(ConfigDir))
                {
                    Directory.CreateDirectory(ConfigDir);
                }
                var serializer = new JavaScriptSerializer();
                string json = serializer.Serialize(settings);
                File.WriteAllText(ConfigPath, json);
            }
            catch
            {
            }
        }
    }

    public static class AutoStartManager
    {
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "ParticleOnTextCursor";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        string exePath = System.Windows.Forms.Application.ExecutablePath;
                        key.SetValue(AppName, "\"" + exePath + "\"");
                    }
                    else
                    {
                        if (key.GetValue(AppName) != null)
                        {
                            key.DeleteValue(AppName, false);
                        }
                    }
                }
            }
            catch
            {
            }
        }
    }
}
