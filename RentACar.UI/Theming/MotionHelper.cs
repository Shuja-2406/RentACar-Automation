using System.Diagnostics;

namespace RentACar.UI.Theming
{
    public static class MotionHelper
    {
        public static float EaseOutCubic(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static void Animate(Control owner, int durationMs, Action<float> onProgress, Action? onCompleted = null)
        {
            var sw = Stopwatch.StartNew();
            var timer = new System.Windows.Forms.Timer { Interval = 15 };
            timer.Tick += (_, _) =>
            {
                if (owner.IsDisposed || !owner.IsHandleCreated)
                {
                    timer.Stop();
                    timer.Dispose();
                    return;
                }

                float raw = Math.Min(1f, (float)sw.ElapsedMilliseconds / Math.Max(1, durationMs));
                onProgress(EaseOutCubic(raw));

                if (raw >= 1f)
                {
                    timer.Stop();
                    timer.Dispose();
                    onCompleted?.Invoke();
                }
            };
            timer.Start();
        }

        public static void FadeIn(Form form, int durationMs = 240)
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
