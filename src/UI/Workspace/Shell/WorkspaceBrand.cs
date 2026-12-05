using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace XGameToolkitApp
{
    // 窗口左上角品牌块：左边是红 X 图标，右边是一句话标语。
    // 图标 40px，字号 10pt，图标明显比文字大。标语是用户自己的话，原样写中文，
    // 不跟随界面语言切换（与壁纸上的标语同一句）。
    internal sealed class WorkspaceBrand : Control
    {
        internal const string Tagline = "为每个游戏玩家 给予优质的体验 ---周永鑫";

        private Bitmap logo;

        private PerformancePreset mode = Theme.CurrentMode;

        private bool enabled = true;

        private Color logoColor = Color.Empty;

        private bool paintFallback;

        private string paintStage = "logo";

        internal WorkspaceBrand()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            base.AccessibleName = "X Game Toolkit " + Tagline;
            base.AccessibleDescription = Tagline;
            base.AccessibleRole = AccessibleRole.StaticText;
            BackColor = Theme.Bg;
            base.TabStop = false;
        }

        internal void SetState(PerformancePreset value, bool guardEnabled)
        {
            if (mode != value || enabled != guardEnabled)
            {
                mode = value;
                enabled = guardEnabled;
                DropLogo();
                paintFallback = false;
                Invalidate();
            }
        }

        // 图标 + 间隙 + 标语宽 + 两端留白，供顶栏布局定宽。图标按 40px 算，
        // 与绘制时一致（绘制时图标 = min(40, 高度-6)，顶栏高 60，正好 40）。
        internal int MeasureWidth()
        {
            int icon = Theme.S(40);
            int textWidth = TextRenderer.MeasureText(Tagline, Theme.UI(10f, false), Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
            return Theme.S(8) + icon + Theme.S(10) + textWidth + Theme.S(8);
        }

        private void DropLogo()
        {
            if (logo != null)
            {
                logo.Dispose();
                logo = null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DropLogo();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Backdrop.AppliesTo(this))
            {
                Backdrop.Paint(e.Graphics, this, e.ClipRectangle);
                return;
            }
            using (SolidBrush brush = new SolidBrush(Theme.Bg))
            {
                e.Graphics.FillRectangle(brush, e.ClipRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (IsDisposed || Disposing || Width <= 0 || Height <= 0) return;
            // 可恢复的 GDI+ 故障不能进入 WinForms 持续错误绘制状态
            if (!paintFallback)
            {
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        PaintBrand(e.Graphics);
                        return;
                    }
                    catch (Exception error)
                    {
                        if (!RecoverablePaintError(error)) throw;
                        try
                        {
                            if (attempt == 0)
                                Logger.RepeatedInfo("workspace-brand-paint", Logger.Format("工作区标志绘制：重建资源，步骤={0}；{1}", "Workspace brand: rebuilding resources; stage={0}; {1}", paintStage, error.GetType().Name));
                            else
                                Logger.Warn(Logger.Format("工作区标志使用简化绘制，步骤={0}；{1}", "Workspace brand switched to simplified drawing; stage={0}; {1}", paintStage, error));
                        }
                        catch { }
                        DropLogo();
                    }
                }
                paintFallback = true;
            }
            try { PaintSimple(e.Graphics); }
            catch (Exception error) { if (!RecoverablePaintError(error)) throw; }
        }

        private static bool RecoverablePaintError(Exception error)
        {
            return error is ArgumentException || error is ExternalException
                || error is InvalidOperationException || error is OutOfMemoryException;
        }

        private void PaintBrand(Graphics graphics)
        {
            paintStage = "logo";
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int icon = Math.Max(1, Math.Min(Theme.S(40), base.Height - Theme.S(6)));
            Color color = Theme.ModeColor(mode);
            if (logo == null || logo.Width != icon || logoColor != color)
            {
                DropLogo();
                logo = IconArt.Render(icon, mode, enabled);
                logoColor = color;
            }
            int iconX = Theme.S(8);
            int iconY = (base.Height - icon) / 2;
            graphics.DrawImageUnscaled(logo, iconX, iconY);
            paintStage = "tagline";
            Rectangle textRect = new Rectangle(iconX + icon + Theme.S(10), 0,
                Math.Max(1, base.Width - (iconX + icon + Theme.S(10)) - Theme.S(8)), base.Height);
            TextRenderer.DrawText(graphics, Tagline, Theme.UI(10f, false), textRect, Theme.Fg,
                TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private void PaintSimple(Graphics graphics)
        {
            // 简化绘制：红 X 两笔 + 标语文字，保证任何情况下左上角都有东西。
            int icon = Math.Max(1, Math.Min(Theme.S(40), base.Height - Theme.S(6)));
            int iconX = Theme.S(8);
            int iconY = (base.Height - icon) / 2;
            using (Pen pen = new Pen(Theme.Accent, Math.Max(2f, Theme.S(3))))
            {
                graphics.DrawLine(pen, iconX, iconY, iconX + icon, iconY + icon);
                graphics.DrawLine(pen, iconX + icon, iconY, iconX, iconY + icon);
            }
            Rectangle textRect = new Rectangle(iconX + icon + Theme.S(10), 0,
                Math.Max(1, base.Width - (iconX + icon + Theme.S(10)) - Theme.S(8)), base.Height);
            TextRenderer.DrawText(graphics, Tagline, Theme.UI(10f, false), textRect, Theme.Fg,
                TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}
