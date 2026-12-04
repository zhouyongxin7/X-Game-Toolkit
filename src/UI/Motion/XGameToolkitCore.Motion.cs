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
        // v6 壁纸里大 X 的 12 点轮廓（图上相对坐标 0..1，略向内收，保证光只落在 X 里面）
        private static readonly PointF[] BackdropXShape = new PointF[]
        {
            new PointF(0.335f, 0.27f), new PointF(0.425f, 0.27f), new PointF(0.48f, 0.42f),
            new PointF(0.60f, 0.27f), new PointF(0.70f, 0.27f), new PointF(0.58f, 0.51f),
            new PointF(0.64f, 0.75f), new PointF(0.55f, 0.75f), new PointF(0.48f, 0.60f),
            new PointF(0.37f, 0.75f), new PointF(0.28f, 0.75f), new PointF(0.42f, 0.51f)
        };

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

        // 背景壁纸动效（收着的）：光只在 X 轮廓内呼吸、流光只沿 X 边缘走、粒子只在画面上半部分；
        // 画布本身在菜单栏上方，底部文字/菜单栏区域不在此控件内，不会被任何光效碰到。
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
                        // 2) 流光沿 X 边缘走（彗星沿多边形周长移动，带短拖尾）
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
                // 3) 仪表盘指针扫动（壁纸右上仪表盘，映射不到时跳过）
                DrawBackdropNeedle(g, t, accent, dim);
                // 4) 粒子只在画面上半部分飘动
                DrawBackdropParticles(g, t, accent, dim);
                // 5) 两侧游戏符号闪烁（上半部分）
                DrawBackdropSymbols(g, t, accent, dim);
            }
            catch (ArgumentException) { }
            catch (ExternalException) { }
            catch (InvalidOperationException) { }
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

        private void DrawBackdropNeedle(Graphics g, double t, Color accent, float dim)
        {
            PointF pivot, right;
            if (!Backdrop.TryImagePoint(this, 0.64f, 0.28f, out pivot))
            {
                return;
            }
            if (!Backdrop.TryImagePoint(this, 1f, 0.28f, out right))
            {
                return;
            }
            // 指针长约等于图宽的 13%
            float len = (right.X - pivot.X) / 0.36f * 0.13f;
            if (len < 8f)
            {
                return;
            }
            // 在 -55 度到 +55 度（以向上为 0 度）之间缓慢扫动，约 14 秒一个来回
            double sweep = 0.5 - 0.5 * Math.Cos(t * 0.45);
            double ang = (-55 + 110 * sweep) * Math.PI / 180.0;
            float x2 = pivot.X + (float)(Math.Sin(ang) * len);
            float y2 = pivot.Y - (float)(Math.Cos(ang) * len);
            using (Pen needle = new Pen(Color.FromArgb((int)(170 * dim), accent), Math.Max(1.5f, Theme.S(2))))
            {
                needle.StartCap = LineCap.Round;
                needle.EndCap = LineCap.Round;
                g.DrawLine(needle, pivot, new PointF(x2, y2));
            }
            using (SolidBrush dot = new SolidBrush(Color.FromArgb((int)(200 * dim), accent)))
            {
                g.FillEllipse(dot, pivot.X - 3f, pivot.Y - 3f, 6f, 6f);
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
            float[] ys = { 0.16f, 0.28f, 0.40f };
            for (int side = 0; side < 2; side++)
            {
                float x = (side == 0) ? Width * 0.045f : Width * 0.955f - size;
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
