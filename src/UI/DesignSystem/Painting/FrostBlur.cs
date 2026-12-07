using System;

namespace XGameToolkitApp
{
    // 磨砂玻璃用的模糊：在 int[] 的 ARGB 像素上做可分离的方框模糊，多遍叠加近似高斯。
    // 只处理 RGB，Alpha 一律写成不透明（壁纸缓存本身就是不透明的）。
    // 边缘按最近像素向外延伸，不会往窗口边缘混入黑边。
    // 不依赖 WinForms / GDI+，可以单独编译和测试。
    internal static class FrostBlur
    {
        private const int Opaque = unchecked((int)0xFF000000);

        internal static void Apply(int[] pixels, int width, int height, int radius, int passes)
        {
            if (pixels == null)
            {
                throw new ArgumentNullException("pixels");
            }
            if (width <= 0 || height <= 0 || pixels.Length < width * height)
            {
                throw new ArgumentException("pixel buffer does not match the size");
            }
            if (radius < 1 || passes < 1)
            {
                return;
            }
            int[] scratch = new int[width * height];
            for (int pass = 0; pass < passes; pass++)
            {
                for (int y = 0; y < height; y++)
                {
                    Line(pixels, scratch, y * width, 1, width, radius);
                }
                for (int x = 0; x < width; x++)
                {
                    Line(scratch, pixels, x, width, height, radius);
                }
            }
        }

        // 沿一行（或一列）做滑动窗口平均：窗口每前进一格，只加进一个像素、减掉一个像素。
        private static void Line(int[] source, int[] target, int start, int stride, int length, int radius)
        {
            int span = radius * 2 + 1;
            int half = span >> 1;
            int r = 0;
            int g = 0;
            int b = 0;
            for (int k = -radius; k <= radius; k++)
            {
                int p = source[start + Clamp(k, length) * stride];
                r += (p >> 16) & 255;
                g += (p >> 8) & 255;
                b += p & 255;
            }
            for (int i = 0; i < length; i++)
            {
                target[start + i * stride] = Opaque | (((r + half) / span) << 16) | (((g + half) / span) << 8) | ((b + half) / span);
                int incoming = source[start + Clamp(i + radius + 1, length) * stride];
                int outgoing = source[start + Clamp(i - radius, length) * stride];
                r += ((incoming >> 16) & 255) - ((outgoing >> 16) & 255);
                g += ((incoming >> 8) & 255) - ((outgoing >> 8) & 255);
                b += (incoming & 255) - (outgoing & 255);
            }
        }

        private static int Clamp(int index, int length)
        {
            return index < 0 ? 0 : (index >= length ? length - 1 : index);
        }
    }
}
