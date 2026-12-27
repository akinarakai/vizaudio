using System.Drawing.Drawing2D;
using overlaykit.Extensions;
using vizaudio.Helpers;
using vizaudio.Storage;

namespace vizaudio.Vizualizers
{
    public class WaveformVisualizer : IVisualizer
    {
        private readonly WaveformConfig _cfg;

        private readonly float[] _ringBuffer;
        private readonly float[] _displayWave;
        private readonly PointF[] _points;
        private readonly object _sync = new();

        private readonly Pen _wavePen;
        private int _writePos;
        private float _smoothSetting;
        private int _sampleRate = 48000;
        private float _timeSinceAudio;

        public WaveformVisualizer(WaveformConfig cfg)
        {
            _cfg = cfg;
            _cfg.Clamp();

            int count = _cfg.Points;
            int bufferSize = Math.Max(count * 32, 32768);
            _ringBuffer = new float[bufferSize];
            _displayWave = new float[count];
            _points = new PointF[count];

            _wavePen = new Pen(Color.White, _cfg.Thickness)
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
        }

        public void OnAudio(VizFrame frame, AppSettings settings)
        {
            if (frame.SampleCount == 0) return;

            _smoothSetting = Math.Clamp(settings.Smoothes, 0f, 1f);
            if (frame.Format.SampleRate > 0)
                _sampleRate = frame.Format.SampleRate;

            lock (_sync)
            {
                _timeSinceAudio = 0f;
                int len = _ringBuffer.Length;

                for (int i = 0; i < frame.SampleCount; i++)
                {
                    float s = VizHelper.ReadMonoSample(in frame, i);
                    float scaled = VizHelper.ApplyScale(s * 1.35f, settings.Scale, -1f, 1f);
                    if (!float.IsFinite(scaled)) scaled = 0f;

                    _ringBuffer[_writePos] = scaled;
                    _writePos++;
                    if (_writePos >= len) _writePos = 0;
                }
            }
        }

        public void Draw(Graphics g, Rectangle rect, Color midColor, float dt)
        {
            int count = _points.Length;
            if (count < 2 || rect.Width <= 0 || rect.Height <= 0) return;

            float safeDt = Math.Clamp(dt, 0.0001f, 0.1f);
            float centerY = rect.Top + rect.Height * 0.5f;
            float maxAmp = rect.Height * 0.44f;
            float stepX = rect.Width / (float)(count - 1);

            int bufLen = _ringBuffer.Length;
            float maxStride = Math.Max(1f, (bufLen * 0.45f) / count);
            float exactStride = Math.Clamp((_sampleRate * _cfg.WindowSeconds) / (count - 1), 1f, maxStride);
            int neededSamples = (int)Math.Ceiling(count * exactStride);
            int intStride = Math.Max(1, (int)Math.Round(exactStride));

            float tau = _smoothSetting * _cfg.MaxTau;
            float alpha = tau <= 0.0005f ? 1f : 1f - MathF.Exp(-safeDt / tau);
            float spatialWeight = _cfg.CurveSmoothing * 0.25f;

            lock (_sync)
            {
                _timeSinceAudio += safeDt;
                bool isSilent = _timeSinceAudio > 0.08f;

                int startOffset = neededSamples;

                if (!isSilent && _cfg.ZeroCrossingTrigger)
                {
                    int searchWindow = Math.Clamp(neededSamples, 2, bufLen - neededSamples - 1);
                    int baseIdx = WrapIndex(_writePos - neededSamples - searchWindow, bufLen);

                    for (int i = 1; i < searchWindow; i++)
                    {
                        float prev = _ringBuffer[WrapIndex(baseIdx + i - 1, bufLen)];
                        float curr = _ringBuffer[WrapIndex(baseIdx + i, bufLen)];
                        if (prev <= 0f && curr > 0f)
                        {
                            startOffset = neededSamples + (searchWindow - i);
                            break;
                        }
                    }
                }

                int readStart = WrapIndex(_writePos - startOffset, bufLen);

                for (int i = 0; i < count; i++)
                {
                    float target = 0f;

                    if (!isSilent)
                    {
                        int idx = WrapIndex(readStart + (int)(i * exactStride), bufLen);
                        target = _ringBuffer[idx];

                        if (spatialWeight > 0f && i > 0 && i < count - 1)
                        {
                            float prevS = _ringBuffer[WrapIndex(idx - intStride, bufLen)];
                            float nextS = _ringBuffer[WrapIndex(idx + intStride, bufLen)];
                            target = target * (1f - 2f * spatialWeight) + (prevS + nextS) * spatialWeight;
                        }
                    }

                    _displayWave[i] += (target - _displayWave[i]) * alpha;
                    if (!float.IsFinite(_displayWave[i])) _displayWave[i] = 0f;

                    float x = rect.Left + i * stepX;
                    float y = centerY - _displayWave[i] * maxAmp;
                    _points[i] = new PointF(x, y);
                }
            }

            var oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            _wavePen.Width = _cfg.Thickness;
            _wavePen.Color = Color.FromArgb(245, midColor.Invert());

            g.DrawLines(_wavePen, _points);

            g.SmoothingMode = oldMode;
        }

        private static int WrapIndex(int index, int length)
        {
            int mod = index % length;
            return mod < 0 ? mod + length : mod;
        }

        public void Reset()
        {
            lock (_sync)
            {
                Array.Clear(_ringBuffer);
                Array.Clear(_displayWave);
                Array.Clear(_points);
                _writePos = 0;
                _timeSinceAudio = 0f;
            }
        }
    }
}
