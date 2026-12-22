using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace ParticleOnTextCursor
{
    public class CachedSpriteFrames : IDisposable
    {
        public Bitmap[] Frames { get; private set; }
        public int[] DelaysMs { get; private set; }
        public int TotalDurationMs { get; private set; }

        public CachedSpriteFrames(Bitmap[] frames, int[] delaysMs)
        {
            Frames = frames;
            DelaysMs = delaysMs;
            int total = 0;
            for (int i = 0; i < delaysMs.Length; i++)
            {
                total += delaysMs[i];
            }
            TotalDurationMs = Math.Max(150, total);
        }

        public void Dispose()
        {
            if (Frames != null)
            {
                for (int i = 0; i < Frames.Length; i++)
                {
                    if (Frames[i] != null) Frames[i].Dispose();
                }
                Frames = null;
            }
        }
    }

    public static class ImageEffectCache
    {
        private static readonly Dictionary<string, CachedSpriteFrames> Cache = new Dictionary<string, CachedSpriteFrames>(StringComparer.OrdinalIgnoreCase);

        public static CachedSpriteFrames GetFrames(string path, int targetSize)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return null;
            }

            int clampedSize = Math.Max(16, Math.Min(180, targetSize));
            string key = path + "|" + clampedSize;

            CachedSpriteFrames existing;
            if (Cache.TryGetValue(key, out existing))
            {
                return existing;
            }

            try
            {
                using (Image img = Image.FromFile(path))
                {
                    FrameDimension dim = new FrameDimension(img.FrameDimensionsList[0]);
                    int frameCount = 1;
                    try
                    {
                        frameCount = Math.Max(1, Math.Min(60, img.GetFrameCount(dim)));
                    }
                    catch
                    {
                        frameCount = 1;
                    }

                    int[] delays = ExtractDelays(img, frameCount);
                    Bitmap[] frames = new Bitmap[frameCount];

                    for (int i = 0; i < frameCount; i++)
                    {
                        if (frameCount > 1)
                        {
                            img.SelectActiveFrame(dim, i);
                        }
                        frames[i] = ResizeKeepAspect(img, clampedSize);
                    }

                    CachedSpriteFrames cached = new CachedSpriteFrames(frames, delays);
                    if (Cache.Count > 16)
                    {
                        Clear();
                    }
                    Cache[key] = cached;
                    return cached;
                }
            }
            catch
            {
                return null;
            }
        }

        private static int[] ExtractDelays(Image img, int frameCount)
        {
            int[] delays = new int[frameCount];
            for (int i = 0; i < frameCount; i++) delays[i] = 55;

            if (frameCount <= 1)
            {
                delays[0] = 420;
                return delays;
            }

            try
            {
                // 0x5100 = PropertyTagFrameDelay (1/100 sec per frame)
                PropertyItem prop = img.GetPropertyItem(0x5100);
                if (prop != null && prop.Value != null)
                {
                    for (int i = 0; i < frameCount; i++)
                    {
                        int offset = i * 4;
                        if (offset + 3 < prop.Value.Length)
                        {
                            int cs = BitConverter.ToInt32(prop.Value, offset);
                            delays[i] = Math.Max(25, Math.Min(300, cs * 10));
                        }
                    }
                }
            }
            catch
            {
            }

            return delays;
        }

        private static Bitmap ResizeKeepAspect(Image src, int maxSide)
        {
            float scale = Math.Min((float)maxSide / Math.Max(1, src.Width), (float)maxSide / Math.Max(1, src.Height));
            int w = Math.Max(8, (int)Math.Round(src.Width * scale));
            int h = Math.Max(8, (int)Math.Round(src.Height * scale));

            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.CompositingQuality = CompositingQuality.HighSpeed;
                g.Clear(Color.Transparent);
                g.DrawImage(src, 0, 0, w, h);
            }
            return bmp;
        }

        public static void Clear()
        {
            foreach (var kv in Cache)
            {
                kv.Value.Dispose();
            }
            Cache.Clear();
        }
    }
}
