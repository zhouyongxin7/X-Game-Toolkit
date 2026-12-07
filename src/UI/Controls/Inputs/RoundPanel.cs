using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace XGameToolkitApp
{
    internal class RoundPanel : Panel
    {
        public int Radius = Dpi.S(10);

        public Color Fill = Theme.Card;

        public Color Border = Color.Empty;

        public bool AccentEdge;

        public bool UseBackdrop = true;

        public RoundPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Backdrop.AppliesTo(this))
            {
                Backdrop.Paint(e.Graphics, this, e.ClipRectangle);
            }
            else
            {
                base.OnPaintBackground(e);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (base.Width < 2 || base.Height < 2)
            {
                return;
            }
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rectangle = new Rectangle(0, 0, base.Width - 1, base.Height - 1);
            int glassRadius = Math.Max(Theme.S(10), Radius);
            using (GraphicsPath graphicsPath = GlassRim.RoundPath(rectangle, glassRadius))
            {
                // 液态玻璃：先在卡片外形内垫磨砂壁纸，下面的半透明渐变再盖上去；
                // 切角之外仍是背景里清晰的壁纸，卡片边缘不会出现一块模糊的方角
                Backdrop.PaintGlassClipped(graphics, this, graphicsPath);
                if (Theme.LightMode)
                {
                    Color color = Backdrop.CardFill(this, Col.Lerp(Fill, Theme.Accent, 0.035f));
                    Color color2 = Backdrop.CardFill(this, Col.Lerp(Fill, Theme.Bg, 0.13f));
                    using (LinearGradientBrush brush = new LinearGradientBrush(rectangle, color, color2, LinearGradientMode.Vertical))
                    {
                        graphics.FillPath(brush, graphicsPath);
                    }
                }
                else
                {
                    // 液态玻璃：磨砂半透明底 + 纵向光泽渐变（顶亮、底暗、微红调）
                    Color glassTop = Backdrop.CardFill(this, Col.Lerp(Col.Lerp(Fill, Color.White, 0.10f), Theme.Accent, 0.05f));
                    Color glassBottom = Backdrop.CardFill(this, Col.Lerp(Fill, Color.Black, 0.12f));
                    using (LinearGradientBrush brush2 = new LinearGradientBrush(rectangle, glassTop, glassBottom, LinearGradientMode.Vertical))
                    {
                        graphics.FillPath(brush2, graphicsPath);
                    }
                }
                if (Theme.LightMode && AccentEdge)
                {
                    graphics.SetClip(graphicsPath);
                    Rectangle rect = new Rectangle(Math.Max(0, base.Width - Theme.S(220)), 0, Theme.S(220), Theme.S(104));
                    using (LinearGradientBrush brush3 = new LinearGradientBrush(rect, Col.Alpha(Theme.Accent, 0), Col.Alpha(Theme.Accent, 24), LinearGradientMode.BackwardDiagonal))
                    {
                        graphics.FillPolygon(brush3, new Point[3]
                        {
                            new Point(rect.Left, rect.Top),
                            new Point(rect.Right, rect.Top),
                            new Point(rect.Right, rect.Bottom)
                        });
                    }
                    graphics.ResetClip();
                }
                if (Border != Color.Empty)
                {
                    using (Pen pen = new Pen(Border))
                    {
                        graphics.DrawPath(pen, graphicsPath);
                    }
                }
                // 液态玻璃光边：渐变轮廓 + 内侧柔光 + 顶部镜面高光
                GlassRim.Draw(graphics, graphicsPath, rectangle, glassRadius, Theme.LightMode);
            }
            if (!AccentEdge)
            {
                return;
            }
            using (Pen pen4 = new Pen(Theme.Accent, Math.Max(1f, Theme.S(1))))
            {
                graphics.DrawLine(pen4, Theme.S(1), Theme.S(1), Math.Min(base.Width - Theme.S(8), Theme.S(58)), Theme.S(1));
            }
        }
    }
}
