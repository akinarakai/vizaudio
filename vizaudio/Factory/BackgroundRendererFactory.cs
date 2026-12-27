using overlaykit.Background;
using vizaudio.Enums;
using vizaudio.Storage;

namespace vizaudio.Factory
{
    public static class BackgroundRendererFactory
    {
        public static IBackgroundRenderer Create(BackgroundRendererType type, AppConfig config) =>
            type switch
            {
                BackgroundRendererType.None => new NoneBackgroundRenderer(config.Background.DefaultColor),
                BackgroundRendererType.Average => new AverageBackgroundRenderer(config.Background.CaptureFps),
                BackgroundRendererType.Gradient => new GradientBackgroundRenderer(config.Background.CaptureFps, config.Background.DefaultColor),
                BackgroundRendererType.Blur => new BlurBackgroundRenderer(config.Background.CaptureFps, config.Background.BlurDownscale, config.Background.BlurPasses),
                _ => throw new InvalidOperationException()
            };
    }
}