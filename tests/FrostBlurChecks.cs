using System;

namespace XGameToolkitApp
{
    // 磨砂玻璃模糊的行为检查：只编译 FrostBlur.cs，不涉及 WinForms、GDI+ 或应用入口。
    internal static class FrostBlurChecks
    {
        private static int checks;

        private static void Check(bool condition, string reason)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(reason);
        }

        private static int Pixel(int r, int g, int b)
        {
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
        }

        private static int Red(int p) { return (p >> 16) & 255; }

        private static int Green(int p) { return (p >> 8) & 255; }

        private static int Blue(int p) { return p & 255; }

        private static int[] Fill(int w, int h, int color)
        {
            int[] px = new int[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = color;
            return px;
        }

        // 纯色图经过模糊必须原样不变：四舍五入不能让颜色偏暗或偏亮
        private static void CheckSolidStaysSolid()
        {
            foreach (int level in new[] { 0, 1, 13, 128, 254, 255 })
            {
                int color = Pixel(level, 255 - level, (level * 7) & 255);
                int[] px = Fill(37, 23, color);
                FrostBlur.Apply(px, 37, 23, 4, 3);
                for (int i = 0; i < px.Length; i++)
                    Check(px[i] == color, "纯色图被模糊改变了: level=" + level + " index=" + i);
            }
        }

        // 左黑右白的竖直分界线：远处保持纯黑纯白，中间平滑过渡且单调
        private static void CheckStepEdgeIsSoftAndMonotonic()
        {
            int w = 80, h = 12;
            int[] px = new int[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = x < w / 2 ? Pixel(0, 0, 0) : Pixel(255, 255, 255);
            FrostBlur.Apply(px, w, h, 4, 3);
            int row = 5 * w;
            Check(Red(px[row + 0]) == 0, "左边缘不能被拉亮: " + Red(px[row + 0]));
            Check(Red(px[row + w - 1]) == 255, "右边缘不能被拉暗: " + Red(px[row + w - 1]));
            int transitional = 0;
            for (int x = 1; x < w; x++)
            {
                Check(Red(px[row + x]) >= Red(px[row + x - 1]), "过渡区不单调: x=" + x);
                int v = Red(px[row + x]);
                if (v > 0 && v < 255) transitional++;
            }
            Check(transitional >= 12, "分界线没有被明显软化: " + transitional);
            int mid = Red(px[row + w / 2 - 1]) + Red(px[row + w / 2]);
            Check(Math.Abs(mid - 255) <= 6, "分界线中点应接近 50% 灰: " + mid);
            for (int y = 0; y < h; y++)
                Check(px[y * w + 17] == px[row + 17], "同一列在各行应一致: y=" + y);
        }

        // 三个颜色通道互不串色
        private static void CheckChannelsAreIndependent()
        {
            int w = 60, h = 10;
            int[] px = new int[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = x < w / 2 ? Pixel(0, 40, 90) : Pixel(255, 40, 90);
            FrostBlur.Apply(px, w, h, 3, 3);
            for (int i = 0; i < px.Length; i++)
            {
                Check(Green(px[i]) == 40, "绿色通道被红色边缘影响: index=" + i);
                Check(Blue(px[i]) == 90, "蓝色通道被红色边缘影响: index=" + i);
            }
        }

        // 无论输入的 Alpha 是什么，输出一律不透明
        private static void CheckOutputIsOpaque()
        {
            int[] px = Fill(16, 16, 0x12345678);
            FrostBlur.Apply(px, 16, 16, 2, 2);
            for (int i = 0; i < px.Length; i++)
                Check(((px[i] >> 24) & 255) == 255, "输出必须不透明: index=" + i);
        }

        // 一块亮方块：中心保持明亮，方块外一圈被带亮，整体亮度基本守恒
        private static void CheckBlobSpreadsAndConservesLight()
        {
            int w = 96, h = 96;
            int[] px = Fill(w, h, Pixel(0, 0, 0));
            for (int y = 40; y < 56; y++)
                for (int x = 40; x < 56; x++)
                    px[y * w + x] = Pixel(255, 255, 255);
            long before = 0;
            for (int i = 0; i < px.Length; i++) before += Red(px[i]);
            FrostBlur.Apply(px, w, h, 3, 3);
            long after = 0;
            for (int i = 0; i < px.Length; i++) after += Red(px[i]);
            Check(Math.Abs(after - before) * 100 <= before * 2, "亮度总量应基本守恒: " + before + " -> " + after);
            Check(Red(px[48 * w + 48]) > 150, "方块中心不应被冲淡太多: " + Red(px[48 * w + 48]));
            Check(Red(px[48 * w + 36]) > 0, "方块外应被带亮一圈");
            Check(Red(px[48 * w + 10]) == 0, "远处不应受影响");
            Check(px[44 * w + 44] == px[44 * w + 51] || Math.Abs(Red(px[44 * w + 44]) - Red(px[44 * w + 51])) <= 2, "模糊应左右大致对称");
        }

        // 图比半径还小、只有一行或一列时也不能越界或崩溃
        private static void CheckTinyImages()
        {
            foreach (int[] size in new[] { new[] { 1, 1 }, new[] { 1, 9 }, new[] { 9, 1 }, new[] { 2, 2 }, new[] { 3, 5 } })
            {
                int[] px = Fill(size[0], size[1], Pixel(10, 200, 30));
                FrostBlur.Apply(px, size[0], size[1], 6, 3);
                for (int i = 0; i < px.Length; i++)
                    Check(px[i] == Pixel(10, 200, 30), "小图模糊结果不对: " + size[0] + "x" + size[1]);
            }
        }

        private static void CheckInvalidArguments()
        {
            bool threw = false;
            try { FrostBlur.Apply(null, 4, 4, 2, 2); } catch (ArgumentNullException) { threw = true; }
            Check(threw, "空缓冲区必须报错");
            threw = false;
            try { FrostBlur.Apply(new int[10], 4, 4, 2, 2); } catch (ArgumentException) { threw = true; }
            Check(threw, "缓冲区小于图像尺寸必须报错");
            int[] same = Fill(8, 8, Pixel(5, 6, 7));
            same[3] = Pixel(200, 100, 50);
            int[] copy = (int[])same.Clone();
            FrostBlur.Apply(same, 8, 8, 0, 3);
            FrostBlur.Apply(same, 8, 8, 3, 0);
            for (int i = 0; i < same.Length; i++) Check(same[i] == copy[i], "半径或遍数为 0 时应原样返回");
        }

        private static int Main()
        {
            try
            {
                CheckSolidStaysSolid();
                CheckStepEdgeIsSoftAndMonotonic();
                CheckChannelsAreIndependent();
                CheckOutputIsOpaque();
                CheckBlobSpreadsAndConservesLight();
                CheckTinyImages();
                CheckInvalidArguments();
                Console.WriteLine("FrostBlur checks passed: " + checks);
                return 0;
            }
            catch (Exception error)
            {
                Console.WriteLine("FrostBlur check failed: " + error.Message);
                return 1;
            }
        }
    }
}
