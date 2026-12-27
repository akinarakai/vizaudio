using System.Numerics;
using MathNet.Numerics.IntegralTransforms;
using overlaykit.Extensions;
using vizaudio.Helpers;
using vizaudio.Storage;

namespace vizaudio.Vizualizers
{
    public class SpectrumVisualizer : IVisualizer
    {
        private const int FftSize = 4096;
        private readonly AppConfig _config;
        private readonly SpectrumConfig _cfg;

        private readonly float[] _samples = new float[FftSize];
        private readonly Complex[] _fft = new Complex[FftSize];
        private readonly float[] _target;
        private readonly float[] _display;
        private readonly float[] _render;
        private readonly object _sync = new();

        private float _smoothSetting;
        private int _write;

        public SpectrumVisualizer(AppConfig config)
        {
            _config = config;
            _cfg = config.Spectrum;

            _target = new float[_cfg.Bands];
            _display = new float[_cfg.Bands];
            _render = new float[_cfg.Bands];
        }

        public void OnAudio(VizFrame frame, AppSettings settings)
        {
            if (frame.SampleCount == 0) return;

            _smoothSetting = Math.Clamp(settings.Smoothes, 0f, 1f);

            for (int i = 0; i < frame.SampleCount; i++)
            {
                _samples[_write] = VizHelper.ReadMonoSample(in frame, i);
                _write = (_write + 1) % FftSize;
            }

            ComputeSpectrum(frame.Format.SampleRate, settings.Scale);
        }

        private void ComputeSpectrum(int sampleRate, float scale)
        {
            for (int i = 0; i < FftSize; i++)
            {
                double w = 0.5 * (1 - Math.Cos(2 * Math.PI * i / (FftSize - 1)));
                _fft[i] = new Complex(_samples[(_write + i) % FftSize] * w, 0);
            }

            Fourier.Forward(_fft, FourierOptions.Matlab);

            int bands = _cfg.Bands;
            int bins = FftSize / 2;
            double binHz = sampleRate / (double)FftSize;
            double logMin = Math.Log10(_cfg.MinHz);
            double logMax = Math.Log10(Math.Min(_cfg.MaxHz, sampleRate / 2.0));
            double step = (logMax - logMin) / bands;

            lock (_sync)
            {
                for (int b = 0; b < bands; b++)
                {
                    double f0 = Math.Pow(10, logMin + step * b) / binHz;
                    double f1 = Math.Pow(10, logMin + step * (b + 1)) / binHz;

                    double max;
                    if (f1 - f0 < 1.0)
                    {
                        double center = Math.Clamp((f0 + f1) * 0.5, 1, bins - 2);
                        int k0 = (int)center;
                        double frac = center - k0;
                        max = _fft[k0].Magnitude * (1.0 - frac) + _fft[k0 + 1].Magnitude * frac;
                    }
                    else
                    {
                        int start = Math.Clamp((int)f0, 1, bins - 1);
                        int end = Math.Clamp((int)f1, start + 1, bins);
                        max = 0;
                        for (int k = start; k < end; k++)
                            max = Math.Max(max, _fft[k].Magnitude);
                    }

                    float db = (float)(20 * Math.Log10(max / (FftSize * 0.25) + 1e-7));
                    float raw = Math.Max(0f, (db + 65f) / 65f + (b / (float)bands) * 0.15f);
                    float val = VizHelper.ApplyScale(raw, scale);

                    _target[b] = VizHelper.UpdateTarget(_target[b], val, _smoothSetting);
                }
            }
        }

        public void Draw(Graphics g, Rectangle rect, Color midColor, float dt)
        {
            int bands = _cfg.Bands;

            lock (_sync)
            {
                for (int b = 0; b < bands; b++)
                    _display[b] = VizHelper.Smooth(
                        _display[b],
                        _target[b],
                        _smoothSetting,
                        dt,
                        _config.AttackMaxTau,
                        _config.ReleaseMaxTau);
            }

            _render[0] = _display[0];
            _render[bands - 1] = _display[bands - 1];
            for (int b = 1; b < bands - 1; b++)
                _render[b] = _display[b - 1] * 0.15f + _display[b] * 0.70f + _display[b + 1] * 0.15f;

            Color baseColor = midColor.Invert();
            using var brush = new SolidBrush(baseColor);

            float barW = rect.Width / (float)bands;
            float gap = Math.Max(1f, barW * _cfg.BarGapRatio);

            for (int i = 0; i < bands; i++)
            {
                float level = Math.Clamp(_render[i], 0f, 1f);

                int alpha = VizHelper.GetAlphaFromLevel(level);
                brush.Color = Color.FromArgb(alpha, baseColor);

                float h = Math.Max(2f, level * rect.Height);
                float x = rect.Left + i * barW + gap * 0.5f;
                g.FillRectangle(brush, x, rect.Bottom - h, Math.Max(1f, barW - gap), h);
            }
        }

        public void Reset()
        {
            lock (_sync)
            {
                Array.Clear(_samples);
                Array.Clear(_fft);
                Array.Clear(_target);
                Array.Clear(_display);
                Array.Clear(_render);
                _write = 0;
            }
        }
    }
}