namespace overlaykit.Background
{
    public interface IBackgroundRenderer : IDisposable
    {
        Color Draw(Graphics g, Rectangle rect, Rectangle screen);
    }
}