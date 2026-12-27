using System.ComponentModel;
using System.Drawing.Imaging;
using overlaykit.Background;
using overlaykit.Effect;
using overlaykit.Helpers;
using overlaykit.Timing;

namespace overlaykit.UI
{
    public readonly record struct RenderContext(
        Graphics Graphics,
        Bitmap Buffer,
        Rectangle Rect,
        Color BackgroundColor,
        float DeltaTime);

    public readonly record struct RenderStats(
        float Fps,
        double BgMs,
        double ContentMs,
        double EffectsMs)
    {
        public double TotalMs => BgMs + ContentMs + EffectsMs;
    }

    public class BaseOverlayForm : Form
    {
        private readonly int _targetFps;

        private RenderTimer? _timer;
        private Bitmap? _frameBuffer;
        private Graphics? _frameGraphics;
        private IBackgroundRenderer? _renderer;
        private readonly List<IPostEffect> _effects = new();

        private readonly System.Diagnostics.Stopwatch _frameSw = new();
        private readonly System.Diagnostics.Stopwatch _dtSw = System.Diagnostics.Stopwatch.StartNew();

        private readonly System.Diagnostics.Stopwatch _fpsSw = System.Diagnostics.Stopwatch.StartNew();
        private int _frameCount;
        private float _fps;

        public event Action<RenderContext>? RenderFrame;
        public event Action<RenderStats>? FrameStats;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CanResize { get; set; } = true;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CanMove { get; set; } = true;

