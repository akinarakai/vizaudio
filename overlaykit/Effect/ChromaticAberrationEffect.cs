using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace overlaykit.Effect
{
    public sealed class ChromaticAberrationEffect : IPostEffect
    {
        private readonly int _shiftPixels;
        private byte[]? _srcBuf;
        private byte[]? _dstBuf;

        public ChromaticAberrationEffect(int shiftPixels)
        {
            _shiftPixels = shiftPixels;
        }

        public void Apply(Bitmap frame, Graphics g, Color bgColor, float dt)
        {
            int w = frame.Width;
            int h = frame.Height;
            int shift = Math.Min(_shiftPixels, w / 4);
            if (shift <= 0) return;

            var data = frame.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);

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
                Buffer.BlockCopy(src, 0, dst, 0, bytes);

                for (int y = 0; y < h; y++)
                {
                    int row = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = row + x * 4;
                        int leftIdx = row + Math.Max(0, x - shift) * 4;
                        int rightIdx = row + Math.Min(w - 1, x + shift) * 4;

                        // В формате BGRA: [0] = Blue (сдвиг вправо), [1] = Green (на месте), [2] = Red (сдвиг влево)
                        dst[idx] = src[rightIdx];
                        dst[idx + 2] = src[leftIdx + 2];
                    }
                }

                Marshal.Copy(dst, 0, data.Scan0, bytes);
            }
            finally
            {
                frame.UnlockBits(data);
            }
        }

        public void Dispose()
        {
            _srcBuf = null;
            _dstBuf = null;
        }
    }
}