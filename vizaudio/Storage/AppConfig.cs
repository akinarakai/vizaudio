using System.Drawing.Drawing2D;
using System.Text.Json.Serialization;
using overlaykit.Storage;

namespace vizaudio.Storage
{
    public sealed class AppConfig : IClampable
    {
        public int TargetFps { get; set; } = 60;
        public float AttackMaxTau { get; set; } = 0.020f;
        public float ReleaseMaxTau { get; set; } = 0.3f;

        public BackgroundConfig Background { get; set; } = new();
        public EffectsConfig Effects { get; set; } = new();
        public SpectrumConfig Spectrum { get; set; } = new();
        public WaveformConfig Waveform { get; set; } = new();
        public EarsConfig Ears { get; set; } = new();

        public const string FileName = "config.json";

        public void Clamp()
        {
            TargetFps = Math.Clamp(TargetFps, 15, 240);
            AttackMaxTau = Math.Clamp(AttackMaxTau, 0.001f, 0.5f);
            ReleaseMaxTau = Math.Clamp(ReleaseMaxTau, 0.005f, 2.0f);

            Background ??= new();
            Background.Clamp();

            Effects ??= new();
            Effects.Clamp();

            Spectrum ??= new();
            Spectrum.Clamp();

            Waveform ??= new();
            Waveform.Clamp();

            Ears ??= new();
            Ears.Clamp();
        }
    }

    public sealed class EffectsConfig : IClampable
    {
        public BloomBlurConfig BloomBlur { get; set; } = new();
        public ChromaticAberrationConfig ChromaticAberration { get; set; } = new();
        public GlassFrameConfig GlassFrame { get; set; } = new();
        public PixelateConfig Pixelate { get; set; } = new();

        public void Clamp()
        {
            BloomBlur ??= new();
            BloomBlur.Clamp();

            ChromaticAberration ??= new();
            ChromaticAberration.Clamp();

            GlassFrame ??= new();
            GlassFrame.Clamp();

            Pixelate ??= new();
            Pixelate.Clamp();
        }
    }

    public sealed class BloomBlurConfig : IClampable
    {
        public int Downscale { get; set; } = 4;
        public int Passes { get; set; } = 2;
        public float Intensity { get; set; } = 0.55f;
        public float Gain { get; set; } = 1.35f;
        public int Threshold { get; set; } = 55;

        public void Clamp()
        {
            Downscale = Math.Clamp(Downscale, 2, 16);
            Passes = Math.Clamp(Passes, 1, 6);
            Intensity = Math.Clamp(Intensity, 0.05f, 1.0f);
            Gain = Math.Clamp(Gain, 1.0f, 4.0f);
            Threshold = Math.Clamp(Threshold, 0, 200);
        }
    }

    public sealed class ChromaticAberrationConfig : IClampable
    {
        public int ShiftPixels { get; set; } = 3;

        public void Clamp()
        {
            ShiftPixels = Math.Clamp(ShiftPixels, 1, 24);
        }
    }

    public sealed class GlassFrameConfig : IClampable
    {
        public int HighlightAlpha { get; set; } = 95;
        public int ShadowAlpha { get; set; } = 80;
        public float BorderWidth { get; set; } = 1.5f;

        public void Clamp()
        {
            HighlightAlpha = Math.Clamp(HighlightAlpha, 0, 255);
            ShadowAlpha = Math.Clamp(ShadowAlpha, 0, 255);
            BorderWidth = Math.Clamp(BorderWidth, 1f, 4f);
        }
    }

    public sealed class PixelateConfig : IClampable
    {
        public int PixelSize { get; set; } = 4;

        public void Clamp()
        {
            PixelSize = Math.Clamp(PixelSize, 2, 32);
        }
    }

    public sealed class BackgroundConfig : IClampable
    {
        public int CaptureFps { get; set; } = 30;
        public int BlurDownscale { get; set; } = 8;
        public int BlurPasses { get; set; } = 3;
        public int DefaultColorR { get; set; } = 12;
        public int DefaultColorG { get; set; } = 12;
        public int DefaultColorB { get; set; } = 12;

        [JsonIgnore]
        public Color DefaultColor
        {
            get => Color.FromArgb(DefaultColorR, DefaultColorG, DefaultColorB);
            set
            {
                DefaultColorR = value.R;
                DefaultColorG = value.G;
                DefaultColorB = value.B;
            }
        }

        public void Clamp()
        {
            CaptureFps = Math.Clamp(CaptureFps, 1, 120);
            BlurDownscale = Math.Clamp(BlurDownscale, 2, 32);
            BlurPasses = Math.Clamp(BlurPasses, 1, 10);

            DefaultColorR = Math.Clamp(DefaultColorR, 0, 255);
            DefaultColorG = Math.Clamp(DefaultColorG, 0, 255);
            DefaultColorB = Math.Clamp(DefaultColorB, 0, 255);
        }
    }

    public sealed class SpectrumConfig : IClampable
    {
        public int Bands { get; set; } = 64;
        public float MinHz { get; set; } = 60f;
        public float MaxHz { get; set; } = 16000f;
        public float BarGapRatio { get; set; } = 0.15f;

        public void Clamp()
        {
            Bands = Math.Clamp(Bands, 8, 256);
            MinHz = Math.Clamp(MinHz, 20f, 500f);
            MaxHz = Math.Clamp(MaxHz, MinHz + 100f, 22000f);
            BarGapRatio = Math.Clamp(BarGapRatio, 0f, 0.15f);
        }
    }

    public sealed class WaveformConfig : IClampable
    {
        public int Points { get; set; } = 256;
        public float WindowSeconds { get; set; } = 0.03f;
        public float Thickness { get; set; } = 2.5f;
        public float MaxTau { get; set; } = 0.045f;
        public float CurveSmoothing { get; set; } = 0.1f;
        public bool ZeroCrossingTrigger { get; set; } = true;

        public void Clamp()
        {
            Points = Math.Clamp(Points, 32, 512);
            WindowSeconds = Math.Clamp(WindowSeconds, 0.005f, 0.2f);
            Thickness = Math.Clamp(Thickness, 1.0f, 12.0f);
            MaxTau = Math.Clamp(MaxTau, 0.001f, 0.3f);
            CurveSmoothing = Math.Clamp(CurveSmoothing, 0.0f, 1.0f);
        }
    }

    public sealed class EarsConfig : IClampable
    {
        public float PeakHoldTime { get; set; } = 0.35f;
        public float PeakFallSpeed { get; set; } = 0.95f;
        public int SegmentCount { get; set; } = 48;
        public float SegmentGap { get; set; } = 2.5f;
        public float CornerRadius { get; set; } = 3f;

        public void Clamp()
        {
            PeakHoldTime = Math.Clamp(PeakHoldTime, 0f, 5f);
            PeakFallSpeed = Math.Clamp(PeakFallSpeed, 0.05f, 10f);
            SegmentCount = Math.Clamp(SegmentCount, 4, 256);
            SegmentGap = Math.Clamp(SegmentGap, 0f, 20f);
            CornerRadius = Math.Clamp(CornerRadius, 0f, 25f);
        }
    }
}