using System.Drawing.Drawing2D;
using overlaykit.Extensions;
using vizaudio.Helpers;
using vizaudio.Storage;

namespace vizaudio.Vizualizers
{
    public class EarsVisualizer : IVisualizer
    {
        private readonly AppConfig _cfg;
        private readonly object _sync = new();

        private float _targetLeft;
        private float _targetRight;
        private float _displayLeft;
        private float _displayRight;
        private float _smoothSetting;

        private float _peakLeft;
        private float _peakRight;
        private float _peakHoldLeft;
        private float _peakHoldRight;

        public EarsVisualizer(AppConfig cfg)
        {
            _cfg = cfg;
        }

        public void OnAudio(VizFrame frame, AppSettings settings)
        {
            if (frame.SampleCount == 0) return;

            _smoothSetting = Math.Clamp(settings.Smoothes, 0f, 1f);

            double sumL = 0, sumR = 0;

            for (int i = 0; i < frame.SampleCount; i++)
            {
                var (l, r) = VizHelper.ReadStereoSample(in frame, i);
                sumL += l * l;
                sumR += r * r;
            }

            float nl = VizHelper.ApplyScale(VizHelper.Norm(sumL, frame.SampleCount), settings.Scale);
            float nr = VizHelper.ApplyScale(VizHelper.Norm(sumR, frame.SampleCount), settings.Scale);

            lock (_sync)
            {
                _targetLeft = VizHelper.UpdateTarget(_targetLeft, nl, _smoothSetting);
                _targetRight = VizHelper.UpdateTarget(_targetRight, nr, _smoothSetting);
            }
        }

        public void Draw(Graphics g, Rectangle rect, Color midColor, float dt)
        {
            float left, right, peakL, peakR;
            lock (_sync)
            {
                _displayLeft = VizHelper.Smooth(_displayLeft, _targetLeft, _smoothSetting, dt, _cfg.AttackMaxTau, _cfg.ReleaseMaxTau);
                _displayRight = VizHelper.Smooth(_displayRight, _targetRight, _smoothSetting, dt, _cfg.AttackMaxTau, _cfg.ReleaseMaxTau);

                UpdatePeak(ref _peakLeft, ref _peakHoldLeft, _displayLeft, dt);
                UpdatePeak(ref _peakRight, ref _peakHoldRight, _displayRight, dt);

                left = _displayLeft;
                right = _displayRight;
                peakL = _peakLeft;
                peakR = _peakRight;
            }

            var prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var baseColor = midColor.Invert();
            using var brush = new SolidBrush(baseColor);

            DrawEar(g, rect, left, peakL, baseColor, brush, true);
            DrawEar(g, rect, right, peakR, baseColor, brush, false);

            g.SmoothingMode = prevMode;
        }

        private void UpdatePeak(ref float peak, ref float holdTimer, float currentLevel, float dt)
        {
            if (currentLevel >= peak)
            {
                peak = currentLevel;
                holdTimer = _cfg.Ears.PeakHoldTime;
            }
            else if (holdTimer > 0f)
            {
                holdTimer -= dt;
            }
            else
            {
                peak = Math.Max(currentLevel, peak - _cfg.Ears.PeakFallSpeed * dt);
            }
        }

        private void DrawEar(Graphics g, Rectangle rect, float level, float peak, Color baseColor, SolidBrush brush, bool isLeft)
        {
            float columnGap = Math.Max(6f, rect.Width * 0.08f);
            float width = (rect.Width - columnGap) / 2f;
            float x = isLeft ? rect.Left : rect.Right - width;

            float totalGaps = _cfg.Ears.SegmentGap * (_cfg.Ears.SegmentCount - 1);
            float segHeight = Math.Max(2f, (rect.Height - totalGaps) / _cfg.Ears.SegmentCount);
            float step = segHeight + _cfg.Ears.SegmentGap;

            int activeSegments = (int)Math.Round(level * _cfg.Ears.SegmentCount);
            int peakSegment = (int)Math.Round(peak * _cfg.Ears.SegmentCount) - 1;

            brush.Color = Color.FromArgb(22, baseColor);
            for (int i = 0; i < _cfg.Ears.SegmentCount; i++)
            {
                float y = rect.Bottom - segHeight - (i * step);
                FillRoundedRect(g, brush, x, y, width, segHeight, _cfg.Ears.CornerRadius);
            }

            int baseAlpha = VizHelper.GetAlphaFromLevel(level);
            for (int i = 0; i < activeSegments && i < _cfg.Ears.SegmentCount; i++)
            {
                float ratio = (float)i / _cfg.Ears.SegmentCount;
                int segAlpha = Math.Clamp((int)(baseAlpha * (0.65f + 0.35f * ratio)), 40, 255);
                brush.Color = Color.FromArgb(segAlpha, baseColor);

                float y = rect.Bottom - segHeight - (i * step);
                FillRoundedRect(g, brush, x, y, width, segHeight, _cfg.Ears.CornerRadius);
            }

            if (peak > 0.01f && peakSegment >= 0)
            {
                int clampedPeak = Math.Clamp(peakSegment, 0, _cfg.Ears.SegmentCount - 1);
                if (clampedPeak == activeSegments - 1 && clampedPeak + 1 < _cfg.Ears.SegmentCount)
                {
                    clampedPeak++;
                }

                float peakY = rect.Bottom - segHeight - (clampedPeak * step);
                int peakAlpha = Math.Min(255, VizHelper.GetAlphaFromLevel(peak) + 70);
                
                Color peakColor = BlendWithWhite(baseColor, 0.3f);
                brush.Color = Color.FromArgb(peakAlpha, peakColor);

                FillRoundedRect(g, brush, x, peakY, width, segHeight, _cfg.Ears.CornerRadius);
            }
        }

        private static Color BlendWithWhite(Color color, float amount)
        {
            int r = (int)(color.R + (255 - color.R) * amount);
            int g = (int)(color.G + (255 - color.G) * amount);
            int b = (int)(color.B + (255 - color.B) * amount);
            return Color.FromArgb(color.A, r, g, b);
        }

        private static void FillRoundedRect(Graphics g, Brush brush, float x, float y, float width, float height, float radius)
        {
            float d = Math.Min(radius * 2f, Math.Min(width, height));
            if (d <= 0.5f)
            {
                g.FillRectangle(brush, x, y, width, height);
                return;
            }

            using var path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + width - d, y, d, d, 270, 90);
            path.AddArc(x + width - d, y + height - d, d, d, 0, 90);
            path.AddArc(x, y + height - d, d, d, 90, 90);
            path.CloseFigure();

            g.FillPath(brush, path);
        }

        public void Reset()
        {
            lock (_sync)
            {
                _targetLeft = 0;
                _targetRight = 0;
                _displayLeft = 0;
                _displayRight = 0;
                _peakLeft = 0;
                _peakRight = 0;
                _peakHoldLeft = 0;
                _peakHoldRight = 0;
            }
        }
    }
}
