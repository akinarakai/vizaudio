using NAudio.Wave;
using vizaudio.Storage;

namespace vizaudio.Vizualizers
{
    public readonly ref struct VizFrame
    {
        public readonly ReadOnlySpan<byte> Buffer;
        public readonly WaveFormat Format;
        public readonly int Channels;
        public readonly int BytesPerSample;
        public readonly int SampleCount;

        public VizFrame(ReadOnlySpan<byte> buffer, WaveFormat format)
        {
            Buffer = buffer;
            Format = format;
            Channels = format.Channels;
            BytesPerSample = format.BitsPerSample / 8;
            SampleCount = buffer.Length / (BytesPerSample * Channels);
        }
    }

    public interface IVisualizer
    {
        void OnAudio(VizFrame frame, AppSettings settings);
        void Draw(Graphics g, Rectangle rect, Color midColor, float dt);
        void Reset();
    }
}