using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using overlaykit.Helpers;
using overlaykit.Timing;

namespace overlaykit.Background
{
    public class AverageBackgroundRenderer : IBackgroundRenderer
    {
        private readonly int _downscale;
        private readonly float _smoothing;

        private readonly RenderTimer _timer;
        private readonly object _lock = new();
        private readonly object _workLock = new();
        private readonly SolidBrush _brush;

        private Bitmap? _smallBitmap;
        private Bitmap? _fullSize;
        private byte[]? _pixels;

        private Rectangle _lastScreen;
        private Color _currentColor = Color.FromArgb(12, 12, 14);
        private bool _hasSample;

        public AverageBackgroundRenderer(int captureFps = 15, int downscale = 16, float smoothing = 0.25f)
        {
            _downscale = downscale;
            _smoothing = smoothing;
            _brush = new SolidBrush(_currentColor);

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

            lock (_workLock)
            {
                try
                {
                    ColorHelper.CaptureDownscaled(screen, ref _smallBitmap, ref _fullSize, _downscale);
                    var target = ColorHelper.GetAverageColor(_smallBitmap!, ref _pixels);

                    lock (_lock)
                    {
                        if (!_hasSample || _smoothing >= 1.0f)
                        {
                            _currentColor = target;
                            _hasSample = true;
                        }
                        else
                        {
                            _currentColor = ColorHelper.Lerp(_currentColor, target, _smoothing);
                        }
                    }
                }
                catch { }
            }
        }

        public Color Draw(Graphics g, Rectangle rect, Rectangle screen)
        {
            Color color;
            lock (_lock)
            {
                _lastScreen = screen;
                color = _currentColor;
            }

            if (_brush.Color != color)
                _brush.Color = color;

            g.FillRectangle(_brush, rect);

            return color;
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Dispose();

            _smallBitmap?.Dispose();
            _smallBitmap = null;

            _fullSize?.Dispose();
            _fullSize = null;

            _pixels = null;

            _brush.Dispose();
        }
    }
}