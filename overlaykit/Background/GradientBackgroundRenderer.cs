using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using overlaykit.Timing;

namespace overlaykit.Background
{
    public class GradientBackgroundRenderer : IBackgroundRenderer
    {
        private readonly record struct Colors(Color Tl, Color Bl, Color Tr, Color Br)
        {
            public Color Mid() => Color.FromArgb(
                (Tl.R + Bl.R + Tr.R + Br.R) / 4,
                (Tl.G + Bl.G + Tr.G + Br.G) / 4,
                (Tl.B + Bl.B + Tr.B + Br.B) / 4);
        }

        private const int GradientCacheSize = 64;

        private readonly RenderTimer _timer;
        private readonly Color _defColor;
        private readonly object _lock = new();

        private Bitmap? _pixelProbe;
        private Bitmap? _gradientCache;
        private Colors _cachedColors;
        private bool _hasCache;

        private Rectangle _lastScreen;
        private Colors _lastColors;
        private Color _midColor;

        public GradientBackgroundRenderer(int captureFps, Color defColor)
        {
            _lastColors = new Colors(defColor, defColor, defColor, defColor);
            _midColor = defColor;
            _defColor = defColor;

            _timer = new RenderTimer(captureFps, UpdateColors);
            _timer.Start();
        }

        private void UpdateColors()
        {
            Rectangle screen;
            lock (_lock)
            {
                screen = _lastScreen;
            }

            if (screen.Width <= 0 || screen.Height <= 0)
                return;

            var colors = GetCornerColors(screen, _defColor);
            var mid = colors.Mid();

            lock (_lock)
            {
                _lastColors = colors;
                _midColor = mid;
            }
        }

        public Color Draw(Graphics g, Rectangle rect, Rectangle screen)
        {
            Colors colors;
            Color mid;

            lock (_lock)
            {
                _lastScreen = screen;
                colors = _lastColors;
                mid = _midColor;
            }

            if (rect.Width <= 0 || rect.Height <= 0)
                return mid;

            if (!_hasCache || _gradientCache == null || _cachedColors != colors)
            {
                _gradientCache ??= new Bitmap(GradientCacheSize, GradientCacheSize, PixelFormat.Format32bppPArgb);

                PointF[] points =
                {
                    new PointF(0, 0),
                    new PointF(GradientCacheSize, 0),
                    new PointF(GradientCacheSize, GradientCacheSize),
                    new PointF(0, GradientCacheSize)
                };

                using var brush = new PathGradientBrush(points)
                {
                    SurroundColors = new[] { colors.Tl, colors.Tr, colors.Br, colors.Bl },
                    CenterColor = mid
                };

                using var cg = Graphics.FromImage(_gradientCache);
                cg.CompositingMode = CompositingMode.SourceCopy;
                cg.FillRectangle(brush, 0, 0, GradientCacheSize, GradientCacheSize);

                _cachedColors = colors;
                _hasCache = true;
            }

            var oldInterp = g.InterpolationMode;
            var oldOffset = g.PixelOffsetMode;

            g.InterpolationMode = InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            g.DrawImage(_gradientCache, rect);

            g.InterpolationMode = oldInterp;
            g.PixelOffsetMode = oldOffset;

            return mid;
        }

        private Colors GetCornerColors(Rectangle windowBounds, Color fallback)
        {
            const int offset = 2;

            var virtualScreen = SystemInformation.VirtualScreen;
            var captureRect = Rectangle.Intersect(
                new Rectangle(
                    windowBounds.X - offset,
                    windowBounds.Y - offset,
                    windowBounds.Width + offset * 2,
                    windowBounds.Height + offset * 2),
                virtualScreen);

            if (captureRect.Width < 1 || captureRect.Height < 1)
                return new Colors(fallback, fallback, fallback, fallback);

            try
            {
                _pixelProbe ??= new Bitmap(1, 1, PixelFormat.Format32bppArgb);
                using var g = Graphics.FromImage(_pixelProbe);

                int left = captureRect.Left;
                int top = captureRect.Top;
                int right = captureRect.Right - 1;
                int bottom = captureRect.Bottom - 1;

                Color Sample(int x, int y)
                {
                    g.CopyFromScreen(x, y, 0, 0, new Size(1, 1));
                    return _pixelProbe.GetPixel(0, 0);
                }

                return new Colors(
                    Tl: Sample(left, top),
                    Bl: Sample(left, bottom),
                    Tr: Sample(right, top),
                    Br: Sample(right, bottom)
                );
            }
            catch
            {
                return new Colors(fallback, fallback, fallback, fallback);
            }
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Dispose();

            _pixelProbe?.Dispose();
            _pixelProbe = null;

            _gradientCache?.Dispose();
            _gradientCache = null;
        }
    }
}
