namespace overlaykit.Timing
{
    public sealed class RenderTimer : IDisposable
    {
        private readonly Action _callback;
        private readonly TimeSpan _interval;
        private CancellationTokenSource? _cts;

        public RenderTimer(int targetFps, Action callback)
        {
            _interval = TimeSpan.FromMilliseconds(1000.0 / Math.Max(1, targetFps));
            _callback = callback;
        }

        public void Start()
        {
            if (_cts != null) return;

            var cts = new CancellationTokenSource();
            _cts = cts;
            var token = cts.Token;

            _ = Task.Run(async () =>
            {
                using var timer = new PeriodicTimer(_interval);
                try
                {
                    while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                        _callback();
                }
                catch (OperationCanceledException) { }
            }, token);
        }

        public void Stop()
        {
            var cts = Interlocked.Exchange(ref _cts, null);
            if (cts == null) return;

            cts.Cancel();
            cts.Dispose();
        }

        public void Dispose() => Stop();
    }
}