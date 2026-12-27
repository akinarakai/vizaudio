namespace overlaykit.Extensions
{
    public static class ColorExtensions
    {
        public static Color Invert(this Color c, float darkeningFactor = 0.50f)
        {
            var lumen = c.GetLumen();

            if (lumen < 0.45)
            {
                return Color.FromArgb(c.A, 255 - c.R, 255 - c.G, 255 - c.B);
            }

            int r = (int)((255 - c.R) * darkeningFactor);
            int g = (int)((255 - c.G) * darkeningFactor);
            int b = (int)((255 - c.B) * darkeningFactor);

            return Color.FromArgb(c.A, r, g, b);
        }

        public static double GetLumen(this Color c)
        {
            return (0.2126f * c.R + 0.7152f * c.G + 0.0722 * c.B) / 255.0f;
        }
    }
}