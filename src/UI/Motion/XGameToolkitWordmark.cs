using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace XGameToolkitApp
{
    internal static class XGameToolkitWordmark
    {
        internal static GraphicsPath Create(Rectangle bounds)
        {
            GraphicsPath graphicsPath = new GraphicsPath(FillMode.Alternate);
            // Single bold "X" wordmark (black-and-gold X brand).
            // One 12-point outline polygon on the same 136 x 24 canvas as the
            // old PAVISE lettering, so the scaling math below is unchanged:
            // the X spans x = 52..84 (centred on 68), y = 0..24.
            Add(graphicsPath, 0f, 52f, 0f, 60f, 0f, 66f, 9f, 74f, 0f, 84f, 0f, 68f, 12f, 84f, 24f, 74f, 24f, 66f, 15f, 60f, 24f, 52f, 24f, 64f, 12f);
            float minLimit = Math.Max(0.001f, Math.Min((float)Math.Min(Theme.S(21), bounds.Height) / 24f, (float)Math.Max(1, bounds.Width - 1) / 136f));
            using (Matrix matrix = new Matrix(minLimit, 0f, -0.2f * minLimit, minLimit, (float)bounds.Left + 4.8f * minLimit, (float)bounds.Top + ((float)bounds.Height - 24f * minLimit) / 2f))
            {
                graphicsPath.Transform(matrix);
                return graphicsPath;
            }
        }

        private static void Add(GraphicsPath path, float left, params float[] coordinates)
        {
            PointF[] pointFItems = new PointF[coordinates.Length / 2];
            for (int i = 0; i < pointFItems.Length; i++)
            {
                pointFItems[i] = new PointF(left + coordinates[i * 2], coordinates[i * 2 + 1]);
            }
            path.AddPolygon(pointFItems);
        }
    }
}
