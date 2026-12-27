using System.Drawing.Drawing2D;

namespace overlaykit.Effect
{
    public sealed class GlassFrameEffect : IPostEffect
    {
        private readonly int _highlightAlpha;
        private readonly int _shadowAlpha;
        private readonly float _borderWidth;
        public GlassFrameEffect(
            int highlightAlpha,
            int shadowAlpha,
            float borderWidth)
        {
            _highlightAlpha = highlightAlpha;
            _shadowAlpha = shadowAlpha;
            _borderWidth = borderWidth;
        }

        public void Apply(Bitmap frame, Graphics g, Color bgColor, float dt)
        {
            int w = frame.Width;
            int h = frame.Height;
            if (w <= 4 || h <= 4) return;

            var oldSmooth = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_shadowAlpha > 0)
            {
                using var shadowBrush = new LinearGradientBrush(
                    new Point(0, 0),
                    new Point(0, h),
                    Color.FromArgb(0, 0, 0, 0),
                    Color.FromArgb(_shadowAlpha / 2, 0, 0, 0));

                g.FillRectangle(shadowBrush, 0, 0, w, h);
            }

            float inset = _borderWidth * 0.5f;
            var borderRect = new RectangleF(inset, inset, w - _borderWidth, h - _borderWidth);

            using (var rimBrush = new LinearGradientBrush(
                new PointF(0, 0),
                new PointF(w, h),
                Color.FromArgb(_highlightAlpha, 255, 255, 255),
                Color.FromArgb(_shadowAlpha, 0, 0, 0)))
            {
                rimBrush.InterpolationColors = new ColorBlend
                {
                    Colors = new[]
                    {
                        Color.FromArgb(_highlightAlpha, 255, 255, 255),
                        Color.FromArgb(15, 255, 255, 255),
                        Color.FromArgb(_shadowAlpha, 0, 0, 0)
                    },
                    Positions = new[] { 0.0f, 0.45f, 1.0f }
                };

                using var rimPen = new Pen(rimBrush, _borderWidth);
                g.DrawRectangle(rimPen, borderRect.X, borderRect.Y, borderRect.Width, borderRect.Height);
            }

            if (_highlightAlpha > 20)
            {
                using var topGlint = new LinearGradientBrush(
                    new Point(0, 0),
                    new Point(w, 0),
                    Color.FromArgb(0, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255));

                topGlint.InterpolationColors = new ColorBlend
                {
                    Colors = new[]
                    {
                        Color.FromArgb(10, 255, 255, 255),
                        Color.FromArgb(Math.Min(255, _highlightAlpha + 40), 255, 255, 255),
                        Color.FromArgb(10, 255, 255, 255)
                    },
                    Positions = new[] { 0.0f, 0.5f, 1.0f }
                };

                using var glintPen = new Pen(topGlint, 1f);
                g.DrawLine(glintPen, 1, 1, w - 2, 1);
            }

            g.SmoothingMode = oldSmooth;
        }

        public void Dispose() { }
    }
}
