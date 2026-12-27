using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace overlaykit.Helpers
{
    public static class ColorHelper
    {
        public static void CaptureDownscaled(
            Rectangle screen,
            ref Bitmap? target,
            ref Bitmap? fullSize,
            int downscale,
            InterpolationMode mode = InterpolationMode.Bilinear)
        {
            int scale = Math.Max(1, downscale);
            int smallW = Math.Max(1, screen.Width / scale);
            int smallH = Math.Max(1, screen.Height / scale);

            if (fullSize == null || fullSize.Width != screen.Width || fullSize.Height != screen.Height)
            {
                fullSize?.Dispose();
                fullSize = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppArgb);
            }

            using (var g = Graphics.FromImage(fullSize))
            {
                g.CopyFromScreen(screen.Location, Point.Empty, screen.Size);
            }

            if (target == null || target.Width != smallW || target.Height != smallH)
            {
                target?.Dispose();
                target = new Bitmap(smallW, smallH, PixelFormat.Format32bppArgb);
            }

            using (var sg = Graphics.FromImage(target))
            {
                sg.CompositingMode = CompositingMode.SourceCopy;
                sg.InterpolationMode = mode;
                sg.PixelOffsetMode = PixelOffsetMode.Half;
                sg.DrawImage(fullSize, 0, 0, smallW, smallH);
            }
        }

        public static Color GetAverageColor(Bitmap bmp)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            if (w <= 0 || h <= 0)
                return Color.FromArgb(0, 0, 0);

            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                int bytes = Math.Abs(stride) * h;

                byte[] buffer = new byte[bytes];
                Marshal.Copy(data.Scan0, buffer, 0, bytes);

                return GetAverageFromBgra(buffer, w, h, stride);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        public static Color GetAverageColor(Bitmap bmp, ref byte[]? buffer)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            if (w <= 0 || h <= 0)
                return Color.FromArgb(0, 0, 0);

            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                int bytes = Math.Abs(stride) * h;

                if (buffer == null || buffer.Length < bytes)
                    buffer = new byte[bytes];

                Marshal.Copy(data.Scan0, buffer, 0, bytes);

                return GetAverageFromBgra(buffer, w, h, stride);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        public static Color Lerp(Color from, Color to, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            int a = (int)(from.A + (to.A - from.A) * t);
            int r = (int)(from.R + (to.R - from.R) * t);
            int g = (int)(from.G + (to.G - from.G) * t);
            int b = (int)(from.B + (to.B - from.B) * t);
            return Color.FromArgb(a, r, g, b);
        }

        public static Color GetAverageFromBgra(byte[] buffer, int width, int height, int stride)
        {
            int count = width * height;
            if (count <= 0)
                return Color.FromArgb(0, 0, 0);

            long sumR = 0, sumG = 0, sumB = 0;
            var span = buffer.AsSpan();

            for (int y = 0; y < height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int idx = row + x * 4;
                    sumB += span[idx];
                    sumG += span[idx + 1];
                    sumR += span[idx + 2];
                }
            }

            return Color.FromArgb((int)(sumR / count), (int)(sumG / count), (int)(sumB / count));
        }
    }
}