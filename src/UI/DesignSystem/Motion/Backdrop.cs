using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace XGameToolkitApp
{
    internal static class Backdrop
    {
        private const string DimKey = "BackdropDim";

        private const string StoreName = "backdrop.img";

        // 随 exe 内嵌的默认壁纸（src/Assets/Backdrop.png，由构建编进程序集）；文件缺失时回退纯色背景
        private const string BundledResourceName = "XGameToolkit.Brand.Backdrop.png";

        private const int CardAlphaDark = 182; // 液态玻璃：更透，壁纸从卡片后面透出来

        private const int CardAlphaLight = 100;

        private const int NavAlphaLight = 80;

        private const int SourceMaxEdge = 2560;

        // 磨砂玻璃：在 1/4 分辨率上模糊再放大回来，成本约为全尺寸的 1/16；
        // 模糊图每次壁纸缓存重建时才算一次，之后卡片重绘只是一次贴图。
        private const int FrostDownscale = 4;

        private const int FrostRadiusPx = 16; // 模糊半径（96 DPI 下的像素，按界面缩放放大）

        private const int FrostPasses = 3;

        private static readonly int[] DimDark = new int[3] { 120, 170, 214 };

        private static readonly float[] LightFloorMix = new float[3] { 0.9f, 0.94f, 0.97f };

        private static Bitmap source;

        private static Bitmap fitted;

        // fitted 的磨砂（模糊）版本，尺寸相同；frostedFrom 记录它是由哪张 fitted 算出来的。
        // 模糊失败时 frosted 为 null 且 frostedFrom 已记下，同一张 fitted 不会重复尝试。
        private static Bitmap frosted;

        private static Bitmap frostedFrom;

        private static Size fittedFor;

        private static int fittedReserve = -1;

        private static int fittedDim = -1;

        private static bool fittedLight;

        private static int dim = 1;

        public static bool Active
        {
            get
            {
                return source != null;
            }
        }

        public static string StorePath
        {
            get
            {
                return Path.Combine(Paths.Data, StoreName);
            }
        }

        // 把壁纸图上的相对点（fx/fy：0..1）换算成指定控件内的坐标；没有壁纸时返回 false。
        // 与 DrawCover 同一套 cover 缩放：图按 max(宽比, 高比) 放大后居中裁切。
        // 换算用控件的可见位置（Left/Top 沿父链累加，已包含滚动量）。
        internal static bool TryImagePoint(Control c, float fx, float fy, out PointF point)
        {
            point = PointF.Empty;
            if (source == null || c == null)
            {
                return false;
            }
            Form form = c.FindForm();
            Size size = ((form != null) ? form.ClientSize : c.ClientSize);
            // 与 Fit 同一套铺图区域：只铺到窗体底部菜单栏上方。
            size = new Size(size.Width, Math.Max(1, size.Height - DockReserve(form)));
            if (size.Width <= 0 || size.Height <= 0 || source.Width <= 0 || source.Height <= 0)
            {
                return false;
            }
            float scale = Math.Max((float)size.Width / (float)source.Width, (float)size.Height / (float)source.Height);
            float w = source.Width * scale;
            float h = source.Height * scale;
            float x = (size.Width - w) / 2f + fx * w;
            float y = (size.Height - h) / 2f + fy * h;
            Point visible = VisibleOffsetToForm(c);
            point = new PointF(x - visible.X, y - visible.Y);
            return true;
        }

        // 控件在窗体客户区里的可见偏移：沿父链累加 Left/Top。
        // 注意：WinForms 滚动容器滚动后，子控件的 Left/Top 已经是滚过之后的屏幕位置
        // （逻辑位置 = Bounds 减去 AutoScrollPosition），所以这里不能再加一次
        // AutoScrollPosition，否则滚动量会被算两遍，壁纸切片越滚越错位、图案重叠。
        private static Point VisibleOffsetToForm(Control c)
        {
            int x = 0;
            int y = 0;
            for (Control control = c; control != null && !(control is Form); control = control.Parent)
            {
                x += control.Left;
                y += control.Top;
            }
            return new Point(x, y);
        }

        public static int Dim
        {
            get
            {
                return dim;
            }
            set
            {
                int valueSnapshot = ((value >= 0) ? ((value > 2) ? 2 : value) : 0);
                if (valueSnapshot != dim)
                {
                    dim = valueSnapshot;
                    Settings.SaveStr(DimKey, valueSnapshot.ToString(CultureInfo.InvariantCulture));
                    DropFitted();
                }
            }
        }

        public static bool AppliesTo(Control control)
        {
            if (!Active)
            {
                return false;
            }
            for (Control control2 = control; control2 != null; control2 = control2.Parent)
            {
                RoundPanel roundPanel = control2 as RoundPanel;
                if (roundPanel != null && !roundPanel.UseBackdrop)
                {
                    return false;
                }
                if (control2 is Form)
                {
                    // 启动画面也是壁纸 + 动效的宿主（主窗体之外的唯一例外）
                    return control2 is PanelForm || control2 is SplashForm;
                }
            }
            return false;
        }

        public static Color NavFill(Control control, Color baseFill)
        {
            if (!AppliesTo(control))
            {
                return baseFill;
            }
            return Col.Alpha(baseFill, Theme.LightMode ? NavAlphaLight : 180); // 液态玻璃：导航底更透
        }

        public static Color CardFill(Control control, Color baseFill)
        {
            if (!AppliesTo(control))
            {
                return baseFill;
            }
            return Col.Alpha(baseFill, Theme.LightMode ? CardAlphaLight : CardAlphaDark);
        }

        public static void Init()
        {
            int result;
            if (int.TryParse(Settings.LoadStr(DimKey, "1"), out result))
            {
                dim = ((result >= 0) ? ((result > 2) ? 2 : result) : 0);
            }
            LoadFromStore();
        }

        public static bool Choose(IWin32Window owner)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Title = Lang.T("backdrop.pick");
                openFileDialog.Filter = Lang.T("backdrop.filter") + "|*.jpg;*.jpeg;*.png;*.bmp";
                openFileDialog.CheckFileExists = true;
                if (openFileDialog.ShowDialog(owner) != DialogResult.OK)
                {
                    return false;
                }
                try
                {
                    using (Bitmap bitmap = Read(openFileDialog.FileName))
                    {
                        if (bitmap == null)
                        {
                            return false;
                        }
                        Directory.CreateDirectory(Paths.Data);
                        File.Copy(openFileDialog.FileName, StorePath, true);
                    }
                }
                catch (Exception error)
                {
                    Logger.LogFailure(Lang.T("log.backdrop.1"), error);
                    return false;
                }
            }
            LoadFromStore();
            return Active;
        }

        // 先删文件 删成了再卸下内存里的背景 删不掉就保留当前背景 免得重启后旧背景又回来
        public static void Clear()
        {
            try
            {
                if (File.Exists(StorePath))
                {
                    File.SetAttributes(StorePath, FileAttributes.Normal);
                    File.Delete(StorePath);
                }
            }
            catch (Exception error)
            {
                Logger.LogFailure(Lang.T("log.backdrop.2"), error);
                return;
            }
            // 清掉自定义背景后回到内嵌默认壁纸（没有内嵌壁纸时回到纯色背景）
            LoadFromStore();
        }

        public static void Paint(Graphics g, Control c, Rectangle client)
        {
            if (!AppliesTo(c) || client.Width <= 0 || client.Height <= 0)
            {
                return;
            }
            Bitmap bitmap = Fit(c);
            if (bitmap == null)
            {
                return;
            }
            Blit(g, c, client, bitmap);
        }

        // 液态玻璃：卡片背后的壁纸切片取"磨砂"（模糊）版本，
        // 壁纸里的大字和图案不再穿透到卡片文字后面。
        // 模糊图拿不到时（内存不足等）退回清晰切片，卡片照常显示。
        public static void PaintGlass(Graphics g, Control c, Rectangle client)
        {
            if (!AppliesTo(c) || client.Width <= 0 || client.Height <= 0)
            {
                return;
            }
            Bitmap bitmap = Fit(c);
            if (bitmap == null)
            {
                return;
            }
            Bitmap glass = Frosted(bitmap);
            Blit(g, c, client, (glass != null) ? glass : bitmap);
        }

        // 同上，但只画在 path 圈出的范围内（科技切角的卡片外形）；path 之外保持调用方已经画好的内容。
        public static void PaintGlassClipped(Graphics g, Control c, GraphicsPath path)
        {
            if (path == null || !AppliesTo(c))
            {
                return;
            }
            Rectangle bounds = Rectangle.Ceiling(path.GetBounds());
            bounds.Inflate(1, 1);
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(path, CombineMode.Intersect);
                PaintGlass(g, c, bounds);
            }
            finally
            {
                g.Restore(state);
            }
        }

        private static void Blit(Graphics g, Control c, Rectangle client, Bitmap bitmap)
        {
            int paintValue = 0;
            int paintValue2 = 0;
            // 按可见位置取切片：Left/Top 已是滚动后的屏幕位置，直接用即可；
            // 配合 DBPanel 滚动后整树重画，切片才会跟着卡片的真实位置走。
            Point visible = VisibleOffsetToForm(c);
            paintValue = visible.X;
            paintValue2 = visible.Y;
            Rectangle srcRect = new Rectangle(client.X + paintValue, client.Y + paintValue2, client.Width, client.Height);
            if (srcRect.X < bitmap.Width && srcRect.Y < bitmap.Height)
            {
                if (srcRect.X < 0)
                {
                    client.X -= srcRect.X;
                    client.Width += srcRect.X;
                    srcRect.Width += srcRect.X;
                    srcRect.X = 0;
                }
                if (srcRect.Y < 0)
                {
                    client.Y -= srcRect.Y;
                    client.Height += srcRect.Y;
                    srcRect.Height += srcRect.Y;
                    srcRect.Y = 0;
                }
                if (srcRect.Right > bitmap.Width)
                {
                    client.Width -= srcRect.Right - bitmap.Width;
                    srcRect.Width = bitmap.Width - srcRect.X;
                }
                if (srcRect.Bottom > bitmap.Height)
                {
                    client.Height -= srcRect.Bottom - bitmap.Height;
                    srcRect.Height = bitmap.Height - srcRect.Y;
                }
                if (srcRect.Width > 0 && srcRect.Height > 0)
                {
                    InterpolationMode interpolationMode = g.InterpolationMode;
                    PixelOffsetMode pixelOffsetMode = g.PixelOffsetMode;
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(bitmap, client, srcRect, GraphicsUnit.Pixel);
                    g.InterpolationMode = interpolationMode;
                    g.PixelOffsetMode = pixelOffsetMode;
                }
            }
        }

        public static void PaintPreview(Graphics g, Rectangle target)
        {
            if (!Active || g == null || target.Width <= 0 || target.Height <= 0)
            {
                return;
            }
            GraphicsState gstate = g.Save();
            try
            {
                g.SetClip(target, CombineMode.Intersect);
                InterpolationMode interpolationMode = g.InterpolationMode;
                PixelOffsetMode pixelOffsetMode = g.PixelOffsetMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                DrawCover(g, target, Theme.LightMode);
                if (!Theme.LightMode)
                {
                    using (SolidBrush brush = new SolidBrush(Col.Alpha(Theme.Bg, DimDark[dim])))
                    {
                        g.FillRectangle(brush, target);
                    }
                }
                g.InterpolationMode = interpolationMode;
                g.PixelOffsetMode = pixelOffsetMode;
            }
            finally
            {
                g.Restore(gstate);
            }
        }

        private static void LoadFromStore()
        {
            Drop();
            try
            {
                if (File.Exists(StorePath))
                {
                    source = Read(StorePath);
                }
            }
            catch (Exception error)
            {
                Logger.LogFailure(Lang.T("log.backdrop.3"), error);
            }
            if (source == null)
            {
                TryLoadBundled();
            }
        }

        private static bool TryLoadBundled()
        {
            try
            {
                using (Stream stream = typeof(Backdrop).Assembly.GetManifestResourceStream(BundledResourceName))
                {
                    if (stream == null)
                    {
                        return false;
                    }
                    using (MemoryStream copy = new MemoryStream())
                    {
                        stream.CopyTo(copy);
                        source = Decode(copy.ToArray());
                        return source != null;
                    }
                }
            }
            catch (Exception error)
            {
                Logger.LogFailure(Lang.T("log.backdrop.3"), error);
                return false;
            }
        }

        private static Bitmap Read(string path)
        {
            return Decode(File.ReadAllBytes(path));
        }

        private static Bitmap Decode(byte[] buffer)
        {
            using (MemoryStream stream = new MemoryStream(buffer))
            {
                using (Image image = Image.FromStream(stream, false, true))
                {
                    int heightLimit = Math.Max(image.Width, image.Height);
                    if (heightLimit <= SourceMaxEdge)
                    {
                        return new Bitmap(image);
                    }
                    double heightLimitRatio = 2560.0 / (double)heightLimit;
                    int width = Math.Max(1, (int)Math.Round((double)image.Width * heightLimitRatio));
                    int height = Math.Max(1, (int)Math.Round((double)image.Height * heightLimitRatio));
                    Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
                    using (Graphics graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        graphics.DrawImage(image, new Rectangle(0, 0, width, height));
                    }
                    return bitmap;
                }
            }
        }

        // 底部菜单栏（MainNavigation）在窗体底部占用的高度：壁纸只铺到菜单栏上方。
        // 菜单栏位置只随窗体尺寸变化（LayoutWorkspaceViewport 按窗体尺寸定位），
        // 所以按窗体尺寸找一次即可；找不到菜单栏（预览/测试）时返回 0，走原来的整窗铺图。
        private static int DockReserve(Form form)
        {
            if (form == null)
            {
                return 0;
            }
            Control dock = FindDock(form);
            if (dock == null || !dock.Visible)
            {
                return 0;
            }
            int top = dock.Top;
            for (Control parent = dock.Parent; parent != null && !(parent is Form); parent = parent.Parent)
            {
                top += parent.Top;
            }
            int reserve = form.ClientSize.Height - top;
            return (reserve > 0 && reserve < form.ClientSize.Height) ? reserve : 0;
        }

        private static Control FindDock(Control parent)
        {
            if (parent == null)
            {
                return null;
            }
            foreach (Control child in parent.Controls)
            {
                if (child.Name == "MainNavigation")
                {
                    return child;
                }
                Control found = FindDock(child);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        private static Bitmap Fit(Control c)
        {
            Form form = c.FindForm();
            Size size = ((form != null) ? form.ClientSize : c.ClientSize);
            if (size.Width <= 0 || size.Height <= 0)
            {
                return null;
            }
            // 壁纸只铺到窗体底部菜单栏（MainNavigation）上方：菜单栏占用的高度不铺图，
            // 壁纸底部的标语落在菜单栏之上，不被遮住。
            int reserve = DockReserve(form);
            Size content = new Size(size.Width, Math.Max(1, size.Height - reserve));
            if (fitted != null && fittedFor == size && fittedReserve == reserve && fittedDim == dim && fittedLight == Theme.LightMode)
            {
                return fitted;
            }
            DropFitted();
            Bitmap bitmap = null;
            try
            {
                bitmap = new Bitmap(content.Width, content.Height);
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    DrawCover(graphics, new Rectangle(0, 0, content.Width, content.Height), Theme.LightMode);
                }
                if (Theme.LightMode)
                {
                    int width = Math.Max(1, content.Width / 2);
                    int height = Math.Max(1, content.Height / 2);
                    using (Bitmap image = new Bitmap(width, height))
                    {
                        using (Graphics graphics2 = Graphics.FromImage(image))
                        {
                            graphics2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            graphics2.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            graphics2.DrawImage(bitmap, new Rectangle(0, 0, width, height), new Rectangle(0, 0, bitmap.Width, bitmap.Height), GraphicsUnit.Pixel);
                        }
                        using (Graphics graphics3 = Graphics.FromImage(bitmap))
                        {
                            graphics3.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            graphics3.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            graphics3.DrawImage(image, new Rectangle(0, 0, content.Width, content.Height), new Rectangle(0, 0, width, height), GraphicsUnit.Pixel);
                        }
                    }
                }
                if (!Theme.LightMode)
                {
                    using (Graphics graphics4 = Graphics.FromImage(bitmap))
                    {
                        using (SolidBrush brush = new SolidBrush(Col.Alpha(Theme.Bg, DimDark[dim])))
                        {
                            graphics4.FillRectangle(brush, 0, 0, content.Width, content.Height);
                        }
                    }
                }
                // 没有底部菜单栏时才向底部渐隐到纯色底；有菜单栏时壁纸本身就只铺到菜单栏上方，标语上方不再渐隐。
                if (reserve == 0)
                {
                    int fadeH = Math.Max(Theme.S(80), content.Height * 15 / 100);
                    using (LinearGradientBrush fade = new LinearGradientBrush(new Rectangle(0, content.Height - fadeH, content.Width, fadeH), Color.FromArgb(0, Theme.Bg), Theme.Bg, LinearGradientMode.Vertical))
                    {
                        using (Graphics graphics5 = Graphics.FromImage(bitmap))
                        {
                            graphics5.FillRectangle(fade, 0, content.Height - fadeH, content.Width, fadeH);
                        }
                    }
                }
                fitted = bitmap;
                bitmap = null;
                fittedFor = size;
                fittedReserve = reserve;
                fittedDim = dim;
                fittedLight = Theme.LightMode;
            }
            catch (Exception error)
            {
                Logger.RepeatedWarn("backdrop-fit", Lang.T("log.backdrop.4") + " " + error.GetType().Name + " - " + error.Message);
                if (bitmap != null)
                {
                    bitmap.Dispose();
                }
                DropFitted();
            }
            return fitted;
        }

        private static void DrawCover(Graphics g, Rectangle target, bool lightTone)
        {
            float lowerBound = Math.Max((float)target.Width / (float)source.Width, (float)target.Height / (float)source.Height);
            int roundedValue = (int)Math.Ceiling((float)source.Width * lowerBound);
            int roundedValue2 = (int)Math.Ceiling((float)source.Height * lowerBound);
            Rectangle rectangle = new Rectangle(target.X + (target.Width - roundedValue) / 2, target.Y + (target.Height - roundedValue2) / 2, roundedValue, roundedValue2);
            if (!lightTone)
            {
                g.DrawImage(source, rectangle);
                return;
            }
            Color color = Col.Lerp(Color.Black, Theme.Bg, LightFloorMix[dim]);
            float rRatio = (float)(int)color.R / 255f;
            float gRatio = (float)(int)color.G / 255f;
            float bRatio = (float)(int)color.B / 255f;
            using (ImageAttributes imageAttributes = new ImageAttributes())
            {
                imageAttributes.SetColorMatrix(new ColorMatrix(new float[5][]
                {
                    new float[5]
                    {
                        1f - rRatio,
                        0f,
                        0f,
                        0f,
                        0f
                    },
                    new float[5]
                    {
                        0f,
                        1f - gRatio,
                        0f,
                        0f,
                        0f
                    },
                    new float[5]
                    {
                        0f,
                        0f,
                        1f - bRatio,
                        0f,
                        0f
                    },
                    new float[5] { 0f, 0f, 0f, 1f, 0f },
                    new float[5] { rRatio, gRatio, bRatio, 0f, 1f }
                }), ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                g.DrawImage(source, rectangle, 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, imageAttributes);
            }
        }

        private static Bitmap Frosted(Bitmap from)
        {
            if (object.ReferenceEquals(frostedFrom, from))
            {
                return frosted;
            }
            DropFrosted();
            frostedFrom = from;
            try
            {
                frosted = BuildFrosted(from);
            }
            catch (Exception error)
            {
                DropFrosted();
                frostedFrom = from;
                Logger.RepeatedWarn("backdrop-glass", "backdrop glass blur failed: " + error.GetType().Name + " - " + error.Message);
            }
            return frosted;
        }

        private static Bitmap BuildFrosted(Bitmap from)
        {
            int w = Math.Max(1, from.Width / FrostDownscale);
            int h = Math.Max(1, from.Height / FrostDownscale);
            int radius = Math.Max(2, Theme.S(FrostRadiusPx) / FrostDownscale);
            Bitmap small = null;
            Bitmap result = null;
            try
            {
                small = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                using (Graphics graphics = Graphics.FromImage(small))
                {
                    using (ImageAttributes edge = new ImageAttributes())
                    {
                        // 镜像延伸边缘，缩放时窗口边缘不会混进半透明的黑边
                        edge.SetWrapMode(WrapMode.TileFlipXY);
                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        graphics.DrawImage(from, new Rectangle(0, 0, w, h), 0, 0, from.Width, from.Height, GraphicsUnit.Pixel, edge);
                    }
                }
                BlurSmall(small, radius);
                result = new Bitmap(from.Width, from.Height, PixelFormat.Format32bppPArgb);
                using (Graphics graphics2 = Graphics.FromImage(result))
                {
                    using (ImageAttributes edge2 = new ImageAttributes())
                    {
                        edge2.SetWrapMode(WrapMode.TileFlipXY);
                        graphics2.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        graphics2.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        graphics2.DrawImage(small, new Rectangle(0, 0, from.Width, from.Height), 0, 0, w, h, GraphicsUnit.Pixel, edge2);
                    }
                }
                Bitmap done = result;
                result = null;
                return done;
            }
            finally
            {
                if (small != null)
                {
                    small.Dispose();
                }
                if (result != null)
                {
                    result.Dispose();
                }
            }
        }

        private static void BlurSmall(Bitmap bitmap, int radius)
        {
            int w = bitmap.Width;
            int h = bitmap.Height;
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                if (data.Stride != w * 4)
                {
                    throw new InvalidOperationException("unexpected bitmap stride");
                }
                int[] pixels = new int[w * h];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                FrostBlur.Apply(pixels, w, h, radius, FrostPasses);
                Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }

        private static void DropFrosted()
        {
            if (frosted != null)
            {
                frosted.Dispose();
                frosted = null;
            }
            frostedFrom = null;
        }

        private static void DropFitted()
        {
            DropFrosted();
            if (fitted != null)
            {
                fitted.Dispose();
                fitted = null;
            }
            fittedFor = Size.Empty;
            fittedReserve = -1;
            fittedDim = -1;
        }

        private static void Drop()
        {
            DropFitted();
            if (source != null)
            {
                source.Dispose();
                source = null;
            }
        }

        public static void PaintOnCard(Graphics g, Control c, Rectangle rect)
        {
            if (!AppliesTo(c))
            {
                return;
            }
            for (Control parent = c.Parent; parent != null && !(parent is Form); parent = parent.Parent)
            {
                RoundPanel panel = parent as RoundPanel;
                if (panel != null || object.Equals(parent.Tag, "backdrop-card"))
                {
                    // 在卡片里面：和卡片本身一样取磨砂切片，否则子控件的底会和卡片对不上
                    PaintGlass(g, c, rect);
                    using (SolidBrush brush = new SolidBrush(CardFill(c, panel != null ? panel.Fill : Theme.Card))) g.FillRectangle(brush, rect);
                    return;
                }
            }
            Paint(g, c, rect);
        }
    }
}
