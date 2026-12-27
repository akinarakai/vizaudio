namespace overlaykit.Background
{
    public class NoneBackgroundRenderer : IBackgroundRenderer
    {
        private readonly Color _bg;

        public NoneBackgroundRenderer(Color bg)
        {
            _bg = bg;
        }

        public Color Draw(Graphics g, Rectangle rect, Rectangle screen)
        {
            return _bg;
        }

        public void Dispose() { }
    }
}