using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace XGameToolkitApp
{
    // 液态玻璃窗口：无边框窗口也要有大圆角。Windows 11 交给系统（DWM）圆角，抗锯齿；
    // 更早的系统退回到用圆角区域裁切窗口。
    internal static class GlassWindow
    {
        private const int DwmCornerPreference = 33;
        private const int DwmRound = 2;
        private static readonly ConditionalWeakTable<Form, object> applied = new ConditionalWeakTable<Form, object>();

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        internal static void Apply(Form form)
        {
            if (form == null) return;
            object marker;
            if (applied.TryGetValue(form, out marker)) return;
            applied.Add(form, new object());
            form.HandleCreated += delegate { Refresh(form); };
            form.SizeChanged += delegate { if (form.IsHandleCreated) Refresh(form); };
            if (form.IsHandleCreated) Refresh(form);
        }

        private static bool SystemRounds()
        {
            return Environment.OSVersion.Version.Major >= 10 && Environment.OSVersion.Version.Build >= 22000;
        }

        private static void Refresh(Form form)
        {
            try
            {
                if (SystemRounds())
                {
                    int value = DwmRound;
                    DwmSetWindowAttribute(form.Handle, DwmCornerPreference, ref value, 4);
                    return;
                }
                if (form.WindowState != FormWindowState.Normal || form.Width < 8 || form.Height < 8)
                {
                    form.Region = null;
                    return;
                }
                using (GraphicsPath path = GlassRim.RoundPath(new Rectangle(0, 0, form.Width, form.Height), Dpi.S(14)))
                {
                    Region old = form.Region;
                    form.Region = new Region(path);
                    if (old != null) old.Dispose();
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
