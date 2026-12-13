using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RentACar.UI.Theming
{
    /// <summary>
    /// High-precision 120Hz (~8ms) shared animation clock using WinMM 1ms timer resolution
    /// and Stopwatch delta-time for silky-smooth, frame-rate-independent animations.
    /// </summary>
    public static class MotionHelper
    {
        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod", SetLastError = true)]
        private static extern uint TimeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll", EntryPoint = "timeEndPeriod", SetLastError = true)]
        private static extern uint TimeEndPeriod(uint uPeriod);

        private static bool _highResEnabled;
        private static System.Windows.Forms.Timer? _clock;
        private static readonly Stopwatch _sw = Stopwatch.StartNew();
        private static double _lastTimeSec;
        private static readonly List<FrameSubscription> _subs = new();

        private sealed class FrameSubscription
        {
            public Control Owner { get; init; } = null!;
            public Func<float, bool> OnTick { get; init; } = null!; // returns false to unsubscribe
        }

        public static void EnableHighPrecisionTimer()
        {
            if (_highResEnabled) return;
            try
            {
                TimeBeginPeriod(1);
                _highResEnabled = true;
                Application.ApplicationExit += (_, _) =>
                {
                    if (_highResEnabled)
                    {
                        TimeEndPeriod(1);
                        _highResEnabled = false;
                    }
                };
            }
            catch
            {
                // Fallback gracefully if WinMM is unavailable
            }
        }

        private static void EnsureClock()
        {
            EnableHighPrecisionTimer();
            if (_clock != null) return;

            _lastTimeSec = _sw.Elapsed.TotalSeconds;
            _clock = new System.Windows.Forms.Timer { Interval = 8 }; // ~120 FPS
            _clock.Tick += (_, _) =>
            {
                double now = _sw.Elapsed.TotalSeconds;
                float dt = (float)Math.Clamp(now - _lastTimeSec, 0.001, 0.05);
                _lastTimeSec = now;

                for (int i = _subs.Count - 1; i >= 0; i--)
                {
                    var s = _subs[i];
                    if (s.Owner.IsDisposed)
                    {
                        _subs.RemoveAt(i);
                        continue;
                    }
                    if (!s.Owner.IsHandleCreated) continue;

                    bool keep = s.OnTick(dt);
                    if (!keep) _subs.RemoveAt(i);
                }

                if (_subs.Count == 0)
                    _clock.Stop();
            };
        }

        /// <summary>
        /// Subscribes an animation tick callback to the shared 120Hz clock. Return false to stop.
        /// </summary>
        public static void RunLoop(Control owner, Func<float, bool> onTick)
        {
            EnsureClock();
            _subs.Add(new FrameSubscription { Owner = owner, OnTick = onTick });
            if (!_clock!.Enabled)
            {
                _lastTimeSec = _sw.Elapsed.TotalSeconds;
                _clock.Start();
            }
        }

        public static float SmoothLerp(float current, float target, float speed, float dt)
        {
            float factor = 1f - MathF.Exp(-speed * dt);
            return current + (target - current) * factor;
        }

        public static float EaseOutCubic(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static void Animate(Control owner, int durationMs, Action<float> onProgress, Action? onCompleted = null)
        {
            float elapsed = 0f;
            float durationSec = Math.Max(0.01f, durationMs / 1000f);
            RunLoop(owner, dt =>
            {
                elapsed += dt;
                float raw = Math.Min(1f, elapsed / durationSec);
                onProgress(EaseOutCubic(raw));
                if (raw >= 1f)
                {
                    onCompleted?.Invoke();
                    return false;
                }
                return true;
            });
        }

        public static void FadeIn(Form form, int durationMs = 220)
        {
            form.Opacity = 0;
            form.Shown += (_, _) =>
            {
                Animate(form, durationMs, p =>
                {
                    if (!form.IsDisposed) form.Opacity = p;
                });
            };
        }
    }
}
