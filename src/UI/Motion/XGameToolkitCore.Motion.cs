using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace XGameToolkitApp
{
    internal sealed partial class XGameToolkitCore
    {
        private int motionPreview = -1;

        // 启动画面进度（0..1；<0 表示不是启动画面，主界面的控件实例不画叠加层）
        private double splashProgress = -1;
        internal void SetSplashProgress(double value) { splashProgress = value; }
        private PerformancePreset artworkMode;
        private bool previewAppearance, motionPaintFailed;
        private CoreMotionScene motionScene;
        private Bitmap motionBackground;
        private Color motionBackgroundAccent;
        private bool motionBackgroundLight;
        private Size motionCanvasSize;
        private Point motionCanvasOffset;
        internal bool PreviewAppearance { get { return previewAppearance; } set { if(previewAppearance!=value){previewAppearance=value;RefreshVisual();} } }
        internal int SelectedMotion { get { return motionPreview >= 0 ? motionPreview : CoreMotionPreferences.Get(mode); } }
        internal void SetMotionPreview(int id)
        {
            if (id != -1 && !CoreMotionCatalog.Valid(id)) throw new ArgumentOutOfRangeException("id");
            if(motionPreview==id)return;
            motionPreview=id;DropCache();SyncAnimationTimer();Invalidate();
        }
        internal void PaintSnapshot(Graphics graphics,double seconds) { RenderFrame(graphics,seconds); }
        private void DropMotionCache()
        {
            if(motionScene!=null){motionScene.Dispose();motionScene=null;}
            if(motionBackground!=null){motionBackground.Dispose();motionBackground=null;}
            motionPaintFailed=false;
        }
        private void EnsureMotionBackground(Color color)
        {
            Form form=FindForm();Size canvas=form==null?ClientSize:form.ClientSize;Point offset=Point.Empty;
            for(Control c=this;c!=null&&!(c is Form);c=c.Parent)offset.Offset(c.Left,c.Top);
            if(motionBackground!=null&&motionBackground.Size==ClientSize&&motionBackgroundAccent==color&&motionBackgroundLight==Theme.LightMode&&motionCanvasSize==canvas&&motionCanvasOffset==offset)return;
            if(motionBackground!=null){motionBackground.Dispose();motionBackground=null;}
            Bitmap bitmap=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
            try
            {
                using(Graphics g=Graphics.FromImage(bitmap))
                {
                    g.Clear(Theme.Bg);
                    if(immersive)WorkspaceCanvasSurface.Paint(g,this,ClientRectangle,color);
                    else
                    {
                        Rectangle r=new Rectangle(0,0,Math.Max(1,Width-1),Math.Max(1,Height-1));
                        using(GraphicsPath path=Theme.TechPath(r,Theme.S(13)))
                        {
                            using(var b=new LinearGradientBrush(r,Theme.Inset,Theme.Card,LinearGradientMode.ForwardDiagonal))g.FillPath(b,path);
                            using(var p=new Pen(Theme.Stroke))g.DrawPath(p,path);
                        }
                    }
                    DrawGrid(g);
                }
                motionBackground=bitmap;motionBackgroundAccent=color;motionBackgroundLight=Theme.LightMode;motionCanvasSize=canvas;motionCanvasOffset=offset;
            }
            catch { bitmap.Dispose();throw; }
        }
        private void RenderCustomMotion(Graphics g,double seconds,int id)
        {
            Color color=previewAppearance?Theme.ModeColor(mode):Theme.Accent;
            if(!guardEnabled)color=Col.Lerp(Theme.Faint,color,.55f);
            GraphicsState saved=g.Save();
            try
            {
                if(Backdrop.AppliesTo(this))
                {
                    // 壁纸开启时只画壁纸 + 壁纸动效，原来的动效场景（星鲸/视界）不再画，避免挡住壁纸上的 X。
                    Backdrop.Paint(g,this,ClientRectangle);
                    DrawBackdropPulse(g,seconds*(guardEnabled?1:.35),color);
                }
                else
                {
                    EnsureMotionBackground(color);
                    g.DrawImageUnscaled(motionBackground,0,0);
                    if(!motionPaintFailed)
                    {
                        if(motionScene==null)motionScene=new CoreMotionScene();
                        RectangleF bounds=new RectangleF(0,0,Width,Height);
                        motionScene.Draw(g,bounds,id,seconds*(guardEnabled?1:.35),color,Theme.LightMode);
                    }
                    else DrawMotionFallback(g,color);
                    DrawBackdropPulse(g,seconds*(guardEnabled?1:.35),color);
                }
            }
            catch(ArgumentException error){ FailMotion(error);DrawMotionFallback(g,color); }
            catch(ExternalException error){ FailMotion(error);DrawMotionFallback(g,color); }
            catch(InvalidOperationException error){ FailMotion(error);DrawMotionFallback(g,color); }
            finally { g.Restore(saved); }
        }
        private void FailMotion(Exception error)
        {
            motionPaintFailed=true;timer.Stop();clock.Stop();
            Logger.Warn(Logger.Format("动效停止={0}；尺寸={1}x{2}; {3}", "Animation stopped={0}; size={1}x{2}; {3}", CoreMotionCatalog.Key(SelectedMotion), Width, Height, error));
        }
        private void DrawMotionFallback(Graphics g,Color color)
        {
            try {TextRenderer.DrawText(g,CoreMotionCatalog.Name(SelectedMotion),Font,ClientRectangle,color,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);}
            catch(ArgumentException){}catch(ExternalException){}
        }
        // v9 壁纸里大 X 的 12 点轮廓（图上相对坐标 0..1，略向内收，保证光只落在 X 里面；
        // v9 是 1824×1376 的 4:3 图，X 更大更居中，仪表盘指针已去掉；按 v9 实测画面重新量的，
        // v6 的坐标已作废）。顺序为顺时针：左上尖 → 上内凹 → 右上尖 → 右内凹 → 右下尖 →
        // 下内凹 → 左下尖 → 左内凹。
        private static readonly PointF[] BackdropXShape = new PointF[]
        {
            new PointF(0.145f, 0.125f), new PointF(0.360f, 0.130f), new PointF(0.505f, 0.345f),
            new PointF(0.625f, 0.195f), new PointF(0.745f, 0.215f), new PointF(0.665f, 0.465f),
            new PointF(0.825f, 0.675f), new PointF(0.610f, 0.660f), new PointF(0.505f, 0.545f),
            new PointF(0.375f, 0.755f), new PointF(0.145f, 0.810f), new PointF(0.335f, 0.465f)
        };

        // v9 壁纸右下 "Game Toolkit" 文字的范围（图上相对坐标 0..1），文字微光只画在这个框里。
        private const float BackdropTextLeft = 0.435f;
        private const float BackdropTextTop = 0.715f;
        private const float BackdropTextRight = 0.860f;
        private const float BackdropTextBottom = 0.825f;

        private bool TryGetXPath(out GraphicsPath path, out PointF center)
        {
            path = null;
            center = PointF.Empty;
            PointF[] pts = new PointF[BackdropXShape.Length];
            for (int i = 0; i < BackdropXShape.Length; i++)
            {
                if (!Backdrop.TryImagePoint(this, BackdropXShape[i].X, BackdropXShape[i].Y, out pts[i]))
                {
                    return false;
                }
            }
            path = new GraphicsPath();
            path.AddPolygon(pts);
            RectangleF bounds = path.GetBounds();
            center = new PointF(bounds.Left + bounds.Width / 2f, bounds.Top + bounds.Height / 2f);
            return true;
        }

        // 背景壁纸动效（收着的）：光只在 X 轮廓内呼吸、流光只沿 X 边缘走、粒子只在画面上半部分、
        // "Game Toolkit" 文字微光只在文字框内；画布本身在菜单栏上方，底部文字/菜单栏区域不在此控件内，
        // 不会被任何光效碰到。无缝循环：壁纸每帧都先画满画布，所有动效相位都是 t 的连续周期函数，
        // 没有任何全局淡入淡出，任何一帧壁纸都完整可见，绝不出现黑屏。
        // 任何一步失败都静默跳过，绝不让动效拖垮主界面。
        private void DrawBackdropPulse(Graphics g, double seconds, Color accent)
        {
            try
            {
                if (Width < 120 || Height < 120)
                {
                    return;
                }
                float dim = Theme.LightMode ? 0.45f : 1f;
                double t = seconds;
                double breathe = 0.5 + 0.5 * Math.Sin(t * 0.9);
                GraphicsPath xPath;
                PointF xCenter;
                if (TryGetXPath(out xPath, out xCenter))
                {
                    using (xPath)
                    {
                        // 1) X 轮廓内呼吸光：径向渐变只画在 X 多边形里面，不向外扩散
                        int glowAlpha = (int)((26 + 30 * breathe) * dim);
                        using (PathGradientBrush glow = new PathGradientBrush(xPath))
                        {
                            glow.CenterPoint = xCenter;
                            glow.CenterColor = Color.FromArgb(glowAlpha, accent);
                            glow.SurroundColors = new Color[] { Color.FromArgb(0, accent) };
                            g.FillPath(glow, xPath);
                        }
                        // X 边缘高光（呼吸）
                        using (Pen edge = new Pen(Color.FromArgb((int)((40 + 50 * breathe) * dim), accent), Math.Max(1f, Theme.S(1))))
                        {
                            g.DrawPath(edge, xPath);
                        }
                        // 2) 流光沿 X 边缘走（彗星沿多边形周长移动，带短拖尾；多边形闭合，
                        // 绕完一圈回到起点位置连续，无跳变）
                        DrawXPathComet(g, xPath, t, accent, dim);
                    }
                }
                else
                {
                    // 没有壁纸：画布上半区中央一团柔和呼吸光
                    float cx = Width / 2f, cy = Height * 0.32f;
                    float r = Math.Min(Width, Height) * 0.30f;
                    using (GraphicsPath ellipse = new GraphicsPath())
                    {
                        ellipse.AddEllipse(cx - r, cy - r, r * 2, r * 2);
                        using (PathGradientBrush glow = new PathGradientBrush(ellipse))
                        {
                            glow.CenterPoint = new PointF(cx, cy);
                            glow.CenterColor = Color.FromArgb((int)((26 + 30 * breathe) * dim), accent);
                            glow.SurroundColors = new Color[] { Color.FromArgb(0, accent) };
                            g.FillPath(glow, ellipse);
                        }
                    }
                }
                // 3) "Game Toolkit" 文字微光（只在文字框内呼吸，不扩散；v9 壁纸右下）
                DrawBackdropTextGlow(g, t, accent, dim);
                // 4) 粒子只在画面上半部分飘动
                DrawBackdropParticles(g, t, accent, dim);
                // 5) 两侧游戏符号闪烁（上半部分）
                DrawBackdropSymbols(g, t, accent, dim);
                // 6) 启动画面叠加层（只在启动画面的控件实例上画，主界面 splashProgress < 0，不画）
                if (splashProgress >= 0)
                {
                    DrawSplashOverlay(g, splashProgress, accent, dim);
                }
            }
            catch (ArgumentException) { }
            catch (ExternalException) { }
            catch (InvalidOperationException) { }
        }

        // 启动画面叠加层（全部收敛在画面内，不扩散）：黑场淡出、HUD 角框划入、
        // "Game Toolkit" 文字逐字点亮、底部细红条加载。progress 0..1 由启动画面按
        // 约 3.5 秒推进；任何一步失败都静默跳过，绝不拖垮主界面。
        private void DrawSplashOverlay(Graphics g, double progress, Color accent, float dim)
        {
            try
            {
                int w = Width, h = Height;
                if (w < 120 || h < 120)
                {
                    return;
                }
                // 1) HUD 角框：前 18% 从 0 长到满长，四角各一个 L 形红框
                double hud = Math.Min(1.0, progress / 0.18);
                if (hud > 0)
                {
                    float inset = Math.Max(10f, Math.Min(w, h) * 0.02f);
                    float len = (float)(Math.Max(18f, Math.Min(w, h) * 0.06f) * hud);
                    int alpha = (int)(200 * hud * dim);
                    if (alpha > 0)
                    {
                        using (Pen pen = new Pen(Color.FromArgb(alpha, accent), 2f))
                        {
                            g.DrawLine(pen, inset, inset + len, inset, inset);
                            g.DrawLine(pen, inset, inset, inset + len, inset);
                            g.DrawLine(pen, w - inset - len, inset, w - inset, inset);
                            g.DrawLine(pen, w - inset, inset, w - inset, inset + len);
                            g.DrawLine(pen, inset, h - inset - len, inset, h - inset);
                            g.DrawLine(pen, inset, h - inset, inset + len, h - inset);
                            g.DrawLine(pen, w - inset - len, h - inset, w - inset, h - inset);
                            g.DrawLine(pen, w - inset, h - inset - len, w - inset, h - inset);
                        }
                    }
                }
                // 2) "Game Toolkit" 逐字点亮：亮光从文字框左端扫到右端，只画在框内
                PointF textTopLeft, textBottomRight;
                if (Backdrop.TryImagePoint(this, BackdropTextLeft, BackdropTextTop, out textTopLeft)
                    && Backdrop.TryImagePoint(this, BackdropTextRight, BackdropTextBottom, out textBottomRight))
                {
                    RectangleF textRect = RectangleF.FromLTRB(textTopLeft.X, textTopLeft.Y, textBottomRight.X, textBottomRight.Y);
                    if (textRect.Width >= 10 && textRect.Height >= 4)
                    {
                        double sweep = (progress - 0.14) / 0.57;
                        if (sweep > 0)
                        {
                            if (sweep > 1) sweep = 1;
                            float litRight = textRect.X + (float)(textRect.Width * sweep);
                            RectangleF lit = RectangleF.FromLTRB(textRect.X, textRect.Y, litRight, textRect.Bottom);
                            using (SolidBrush litBrush = new SolidBrush(Color.FromArgb((int)(36 * dim), accent)))
                            {
                                g.FillRectangle(litBrush, lit);
                            }
                            if (sweep < 1)
                            {
                                using (Pen edge = new Pen(Color.FromArgb((int)(220 * dim), Color.White), 2f))
                                {
                                    g.DrawLine(edge, litRight, textRect.Y, litRight, textRect.Bottom);
                                }
                            }
                        }
                    }
                }
                // 3) 底部细红条加载：居中，宽 42%，3px 高，按进度填满
                float barW = w * 0.42f;
                float barX = (w - barW) / 2f;
                float barY = h - Math.Max(24f, h * 0.038f);
                using (SolidBrush track = new SolidBrush(Color.FromArgb((int)(40 * dim), accent)))
                {
                    g.FillRectangle(track, barX, barY, barW, 3f);
                }
                float filled = barW * (float)Math.Min(1.0, progress);
                if (filled > 0)
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb((int)(230 * dim), accent)))
                    {
                        g.FillRectangle(fill, barX, barY, filled, 3f);
                    }
                    using (SolidBrush head = new SolidBrush(Color.FromArgb((int)(220 * dim), Color.White)))
                    {
                        g.FillEllipse(head, barX + filled - 2f, barY - 1.5f, 4f, 6f);
                    }
                }
                // 4) 黑场淡出：前 25% 从纯黑底淡到全亮，盖在最上层，X 像通电一样亮起
                double fadeIn = Math.Min(1.0, progress / 0.25);
                int blackAlpha = (int)((1.0 - fadeIn) * 255);
                if (blackAlpha > 0)
                {
                    using (SolidBrush black = new SolidBrush(Color.FromArgb(blackAlpha, Theme.Bg)))
                    {
                        g.FillRectangle(black, 0, 0, w, h);
                    }
                }
            }
            catch (ArgumentException) { }
            catch (ExternalException) { }
            catch (InvalidOperationException) { }
        }

        // "Game Toolkit" 文字微光：径向渐变只画在文字框内，中心亮、边缘归零，不向外扩散；
        // 呼吸是 t 的纯正弦，循环无缝。
        private void DrawBackdropTextGlow(Graphics g, double t, Color accent, float dim)
        {
            PointF topLeft, bottomRight;
            if (!Backdrop.TryImagePoint(this, BackdropTextLeft, BackdropTextTop, out topLeft))
            {
                return;
            }
            if (!Backdrop.TryImagePoint(this, BackdropTextRight, BackdropTextBottom, out bottomRight))
            {
                return;
            }
            RectangleF rect = RectangleF.FromLTRB(topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y);
            if (rect.Width < 10 || rect.Height < 4)
            {
                return;
            }
            double breathe = 0.5 + 0.5 * Math.Sin(t * 0.9 + 1.3);
            int alpha = (int)((10 + 18 * breathe) * dim);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddRectangle(rect);
                using (PathGradientBrush glow = new PathGradientBrush(path))
                {
                    glow.CenterPoint = new PointF(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f);
                    glow.CenterColor = Color.FromArgb(alpha, accent);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, accent) };
                    g.FillPath(glow, path);
                }
            }
        }

        private void DrawXPathComet(Graphics g, GraphicsPath xPath, double t, Color accent, float dim)
        {
            PointF[] pts = xPath.PathPoints;
            if (pts == null || pts.Length < 3)
            {
                return;
            }
            float[] lens = new float[pts.Length];
            float total = 0f;
            for (int i = 0; i < pts.Length; i++)
            {
                PointF a = pts[i];
                PointF b = pts[(i + 1) % pts.Length];
                float dx = b.X - a.X, dy = b.Y - a.Y;
                lens[i] = (float)Math.Sqrt(dx * dx + dy * dy);
                total += lens[i];
            }
            if (total < 1f)
            {
                return;
            }
            // 每约 9 秒绕 X 一圈
            float dist = (float)(((t * 0.11) % 1.0) * total);
            for (int k = 0; k < 3; k++)
            {
                float d = dist - k * total * 0.02f;
                if (d < 0)
                {
                    d += total;
                }
                float acc = 0f;
                for (int i = 0; i < pts.Length; i++)
                {
                    if (d <= acc + lens[i] || i == pts.Length - 1)
                    {
                        float f = (lens[i] > 0) ? (d - acc) / lens[i] : 0f;
                        PointF a = pts[i], b = pts[(i + 1) % pts.Length];
                        float x = a.X + (b.X - a.X) * f, y = a.Y + (b.Y - a.Y) * f;
                        int alpha = (int)((150 - k * 55) * dim);
                        float r = (k == 0) ? 3.2f : 2.2f;
                        using (SolidBrush dot = new SolidBrush(Color.FromArgb(Math.Max(0, alpha), Color.White)))
                        {
                            g.FillEllipse(dot, x - r, y - r, r * 2, r * 2);
                        }
                        break;
                    }
                    acc += lens[i];
                }
            }
        }

        private void DrawBackdropParticles(Graphics g, double t, Color accent, float dim)
        {
            int count = 26;
            float w = Width, h = Height;
            for (int i = 0; i < count; i++)
            {
                // 黄金角定点；y 只在画布上半部分（6% 到 48%），缓慢起伏，不下沉到底部
                double golden = i * 2.39996;
                float bx = (float)((0.5 + 0.47 * Math.Cos(golden)) * w);
                float by = (float)((0.06 + 0.42 * (0.5 + 0.5 * Math.Sin(golden * 2.7))) * h);
                float x = bx + (float)(Math.Sin(t * 0.12 + i) * 6);
                float y = by + (float)(Math.Sin(t * 0.15 + i * 1.7) * 4);
                int alpha = (int)((20 + 45 * (0.5 + 0.5 * Math.Sin(t * 0.8 + i * 2.1))) * dim);
                float r = 1.2f + (i % 3) * 0.3f;
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(Math.Max(0, alpha), accent)))
                {
                    g.FillEllipse(dot, x - r, y - r, r * 2, r * 2);
                }
            }
        }

        private void DrawBackdropSymbols(Graphics g, double t, Color accent, float dim)
        {
            float size = Math.Max(8f, Math.Min(Width, Height) * 0.022f);
            // v9 壁纸两侧的 A/B/X/Y 按键符号列：左列约 x=0.065，右列约 x=0.925
            float[] ys = { 0.30f, 0.46f, 0.62f };
            for (int side = 0; side < 2; side++)
            {
                float x = (side == 0) ? Width * 0.065f : Width * 0.925f - size;
                for (int i = 0; i < 3; i++)
                {
                    double phase = Math.Sin(t * 1.2 + (side * 3 + i) * 1.15);
                    int alpha = (int)((24 + 66 * Math.Max(0, phase)) * dim);
                    if (alpha < 6)
                    {
                        continue;
                    }
                    using (Pen pen = new Pen(Color.FromArgb(alpha, accent), 1f))
                    {
                        float y = Height * ys[i];
                        using (GraphicsPath p = Theme.Rounded(new Rectangle((int)x, (int)y, (int)size, (int)size), Math.Max(1, (int)(size * 0.25f))))
                        {
                            g.DrawPath(pen, p);
                        }
                    }
                }
            }
        }
    }
}
