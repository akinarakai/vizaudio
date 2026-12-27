using overlaykit.Effect;
using vizaudio.Enums;
using vizaudio.Storage;

namespace vizaudio.Factory
{
    public static class PostEffectFactory
    {
        public static IPostEffect Create(PostEffectType type, AppConfig config) =>
            type switch
            {
                PostEffectType.ChomaticAbberation
                    => new ChromaticAberrationEffect(config.Effects.ChromaticAberration.ShiftPixels),
                PostEffectType.Pixilate
                    => new PixelateEffect(config.Effects.Pixelate.PixelSize),
                PostEffectType.GlassFrame
                    => new GlassFrameEffect(config.Effects.GlassFrame.HighlightAlpha, config.Effects.GlassFrame.ShadowAlpha, config.Effects.GlassFrame.BorderWidth),
                PostEffectType.Bloom
                    => new BloomEffect(config.Effects.BloomBlur.Downscale, config.Effects.BloomBlur.Passes, config.Effects.BloomBlur.Intensity, config.Effects.BloomBlur.Gain, config.Effects.BloomBlur.Threshold),
                _ => throw new InvalidOperationException(),
            };
    }
}