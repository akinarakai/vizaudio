using System.Text.Json.Serialization;
using overlaykit.Storage;
using vizaudio.Enums;

namespace vizaudio.Storage
{
    public sealed class AppSettings : IClampable
    {
        public bool Visible { get; set; } = true;
        public bool ClickThrough { get; set; } = false;
        public bool HideOnHover { get; set; } = false;
        public int RectX { get; set; } = 5;
        public int RectY { get; set; } = 5;
        public int RectW { get; set; } = 200;
        public int RectH { get; set; } = 200;
        public float Smoothes { get; set; } = 0.5f; // 0..1
        public float Scale { get; set; } = 1.0f;  // 0.2..3.0
        public double TotalHours { get; set; } = 0;
        public VisualizerType VisualizerType { get; set; } = VisualizerType.Spectrum;
        public BackgroundRendererType BackgroundType { get; set; } = BackgroundRendererType.Blur;
        public List<PostEffectType> Effects { get; set; } = new();

        [JsonIgnore]
        public Rectangle Rect
        {
            get => new(RectX, RectY, RectW, RectH);
            set
            {
                RectX = value.X;
                RectY = value.Y;
                RectW = value.Width;
                RectH = value.Height;
            }
        }

        public void Clamp()
        {
            var screen = SystemInformation.VirtualScreen;

            RectW = Math.Clamp(RectW, 60, Math.Max(60, screen.Width));
            RectH = Math.Clamp(RectH, 30, Math.Max(30, screen.Height));
            RectX = Math.Clamp(RectX, screen.Left, Math.Max(screen.Left, screen.Right - RectW));
            RectY = Math.Clamp(RectY, screen.Top, Math.Max(screen.Top, screen.Bottom - RectH));

            Smoothes = Math.Clamp(Smoothes, 0f, 1f);
            Scale = Math.Clamp(Scale, 0.2f, 3.0f);
            TotalHours = Math.Max(0, TotalHours);

            if (!Enum.IsDefined(VisualizerType))
                VisualizerType = VisualizerType.Spectrum;

            if (!Enum.IsDefined(BackgroundType))
                BackgroundType = BackgroundRendererType.Blur;

            Effects ??= new();
            Effects = Effects
                .Where(e => Enum.IsDefined(e) && e.ToString() != "None")
                .Distinct()
                .ToList();
        }

        public const string FileName = "settings.json";
    }
}