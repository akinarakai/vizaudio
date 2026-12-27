namespace overlaykit.Effect
{
    public interface IPostEffect : IDisposable
    {
        void Apply(Bitmap frame, Graphics g, Color bgColor, float dt);
    }
}