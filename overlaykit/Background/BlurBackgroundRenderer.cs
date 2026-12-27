using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using overlaykit.Helpers;
using overlaykit.Timing;

namespace overlaykit.Background
{
    public class BlurBackgroundRenderer : IBackgroundRenderer
    {
        private readonly int _blurDownscale;
        private readonly int _blurPasses;
        private readonly ImageAttributes _wrap;

        private readonly RenderTimer _timer;
        private readonly object _lock = new();

        private Bitmap? _frontBitmap;
        private Bitmap? _backBitmap;
        private Bitmap? _fullSize;
        private byte[]? _pixels;
        private byte[]? _scratch;


        private Rectangle _lastScreen;
        private Color _midColor;

        public BlurBackgroundRenderer(int captureFps, int blurDownscale, int blurPasses, WrapMode wrapMode = WrapMode.TileFlipXY)
        {
            _blurDownscale = blurDownscale;
            _blurPasses = blurPasses;

            _wrap = new ImageAttributes();
            _wrap.SetWrapMode(wrapMode);

            _timer = new RenderTimer(captureFps, Update);
            _timer.Start();
        }

        private void Update()
        {
            Rectangle screen;
            lock (_lock)
            {
                screen = _lastScreen;
            }

            if (screen.Width <= 0 || screen.Height <= 0)
                return;

            try
            {
                ColorHelper.CaptureDownscaled(screen, ref _backBitmap, ref _fullSize, _blurDownscale);
                var avg = BitmapHelper.ApplyBlurAndGetAverage(_backBitmap!, ref _pixels, ref _scratch, _blurPasses);

                lock (_lock)
                {
                    (_frontBitmap, _backBitmap) = (_backBitmap, _frontBitmap);
                    _midColor = avg;
                }
            }
            catch { }
        }

        public Color Draw(Graphics g, Rectangle rect, Rectangle screen)
        {
            Bitmap? bmpToDraw;
            Color mid;

            lock (_lock)
            {
                _lastScreen = screen;
                mid = _midColor;
                bmpToDraw = _frontBitmap;
            }

            if (bmpToDraw == null)
            {
                using var brush = new SolidBrush(mid);
                g.FillRectangle(brush, rect);
                return mid;
            }

            var oldInterp = g.InterpolationMode;
            var oldOffset = g.PixelOffsetMode;

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            g.DrawImage(
                bmpToDraw,
                rect,
                0, 0, bmpToDraw.Width, bmpToDraw.Height,
                GraphicsUnit.Pixel,
                _wrap);

            g.InterpolationMode = oldInterp;
            g.PixelOffsetMode = oldOffset;

            return mid;
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Dispose();

            _frontBitmap?.Dispose();
            _frontBitmap = null;

            _backBitmap?.Dispose();
            _backBitmap = null;

            _fullSize?.Dispose();
            _fullSize = null;

            _pixels = null;
            _scratch = null;

            _wrap.Dispose();
        }
    }
}