        private bool _clickThrough;
        private bool _hideOnHover;
        private bool _isHoveredHidden;
        private bool _isOverlayVisible = true;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ClickThrough
        {
            get => _clickThrough;
            set
            {
                if (_clickThrough == value) return;
                _clickThrough = value;
                ApplyVisibilityAndInputState();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool HideOnHover
        {
            get => _hideOnHover;
            set
            {
                if (_hideOnHover == value) return;
                _hideOnHover = value;
                if (!value && _isHoveredHidden)
                {
                    _isHoveredHidden = false;
                    ApplyVisibilityAndInputState();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsOverlayVisible
        {
            get => _isOverlayVisible;
            set
            {
                if (_isOverlayVisible == value) return;
                _isOverlayVisible = value;

                if (!value)
                    _isHoveredHidden = false;

                ApplyVisibilityAndInputState();

                if (value)
                {
                    _timer?.Start();
                    RequestRender();
                }
                else
                {
                    _timer?.Stop();
                }
            }
        }

        public BaseOverlayForm(int targetFps = 60)
        {
            _targetFps = Math.Max(1, targetFps);

            BackColor = Color.FromArgb(12, 12, 14);

            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            TopMost = true;
            ShowInTaskbar = false;

            MinimumSize = new Size(60, 30);
            MaximizeBox = false;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
        }

        public void SetBackground(IBackgroundRenderer bg)
        {
            if (ReferenceEquals(_renderer, bg)) return;

            _renderer?.Dispose();
            _renderer = bg;
            RequestRender();
        }

        public void SetEffects(params IPostEffect[] effects)
        {
            ClearEffects();
            if (effects is { Length: > 0 })
                _effects.AddRange(effects);
            RequestRender();
        }

        public void AddEffect(IPostEffect effect)
        {
            _effects.Add(effect);
            RequestRender();
        }

        public void ClearEffects()
        {
            for (int i = 0; i < _effects.Count; i++)
                _effects[i].Dispose();
            _effects.Clear();
            RequestRender();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var localRect = ClientRectangle;
            if (localRect.Width <= 0 || localRect.Height <= 0)
                return;

            var dt = Math.Clamp((float)_dtSw.Elapsed.TotalSeconds, 0.0001f, 0.05f);
            _dtSw.Restart();

            EnsureFrameBuffer(localRect.Size);
            var fg = _frameGraphics!;
            var fb = _frameBuffer!;

            fg.Clear(BackColor);

            _frameSw.Restart();
            var bg = _renderer != null
                ? _renderer.Draw(fg, localRect, Bounds)
                : BackColor;
            var bgMs = _frameSw.ElapsedMilliseconds;

            _frameSw.Restart();
            RenderFrame?.Invoke(new RenderContext(fg, fb, localRect, bg, dt));
            var contentMs = _frameSw.Elapsed.TotalMilliseconds;

            _frameSw.Restart();
            for (int i = 0; i < _effects.Count; i++)
            {
                _effects[i].Apply(fb, fg, bg, dt);
            }
            var effectsMs = _frameSw.Elapsed.TotalMilliseconds;

            e.Graphics.DrawImageUnscaled(fb, 0, 0);

            _frameCount++;
            if (_fpsSw.Elapsed.TotalSeconds >= 0.5)
            {
                _fps = (float)(_frameCount / _fpsSw.Elapsed.TotalSeconds);
                _frameCount = 0;
                _fpsSw.Restart();
            }

            FrameStats?.Invoke(new RenderStats(_fps, bgMs, contentMs, effectsMs));
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            WindowsHelper.timeBeginPeriod(1);
            ApplyVisibilityAndInputState();

            _timer = new RenderTimer(_targetFps, ScheduleRender);
            if (_isOverlayVisible) _timer.Start();
        }


        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (!e.Cancel)
            {
                _timer?.Stop();
                WindowsHelper.timeEndPeriod(1);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RequestRender();
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCLBUTTONDBLCLK = 0x00A3;
            const int WM_NCHITTEST = 0x84;
            const int HTCLIENT = 1;
            const int HTCAPTION = 2;
            const int HTLEFT = 10;
            const int HTRIGHT = 11;
            const int HTTOP = 12;
            const int HTTOPLEFT = 13;
            const int HTTOPRIGHT = 14;
            const int HTBOTTOM = 15;
            const int HTBOTTOMLEFT = 16;
            const int HTBOTTOMRIGHT = 17;

            if (m.Msg == WM_NCLBUTTONDBLCLK)
            {
                OnDoubleClick();
                return;
            }

            if (m.Msg == WM_NCHITTEST)
            {
                if (CanResize)
                {
                    const int grip = 8;
                    int lParam = m.LParam.ToInt32();
                    var pos = PointToClient(new Point((short)(lParam & 0xFFFF), (short)(lParam >> 16)));

                    bool left = pos.X <= grip;
                    bool right = pos.X >= Width - grip;
                    bool top = pos.Y <= grip;
                    bool bottom = pos.Y >= Height - grip;

                    if (top && left) { m.Result = (IntPtr)HTTOPLEFT; return; }
                    if (top && right) { m.Result = (IntPtr)HTTOPRIGHT; return; }
                    if (bottom && left) { m.Result = (IntPtr)HTBOTTOMLEFT; return; }
                    if (bottom && right) { m.Result = (IntPtr)HTBOTTOMRIGHT; return; }
                    if (left) { m.Result = (IntPtr)HTLEFT; return; }
                    if (right) { m.Result = (IntPtr)HTRIGHT; return; }
                    if (top) { m.Result = (IntPtr)HTTOP; return; }
                    if (bottom) { m.Result = (IntPtr)HTBOTTOM; return; }
                }

                m.Result = (IntPtr)(CanMove ? HTCAPTION : HTCLIENT);
                return;
            }

            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer?.Dispose();
                _renderer?.Dispose();
                ClearEffects();
                _frameGraphics?.Dispose();
                _frameBuffer?.Dispose();
            }
            base.Dispose(disposing);
        }

        // FUNC
        private void EnsureFrameBuffer(Size size)
        {
            if (_frameBuffer != null && _frameBuffer.Width == size.Width && _frameBuffer.Height == size.Height)
                return;

            _frameGraphics?.Dispose();
            _frameBuffer?.Dispose();

            _frameBuffer = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
            _frameGraphics = Graphics.FromImage(_frameBuffer);
        }

        // RENDER
        private int _renderPending;
        private void ScheduleRender()
        {
            if (!_isOverlayVisible || IsDisposed || !IsHandleCreated) return;
            if (Interlocked.Exchange(ref _renderPending, 1) != 0) return;

            try
            {
                BeginInvoke(() =>
                {
                    try
                    {
                        if (_isOverlayVisible && !IsDisposed)
                        {
                            UpdateHoverState();
                            if (_isHoveredHidden) return;

                            Invalidate();
                            Update();
                        }
                    }
                    finally
                    {
                        Interlocked.Exchange(ref _renderPending, 0);
                    }
                });
            }
            catch
            {
                Interlocked.Exchange(ref _renderPending, 0);
            }
        }

        public void RequestRender()
        {
            if (!_isOverlayVisible || IsDisposed || !IsHandleCreated) return;
            Invalidate();
        }

        private void UpdateHoverState()
        {
            if (!_hideOnHover || !_isOverlayVisible || IsDisposed)
                return;

            var hovered = Bounds.Contains(Cursor.Position);
            if (hovered == _isHoveredHidden)
                return;

            _isHoveredHidden = hovered;
            ApplyVisibilityAndInputState();
        }

        private void ApplyVisibilityAndInputState()
        {
            bool hidden = !_isOverlayVisible || _isHoveredHidden;
            Opacity = hidden ? 0.5 : 1.0;

            if (IsHandleCreated)
            {
                WindowsHelper.SetClickThrough(Handle, _clickThrough || hidden);
                // WindowsHelper.HideFromCapture(Handle);
            }
        }

        protected virtual void OnDoubleClick()
        {
        }
    }
}