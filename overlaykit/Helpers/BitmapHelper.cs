using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace overlaykit.Helpers
{
    public static class BitmapHelper
    {
        public static Color ApplyBlurAndGetAverage(
            Bitmap target,
            ref byte[]? pixels,
            ref byte[]? scratch,
            int blurPasses)
        {
            int w = target.Width;
            int h = target.Height;
            var rect = new Rectangle(0, 0, w, h);
            var data = target.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                int bytes = Math.Abs(stride) * h;

                if (pixels == null || pixels.Length < bytes)
                    pixels = new byte[bytes];
                if (scratch == null || scratch.Length < bytes)
                    scratch = new byte[bytes];

                Marshal.Copy(data.Scan0, pixels, 0, bytes);

                ApplyBoxBlur(pixels, scratch, w, h, stride, blurPasses, preserveAlpha: false);

                Marshal.Copy(pixels, 0, data.Scan0, bytes);

                return ColorHelper.GetAverageFromBgra(pixels, w, h, stride);
            }
            finally
            {
                target.UnlockBits(data);
            }
        }

        public static void ApplyBoxBlur(
            byte[] src,
            byte[] dst,
            int width,
            int height,
            int stride,
            int passes,
            bool preserveAlpha = true)
        {
            if (width <= 0 || height <= 0 || passes <= 0)
                return;

            int channels = preserveAlpha ? 4 : 3;

            for (int p = 0; p < passes; p++)
            {
                for (int y = 0; y < height; y++)
                {
                    int row = y * stride;
                    for (int x = 0; x < width; x++)
                    {
                        int x0 = Math.Max(0, x - 1) * 4;
                        int x1 = x * 4;
                        int x2 = Math.Min(width - 1, x + 1) * 4;

                        for (int c = 0; c < channels; c++)
                            dst[row + x1 + c] = (byte)((src[row + x0 + c] + src[row + x1 + c] + src[row + x2 + c]) / 3);

                        if (!preserveAlpha)
                            dst[row + x1 + 3] = 255;
                    }
                }

                for (int y = 0; y < height; y++)
                {
                    int r0 = Math.Max(0, y - 1) * stride;
                    int r1 = y * stride;
                    int r2 = Math.Min(height - 1, y + 1) * stride;

                    for (int x = 0; x < width; x++)
                    {
                        int x1 = x * 4;
                        for (int c = 0; c < channels; c++)
                            src[r1 + x1 + c] = (byte)((dst[r0 + x1 + c] + dst[r1 + x1 + c] + dst[r2 + x1 + c]) / 3);

                        if (!preserveAlpha)
                            src[r1 + x1 + 3] = 255;
                    }
                }
            }
        }
    }
}