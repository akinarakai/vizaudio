using NAudio.Wave;
using vizaudio.Vizualizers;

namespace vizaudio.Helpers
{
    public static class VizHelper
    {
        public static int GetAlphaFromLevel(float level)
        {
            int value = (int)(10 + level * 255);
            return Math.Clamp(value, 1, 255);
        }

        public static float UpdateTarget(float currentTarget, float newValue, float smooth)
        {
            smooth = Math.Clamp(smooth, 0f, 1f);
            if (smooth <= 0.001f || newValue >= currentTarget)
                return newValue;

            float hold = 0.5f + smooth * 0.4f;
            return currentTarget * hold + newValue * (1f - hold);
        }

        public static float Smooth(float current, float target, float smooth, float dt, float attackMaxTau = 0.025f, float releaseMaxTau = 0.300f)
        {
            smooth = Math.Clamp(smooth, 0f, 1f);
            if (smooth <= 0.001f)
                return target;

            float tau = target > current
                ? smooth * attackMaxTau
                : smooth * releaseMaxTau;

            float lerp = 1f - MathF.Exp(-dt / tau);
            return current + (target - current) * lerp;
        }

        public static float SmoothSymmetric(
            float current,
            float target,
            float smooth,
            float dt,
            float maxTau = 0.080f)
        {
            return Smooth(current, target, smooth, dt, maxTau, maxTau);
        }

        public static float ApplyScale(float value, float scale, float min = 0f, float max = 1f)
        {
            float safeScale = scale > 0f ? scale : 1f;
            return Math.Clamp(value * safeScale, min, max);
        }

        public static float Norm(double sum, int n)
        {
            float rms = (float)Math.Sqrt(sum / n);
            return Math.Clamp((float)(20 * Math.Log10(rms + 1e-6) + 60) / 60f, 0f, 1f);
        }

        public static float ReadMonoSample(in VizFrame frame, int sampleIndex)
        {
            int o = sampleIndex * frame.Channels * frame.BytesPerSample;
            float l = ReadSample(frame.Buffer, o, frame.Format, frame.BytesPerSample);
            if (frame.Channels < 2)
                return l;

            float r = ReadSample(frame.Buffer, o + frame.BytesPerSample, frame.Format, frame.BytesPerSample);
            return (l + r) * 0.5f;
        }

        public static (float Left, float Right) ReadStereoSample(in VizFrame frame, int sampleIndex)
        {
            int o = sampleIndex * frame.Channels * frame.BytesPerSample;
            float l = ReadSample(frame.Buffer, o, frame.Format, frame.BytesPerSample);
            float r = frame.Channels >= 2
                ? ReadSample(frame.Buffer, o + frame.BytesPerSample, frame.Format, frame.BytesPerSample)
                : l;

            return (l, r);
        }

        public static float ReadSample(ReadOnlySpan<byte> b, int o, WaveFormat f, int bps) =>
            f.Encoding == WaveFormatEncoding.IeeeFloat && bps == 4
                ? BitConverter.ToSingle(b.Slice(o, 4))
                : BitConverter.ToInt16(b.Slice(o, 2)) / 32768f;
    }
}