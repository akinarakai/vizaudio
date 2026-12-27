using overlaykit.Background;
using overlaykit.Effect;
using overlaykit.Extensions;
using overlaykit.UI;
using vizaudio.Enums;
using vizaudio.Factory;
using vizaudio.Storage;

namespace vizaudio.UI
{
    public class DebugForm : BaseOverlayForm
    {
        private readonly Font _font = new("Segoe UI Semibold", 12.5f, FontStyle.Bold);
        private readonly SolidBrush _textBrush = new(Color.Gainsboro);

        private readonly AppSettings _settings;
        private readonly DateTime _startDate;

        private float _fps;
        private double _bgMs;
        private double _vizMs;
        private double _fxMs;
        private double _totalMs;
        private double _maxFrameMs;

        public DebugForm(AppSettings settings, AppConfig config, DateTime startDate) : base(targetFps: 15)
        {
            _settings = settings;
            _startDate = startDate;

            Text = "vizaudio — Debug";
            Location = new Point(20, 20);
            Size = new Size(250, 180);
            Visible = false;
            CanResize = false;

            SyncStyle(settings, config);

            RenderFrame += OnRender;
        }

        public void SyncStyle(AppSettings settings, AppConfig config)
        {
            SetBackground(BackgroundRendererFactory.Create(settings.BackgroundType, config));

            ClearEffects();
            var effects = settings.Effects
                .Where(e => e != PostEffectType.Pixilate)
                .Select(e => PostEffectFactory.Create(e, config))
                .ToArray();

            SetEffects(effects);
        }

        public void RecordFrame(in RenderStats stats)
        {
            _fps = stats.Fps;
            _bgMs = _bgMs * 0.8 + stats.BgMs * 0.2;
            _vizMs = _vizMs * 0.8 + stats.ContentMs * 0.2;
            _fxMs = _fxMs * 0.8 + stats.EffectsMs * 0.2;
            _totalMs = _totalMs * 0.8 + stats.TotalMs * 0.2;

            if (stats.TotalMs > _maxFrameMs)
                _maxFrameMs = stats.TotalMs;
        }

        private void OnRender(RenderContext ctx)
        {
            double ramMb = Environment.WorkingSet / (1024.0 * 1024.0);
            double totalHours = _settings.TotalHours + (DateTime.UtcNow - _startDate).TotalHours;

            string text =
                 $"FPS:     {_fps:F1}\n" +
                 $"BG:      {_bgMs:F2} ms\n" +
                 $"VIZ:     {_vizMs:F2} ms\n" +
                 $"FX:      {_fxMs:F2} ms\n" +
                 $"Frame:   {_totalMs:F2} ms (max {_maxFrameMs:F1})\n" +
                 $"RAM:     {ramMb:F1} MB\n" +
                 $"Time:    {totalHours:F1} h";

            _textBrush.Color = ctx.BackgroundColor.Invert();

            ctx.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            ctx.Graphics.DrawString(text, _font, _textBrush, new PointF(12, 10));

            _maxFrameMs *= 0.9;
        }

        protected override void OnDoubleClick()
        {
            Hide();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _font.Dispose();
                _textBrush.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
