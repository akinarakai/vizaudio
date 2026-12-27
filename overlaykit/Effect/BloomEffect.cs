using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace overlaykit.Effect
{
    public sealed class BloomEffect : IPostEffect
    {
        private readonly int _downscale;
        private readonly int _passes;
        private readonly float _intensity;
        private readonly float _gain;
        private readonly int _threshold;

        private Bitmap? _smallBmp;
        private Graphics? _smallGraphics;
        private byte[]? _srcBuf;
        private byte[]? _dstBuf;

        private readonly ImageAttributes _attrs = new();
        private readonly ColorMatrix _colorMatrix = new();

        public BloomEffect(
            int downscale,
            int passes,
            float intensity,
            float gain,
            int threshold)
        {
            _downscale = downscale;
            _passes = passes;
            _intensity = intensity;
            _gain = gain;
            _threshold = threshold;

            _colorMatrix.Matrix00 = _gain;
            _colorMatrix.Matrix11 = _gain;
            _colorMatrix.Matrix22 = _gain;
            _colorMatrix.Matrix33 = _intensity;

            _attrs.SetColorMatrix(_colorMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            _attrs.SetWrapMode(WrapMode.TileFlipXY);
        }

        public void Apply(Bitmap frame, Graphics g, Color bgColor, float dt)
        {
            int smallW = Math.Max(4, frame.Width / _downscale);
            int smallH = Math.Max(4, frame.Height / _downscale);

            EnsureSmallBuffer(smallW, smallH);

            _smallGraphics!.InterpolationMode = InterpolationMode.Bilinear;
            _smallGraphics.DrawImage(frame, 0, 0, smallW, smallH);

            ExtractBrightAndBlur(_smallBmp!, bgColor, _passes, _threshold);

            var oldInterp = g.InterpolationMode;
            var oldOffset = g.PixelOffsetMode;

            g.InterpolationMode = InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            g.DrawImage(
                _smallBmp!,
                new Rectangle(0, 0, frame.Width, frame.Height),
                0, 0, smallW, smallH,
                GraphicsUnit.Pixel,
                _attrs);

            g.InterpolationMode = oldInterp;
            g.PixelOffsetMode = oldOffset;
        }

        private void EnsureSmallBuffer(int w, int h)
        {
            if (_smallBmp != null && _smallBmp.Width == w && _smallBmp.Height == h)
                return;

            _smallGraphics?.Dispose();
            _smallBmp?.Dispose();

            _smallBmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            _smallGraphics = Graphics.FromImage(_smallBmp);
        }

        private void ExtractBrightAndBlur(Bitmap bmp, Color bgColor, int passes, int threshold)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);

            try
            {
                int stride = data.Stride;
                int bytes = Math.Abs(stride) * h;

                if (_srcBuf == null || _srcBuf.Length < bytes)
                {
                    _srcBuf = new byte[bytes];
                    _dstBuf = new byte[bytes];
                }

                var src = _srcBuf;
                var dst = _dstBuf!;
                Marshal.Copy(data.Scan0, src, 0, bytes);

                for (int y = 0; y < h; y++)
                {
                    int row = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = row + x * 4;
                        int diffB = Math.Abs(src[idx] - bgColor.B);
                        int diffG = Math.Abs(src[idx + 1] - bgColor.G);
                        int diffR = Math.Abs(src[idx + 2] - bgColor.R);
                        int diff = Math.Max(diffR, Math.Max(diffG, diffB));

                        if (diff < threshold)
                        {
                            src[idx] = 0;
                            src[idx + 1] = 0;
                            src[idx + 2] = 0;
                            src[idx + 3] = 0;
                        }
                    }
                }

                for (int p = 0; p < passes; p++)
                {
                    for (int y = 0; y < h; y++)
                    {
                        int row = y * stride;
                        for (int x = 0; x < w; x++)
                        {
                            int x0 = Math.Max(0, x - 1) * 4;
                            int x1 = x * 4;
                            int x2 = Math.Min(w - 1, x + 1) * 4;

                            for (int c = 0; c < 4; c++)
                                dst[row + x1 + c] = (byte)((src[row + x0 + c] + src[row + x1 + c] + src[row + x2 + c]) / 3);
                        }
                    }

                    for (int y = 0; y < h; y++)
                    {
                        int r0 = Math.Max(0, y - 1) * stride;
                        int r1 = y * stride;
                        int r2 = Math.Min(h - 1, y + 1) * stride;

                        for (int x = 0; x < w; x++)
                        {
                            int x1 = x * 4;
                            for (int c = 0; c < 4; c++)
                                src[r1 + x1 + c] = (byte)((dst[r0 + x1 + c] + dst[r1 + x1 + c] + dst[r2 + x1 + c]) / 3);
                        }
                    }
                }

                Marshal.Copy(src, 0, data.Scan0, bytes);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        public void Dispose()
        {
            _smallGraphics?.Dispose();
            _smallBmp?.Dispose();
            _attrs.Dispose();
        }
    }
}
