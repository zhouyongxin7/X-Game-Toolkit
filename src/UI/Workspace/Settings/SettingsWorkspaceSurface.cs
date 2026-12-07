using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace XGameToolkitApp
{
    internal sealed class SettingsWorkspaceSurface : DBPanel
    {
        internal SettingsWorkspaceSurface() { Tag = "backdrop-card"; }
        internal int DivisionX;

        internal int DivisionTop;

        internal int DivisionBottom;

        internal int HeaderLine;

        internal int FrameTop;

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Backdrop.AppliesTo(this)) Backdrop.Paint(e.Graphics, this, e.ClipRectangle);
            else e.Graphics.Clear(FrameTop > 0 ? Theme.Bg : Theme.Card);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(1, FrameTop + 1, base.Width - 3, base.Height - FrameTop - 3);
            if (r.Width <= 0 || r.Height <= 0)
            {
                return;
            }
            using (GraphicsPath path = GlassRim.RoundPath(r, Theme.S(16)))
            {
                Backdrop.PaintGlassClipped(graphics, this, path);
                using (SolidBrush brush = new SolidBrush(Backdrop.CardFill(this, Theme.Card)))
                {
                    graphics.FillPath(brush, path);
                }
                GlassRim.Draw(graphics, path, r, Theme.S(16), Theme.LightMode);
            }
            using (Pen pen3 = new Pen(Theme.Stroke))
            {
                if (HeaderLine > 0)
                {
                    graphics.DrawLine(pen3, Theme.S(20), HeaderLine, base.Width - Theme.S(20), HeaderLine);
                }
                if (DivisionX > 0 && DivisionBottom > DivisionTop)
                {
                    graphics.DrawLine(pen3, DivisionX, DivisionTop, DivisionX, DivisionBottom);
                }
            }
        }
    }
}
