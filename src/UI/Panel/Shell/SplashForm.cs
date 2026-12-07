using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace XGameToolkitApp
{
    // 启动画面：主界面出现前播约 3.5 秒开场动画（点一下或按任意键跳过），再淡入主界面。
    // 壁纸和动效复用概览页的 XGameToolkitCore（同一套 v9 壁纸 + X 呼吸光/彗星光/粒子/
    // 文字微光），本文件只管时间线（进度、跳过、淡出）和兜底；任何一步出错都直接进主界面，
    // 绝不挡启动。只在本来就要显示主界面时调用（开机自启到托盘时不播）。
    internal sealed class SplashForm : Form
    {
        private const double DurationSeconds = 3.5;
        private const double FadeSeconds = 0.45;
        private const double SkipFadeSeconds = 0.12;

        private readonly XGameToolkitCore core;
        private readonly PanelForm panel;
        private readonly Timer timer;
        private readonly Stopwatch clock = new Stopwatch();
        private bool finishing;
        private double fadeStart = -1;
        private double fadeSeconds = FadeSeconds;

        private SplashForm(PanelForm panelForm, PerformancePreset mode, bool enabled)
        {
            panel = panelForm;
            FormBorderStyle = FormBorderStyle.None;
            GlassWindow.Apply(this);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Theme.S(1200), Theme.S(900));
            BackColor = Theme.Bg;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            core = new XGameToolkitCore();
            core.Dock = DockStyle.Fill;
            Controls.Add(core);
            try
            {
                core.SetState(mode, enabled, false);
                core.SetAnimationEnabled(true);
                core.SetForeground(true);
            }
            catch
            {
            }
            timer = new Timer();
            timer.Interval = 30;
            timer.Tick += OnTick;
            MouseDown += delegate { Skip(); };
            KeyDown += delegate { Skip(); };
            core.MouseDown += delegate { Skip(); };
            core.KeyDown += delegate { Skip(); };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            clock.Start();
            timer.Start();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            timer.Stop();
            clock.Stop();
            base.OnHandleDestroyed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Stop();
                timer.Dispose();
            }
            base.Dispose(disposing);
        }

        private void OnTick(object sender, EventArgs e)
        {
            try
            {
                double elapsed = clock.Elapsed.TotalSeconds;
                if (!finishing)
                {
                    double progress = Math.Min(1.0, elapsed / DurationSeconds);
                    core.SetSplashProgress(progress);
                    if (progress >= 1.0)
                    {
                        BeginFinish();
                    }
                    return;
                }
                double fade = (elapsed - fadeStart) / fadeSeconds;
                if (fade >= 1.0)
                {
                    timer.Stop();
                    Close();
                    return;
                }
                Opacity = 1.0 - fade;
            }
            catch
            {
                try { Close(); } catch { }
            }
        }

        private void Skip()
        {
            if (finishing)
            {
                return;
            }
            fadeSeconds = SkipFadeSeconds;
            BeginFinish();
        }

        private void BeginFinish()
        {
            if (finishing)
            {
                return;
            }
            finishing = true;
            fadeStart = clock.Elapsed.TotalSeconds;
            try
            {
                core.SetSplashProgress(1.0);
            }
            catch
            {
            }
            try
            {
                if (panel != null && !panel.IsDisposed && !panel.Disposing)
                {
                    panel.ShowPanel();
                }
            }
            catch
            {
            }
        }

        // 在主界面出现前播启动动画；只在本来就要显示主界面时调用。任何异常都静默返回，
        // 调用方继续正常显示主界面。
        internal static void ShowSplash(PanelForm panelForm, PerformancePreset mode, bool enabled)
        {
            if (panelForm == null || panelForm.IsDisposed || panelForm.Disposing)
            {
                return;
            }
            try
            {
                using (SplashForm splash = new SplashForm(panelForm, mode, enabled))
                {
                    splash.ShowDialog();
                }
            }
            catch (Exception error)
            {
                try
                {
                    Logger.Warn(Logger.Format("启动动画跳过={0}", "Splash skipped={0}", error.GetType().Name));
                }
                catch
                {
                }
            }
        }
    }
}
