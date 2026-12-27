using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace overlaykit.Effect
{
    public sealed class PixelateEffect : IPostEffect
    {
        private readonly int _pixelSize;
        private Bitmap? _smallBmp;
        private Graphics? _smallGraphics;

        public PixelateEffect(int pixelSize)
        {
            _pixelSize = pixelSize;
        }

        public void Apply(Bitmap frame, Graphics g, Color bgColor, float dt)
        {
            int smallW = Math.Max(4, frame.Width / _pixelSize);
            int smallH = Math.Max(4, frame.Height / _pixelSize);

            EnsureSmallBuffer(smallW, smallH);

            _smallGraphics!.InterpolationMode = InterpolationMode.Bilinear;
            _smallGraphics.DrawImage(frame, 0, 0, smallW, smallH);

            var oldInterp = g.InterpolationMode;
            var oldOffset = g.PixelOffsetMode;

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(_smallBmp!, 0, 0, frame.Width, frame.Height);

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

        public void Dispose()
        {
            _smallGraphics?.Dispose();
            _smallBmp?.Dispose();
        }
    }
}
