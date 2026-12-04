using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace XGameToolkitApp
{
    internal static class IconArt
    {
        private static readonly Color Ink = Color.FromArgb(24, 26, 32);

        private static readonly Color Rim = Color.FromArgb(40, 255, 255, 255);

        // 用户红 X 图标（docs/icon.png，256x256）以内嵌资源编进 exe，应用内图标直接用它画，
        // 不再用代码画的闪电矢量；资源缺失时回退到红色 X 矢量。
        private const string BrandResourceName = "XGameToolkit.Brand.XIcon.png";

        private static Bitmap brandImage;

        private static bool brandTried;

        private static readonly object brandLock = new object();

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr h);

        public static Icon MakeIcon(int px)
        {
            return MakeIcon(px, PerformancePreset.Standard, true);
        }

        public static Icon MakeIcon(int px, PerformancePreset mode, bool enabled)
        {
            using (Bitmap bitmap = Render(px, mode, enabled))
            {
                IntPtr hicon = bitmap.GetHicon();
                try
                {
                    using (Icon icon = Icon.FromHandle(hicon))
                    {
                        return (Icon)icon.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hicon);
                }
            }
        }

        public static Icon MakeMultiIcon()
        {
            return MakeMultiIcon(PerformancePreset.Standard, true);
        }

        public static Icon MakeMultiIcon(PerformancePreset mode, bool enabled)
        {
            byte[] buffer = IcoWriter.Build(new int[9] { 16, 20, 24, 32, 40, 48, 64, 128, 256 }, mode, enabled);
            using (MemoryStream stream = new MemoryStream(buffer))
            {
                return new Icon(stream);
            }
        }

        public static Bitmap Render(int px)
        {
            return Render(px, PerformancePreset.Standard, true);
        }

        public static Bitmap Render(int px, PerformancePreset mode, bool enabled)
        {
            Bitmap bitmap = new Bitmap(px, px, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.Clear(Color.Transparent);
                graphics.ScaleTransform((float)px / 100f, (float)px / 100f);
                Color color = Theme.ModeColor(mode);
                Color color2 = (enabled ? color : Col.Lerp(color, Color.FromArgb(105, 110, 121), 0.58f));
                Color color3 = (enabled ? Col.Alpha(color2, 105) : Rim);
                using (GraphicsPath path = Squircle(2.5f, 2.5f, 95f, 95f, 25f))
                {
                    using (SolidBrush brush = new SolidBrush(Ink))
                    {
                        graphics.FillPath(brush, path);
                    }
                    using (Pen pen = new Pen(color3, 1.8f))
                    {
                        graphics.DrawPath(pen, path);
                    }
                }
                Bitmap brand = TryGetBrandImage();
                if (brand != null)
                {
                    graphics.DrawImage(brand, 7f, 7f, 86f, 86f);
                    if (!enabled)
                    {
                        using (SolidBrush veil = new SolidBrush(Color.FromArgb(110, 105, 110, 121)))
                        {
                            graphics.FillRectangle(veil, 7f, 7f, 86f, 86f);
                        }
                    }
                    return bitmap;
                }
                using (SolidBrush brush2 = new SolidBrush(color2))
                {
                    FillRedX(graphics, brush2);
                    return bitmap;
                }
            }
        }

        private static GraphicsPath Squircle(float x, float y, float w, float h, float r)
        {
            GraphicsPath graphicsPath = new GraphicsPath();
            float scaledR = r * 2f;
            graphicsPath.AddArc(x, y, scaledR, scaledR, 180f, 90f);
            graphicsPath.AddArc(x + w - scaledR, y, scaledR, scaledR, 270f, 90f);
            graphicsPath.AddArc(x + w - scaledR, y + h - scaledR, scaledR, scaledR, 0f, 90f);
            graphicsPath.AddArc(x, y + h - scaledR, scaledR, scaledR, 90f, 90f);
            graphicsPath.CloseFigure();
            return graphicsPath;
        }

        private static Bitmap TryGetBrandImage()
        {
            if (brandTried)
            {
                return brandImage;
            }
            lock (brandLock)
            {
                if (brandTried)
                {
                    return brandImage;
                }
                brandTried = true;
                try
                {
                    using (Stream stream = typeof(IconArt).Assembly.GetManifestResourceStream(BrandResourceName))
                    {
                        if (stream != null)
                        {
                            using (Image image = Image.FromStream(stream, false, true))
                            {
                                brandImage = new Bitmap(image);
                            }
                        }
                    }
                }
                catch
                {
                    brandImage = null;
                }
                return brandImage;
            }
        }

        // 回退：红色粗 X（两条交叉斜杠），内嵌图标资源缺失时用
        private static void FillRedX(Graphics graphics, Brush brush)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddPolygon(new PointF[4]
                {
                    new PointF(34f, 22f),
                    new PointF(46f, 22f),
                    new PointF(66f, 78f),
                    new PointF(54f, 78f)
                });
                path.AddPolygon(new PointF[4]
                {
                    new PointF(66f, 22f),
                    new PointF(54f, 22f),
                    new PointF(34f, 78f),
                    new PointF(46f, 78f)
                });
                graphics.FillPath(brush, path);
            }
        }
    }
}
