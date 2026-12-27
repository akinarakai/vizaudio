using vizaudio.Enums;
using vizaudio.Storage;
using vizaudio.Vizualizers;

namespace vizaudio.Factory
{
    public static class VizualizerFactory
    {
        public static IVisualizer Create(VisualizerType type, AppConfig config)
            => type switch
            {
                VisualizerType.Ears => new EarsVisualizer(config),
                VisualizerType.Spectrum => new SpectrumVisualizer(config),
                VisualizerType.Waveform => new WaveformVisualizer(config.Waveform),
                _ => throw new InvalidOperationException(),
            };
    }
}