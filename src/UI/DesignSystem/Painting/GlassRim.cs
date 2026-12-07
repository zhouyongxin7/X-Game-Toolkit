using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace XGameToolkitApp
{
    // 液态玻璃边框：大圆角 + 渐变光边（左上、右下亮，两侧淡）+ 内侧柔光 + 顶部镜面高光
    internal static class GlassRim
    {
        internal static GraphicsPath RoundPath(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(2, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            if (r.Width < 2 || r.Height < 2)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static void Draw(Graphics g, GraphicsPath path, Rectangle r, int radius, bool light)
        {
            if (r.Width < 4 || r.Height < 4) return;
            GraphicsState state = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color hi = light ? Col.Alpha(Color.White, 230) : Col.Alpha(Color.White, 120);
                Color mid = light ? Col.Alpha(Theme.StrokeHi, 60) : Col.Alpha(Color.White, 26);
                Color lo = light ? Col.Alpha(Color.White, 190) : Col.Alpha(Color.White, 70);
                using (LinearGradientBrush rim = new LinearGradientBrush(r, hi, lo, LinearGradientMode.ForwardDiagonal))
                {
                    ColorBlend blend = new ColorBlend(4);
                    blend.Positions = new float[] { 0f, 0.32f, 0.68f, 1f };
                    blend.Colors = new Color[] { hi, mid, mid, lo };
                    rim.InterpolationColors = blend;
                    using (Pen pen = new Pen(rim, 1.4f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
                // 内侧柔光：沿轮廓向内一圈很淡的亮边，像玻璃厚度
                Rectangle inner = Rectangle.Inflate(r, -2, -2);
                if (inner.Width > 6 && inner.Height > 6)
                {
                    using (GraphicsPath innerPath = RoundPath(inner, Math.Max(2, radius - 2)))
                    using (Pen glow = new Pen(light ? Col.Alpha(Color.White, 90) : Col.Alpha(Color.White, 14), 1f))
                    {
                        g.DrawPath(glow, innerPath);
                    }
                }
                // 顶部镜面高光：沿上边一条两端渐隐的亮线
                int x0 = r.Left + radius;
                int x1 = r.Right - radius;
                if (x1 - x0 > 8)
                {
                    Rectangle band = new Rectangle(x0, r.Top + 1, x1 - x0, 2);
                    using (LinearGradientBrush spec = new LinearGradientBrush(band, Color.Transparent, Color.Transparent, LinearGradientMode.Horizontal))
                    {
                        ColorBlend sb = new ColorBlend(3);
                        sb.Positions = new float[] { 0f, 0.5f, 1f };
                        Color peak = light ? Col.Alpha(Color.White, 240) : Col.Alpha(Color.White, 80);
                        sb.Colors = new Color[] { Col.Alpha(Color.White, 0), peak, Col.Alpha(Color.White, 0) };
                        spec.InterpolationColors = sb;
                        using (Pen pen = new Pen(spec, 1.2f))
                        {
                            g.DrawLine(pen, x0, r.Top + 1.5f, x1, r.Top + 1.5f);
                        }
                    }
                }
            }
            finally
            {
                g.Restore(state);
            }
        }
    }
}
