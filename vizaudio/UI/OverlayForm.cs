using NAudio.CoreAudioApi;
using NAudio.Wave;
using overlaykit.Helpers;
using overlaykit.Storage;
using overlaykit.UI;
using vizaudio.Enums;
using vizaudio.Factory;
using vizaudio.Storage;
using vizaudio.Vizualizers;

namespace vizaudio.UI
{
    public class OverlayForm : BaseOverlayForm
    {
        // PARAMETERS
        private AppSettings _settings;
        private readonly AppConfig _config;
        private DateTime _startDate;

#pragma warning disable CS0618
        private WasapiLoopbackCapture? _capture;
#pragma warning restore CS0618

        private NotifyIcon _trayIcon = null!;
        private IVisualizer _visualizer = null!;

        private DebugForm _debugForm;

        public bool IsRestarting { get; private set; } = false;

        public OverlayForm(AppSettings settings, AppConfig config) : base(config.TargetFps)
        {
            _settings = settings;
            _config = config;

            Text = "vizaudio";
            Bounds = _settings.Rect;
            IsOverlayVisible = _settings.Visible;

            _debugForm = new DebugForm(_settings, _config);

            RenderFrame += OnRender;
            FrameStats += stats =>
            {
                _debugForm.RecordFrame(stats);
            };

            _startDate = DateTime.UtcNow;

            _visualizer = VizualizerFactory.Create(_settings.VisualizerType, _config);
            SetBackground(BackgroundRendererFactory.Create(_settings.BackgroundType, _config));
            ApplyEffects(_settings.Effects);
        }

        private void OnRender(RenderContext ctx)
        {
            _visualizer.Draw(ctx.Graphics, ctx.Rect, ctx.BackgroundColor, ctx.DeltaTime);
        }

        protected override void OnDoubleClick()
        {
            if (!IsOverlayVisible) return;
            _visibleMenuItem.PerformClick();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            CreateTrayMenu();
            StartAudioCapture();

            RequestRender();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);

            _settings.Rect = Bounds;
            _settings.TotalHours += (DateTime.UtcNow - _startDate).TotalHours;

            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _capture?.StopRecording();
            _capture?.Dispose();

            _debugForm.Close();
            _debugForm.Dispose();
        }

        // AUDIO CAPTURE
        private void StartAudioCapture()
        {
            try
            {
#pragma warning disable CS0618
                _capture = new WasapiLoopbackCapture
                {
                    ShareMode = AudioClientShareMode.Shared
                };
#pragma warning restore CS0618
                _capture.DataAvailable += OnAudioDataAvailable;
                _capture.StartRecording();
            }
            catch
            {
                _capture = null;
            }
        }

        private void OnAudioDataAvailable(object? sender, WaveInEventArgs e)
        {
            if (e.BytesRecorded == 0 || _capture == null) return;

            var frame = new VizFrame(e.Buffer.AsSpan(0, e.BytesRecorded), _capture.WaveFormat);
            _visualizer.OnAudio(frame, _settings);
        }

        private ToolStripMenuItem _visibleMenuItem = null!;
        private void CreateTrayMenu()
        {
            _visibleMenuItem = TrayHelper.CreateToggle("Visible", _settings.Visible, visible =>
            {
                _settings.Visible = visible;
                IsOverlayVisible = visible;

                RequestRender();
            });

            var trayMenu = TrayHelper.BuildMenu(
                _visibleMenuItem,
                TrayHelper.CreateToggle("Hide on hover", _settings.HideOnHover, val =>
                {
                    _settings.HideOnHover = val;
                    HideOnHover = val;
                }),
                TrayHelper.CreateToggle("Click through", _settings.ClickThrough, val =>
                {
                    _settings.ClickThrough = val;
                    ClickThrough = val;
                }),
            new ToolStripSeparator(),
                TrayHelper.CreateEnumMenu("Visualizer", _settings.VisualizerType, type =>
                {
                    _settings.VisualizerType = type;
                    _visualizer = VizualizerFactory.Create(type, _config);

                    RequestRender();
                }),
                TrayHelper.CreateEnumMenu("Background", _settings.BackgroundType, type =>
                {
                    _settings.BackgroundType = type;

                    SetBackground(BackgroundRendererFactory.Create(type, _config));
                    SyncStyles();

                    RequestRender();
                }),
                TrayHelper.CreateEnumCheckListMenu("Effects", _settings.Effects, effects =>
                {
                    ApplyEffects(effects);
                    SyncStyles();
                }),
                TrayHelper.CreatePercentMenu("Scale", 20, 300, 20, _settings.Scale, val =>
                {
                    _settings.Scale = val;
                    _visualizer.Reset();

                    RequestRender();
                }),
                TrayHelper.CreatePercentMenu("Smoothes", 0, 100, 10, _settings.Smoothes, val =>
                {
                    _settings.Smoothes = val;
                    _visualizer.Reset();

                    RequestRender();
                }),
                new ToolStripSeparator(),
                TrayHelper.CreateAction("Config", () =>
                {
                    var path = App.GetPath(AppConfig.FileName);
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = path,
                        UseShellExecute = true
                    });
                }),
                TrayHelper.CreateAction("Debug", () =>
                {
                    if (_debugForm.Visible)
                    {
                        _debugForm.Hide();
                        return;
                    }

                    SyncStyles();

                    _debugForm.Show();
                    _debugForm.BringToFront();
                }),
                TrayHelper.CreateAction("About", () =>
                {
                    var version = Application.ProductVersion;
                    var totalHours = _settings.TotalHours + (DateTime.UtcNow - _startDate).TotalHours;

                    var text = $"""
                        vizaudio
                        Version: {version}
                        Created by: https://github.com/akinarakai
                        Time spent: {totalHours:F1} hours
                        """;

                    MessageBox.Show(text, "About", MessageBoxButtons.OK, MessageBoxIcon.None);
                }),
                new ToolStripSeparator(),
                TrayHelper.CreateToggle("Startup", StartupHelper.IsStartupEnabled(Text), enabled =>
                {
                    StartupHelper.SetStartup(Text, enabled);
                }),
                new ToolStripSeparator(),
                TrayHelper.CreateAction("Restart", () =>
                {
                    IsRestarting = true;
                    Close();
                }),
                TrayHelper.CreateAction("Exit", Close)
            );

            _trayIcon = new NotifyIcon
            {
                Icon = Icon,
                Text = Text,
                ContextMenuStrip = trayMenu,
                Visible = true
            };

            _trayIcon.DoubleClick += (s, e) => trayMenu.Items[0].PerformClick();
        }

        private void SyncStyles()
        {
            _debugForm.SyncStyle(_settings, _config);
        }

        private void ApplyEffects(IEnumerable<PostEffectType> effectTypes)
        {
            var instances = effectTypes
                .Select(type => PostEffectFactory.Create(type, _config))
                .ToArray();

            SetEffects(instances);
        }
    }
}
