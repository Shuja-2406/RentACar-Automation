using System.Drawing.Drawing2D;
using DevExpress.XtraEditors;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Forms
{
    public class SplashForm : XtraForm
    {
        private readonly Panel _progressTrack;
        private readonly Panel _progressFill;
        private readonly LabelControl _lblStatus;
        private readonly System.Windows.Forms.Timer _animTimer;
        private int _progressWidth;
        private float _shimmerX = -120f;

        public SplashForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(560, 320);
            DoubleBuffered = true;
            Opacity = 0;

            var lblBrand = new LabelControl
            {
                Text = "DRIVENOVA",
                Location = new Point(44, 66),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(460, 58)
            };
            lblBrand.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 36f, FontStyle.Bold);
            lblBrand.Appearance.ForeColor = Color.White;
            lblBrand.Appearance.BackColor = Color.Transparent;

            var lblTag = new LabelControl
            {
                Text = "LUXURY FLEET & RENT A CAR AUTOMATION",
                Location = new Point(46, 128),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(460, 26)
            };
            lblTag.Appearance.Font = new Font("Bahnschrift Light Condensed", 14f, FontStyle.Bold);
            lblTag.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;
            lblTag.Appearance.BackColor = Color.Transparent;

            _lblStatus = new LabelControl
            {
                Text = LanguageManager.Instance.Get("Splash_Loading"),
                Location = new Point(46, 232),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(460, 22)
            };
            _lblStatus.Appearance.Font = new Font("Segoe UI", 9.5f);
            _lblStatus.Appearance.ForeColor = Color.FromArgb(180, 188, 204);
            _lblStatus.Appearance.BackColor = Color.Transparent;

            _progressTrack = new Panel
            {
                Location = new Point(46, 264),
                Size = new Size(468, 5),
                BackColor = Color.FromArgb(45, 255, 255, 255)
            };
            _progressFill = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(0, 5),
                BackColor = DriveNovaTheme.Palette.Primary
            };
            _progressTrack.Controls.Add(_progressFill);

            Controls.AddRange(new Control[] { lblBrand, lblTag, _lblStatus, _progressTrack });

            _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _animTimer.Tick += (_, _) =>
            {
                if (Opacity < 1.0) Opacity = Math.Min(1.0, Opacity + 0.08);
                if (_progressWidth < 452)
                {
                    _progressWidth += 8;
                    _progressFill.Width = Math.Min(468, _progressWidth);
                }
                _shimmerX += 14f;
                if (_shimmerX > Width + 120) _shimmerX = -120f;
                Invalidate(new Rectangle(0, 0, Width, 6));
            };
            _animTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DriveNovaTheme.PaintCarbonSurface(e.Graphics, ClientRectangle, addCrimsonEdgeGlow: true);

            // Animated royal-red racing light sweep across the top edge
            using var sweep = new LinearGradientBrush(
                new RectangleF(_shimmerX, 0, 140, 4),
                Color.Transparent,
                DriveNovaTheme.Palette.PrimaryHover,
                0f);
            sweep.SetBlendTriangularShape(0.5f);
            e.Graphics.FillRectangle(sweep, _shimmerX, 0, 140, 4);

            using var pen = new Pen(Color.FromArgb(80, DriveNovaTheme.Palette.Primary), 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        public async Task CloseSmoothlyAsync()
        {
            _progressFill.Width = _progressTrack.Width;
            await Task.Delay(180);
            _animTimer.Stop();
            while (Opacity > 0.05)
            {
                Opacity -= 0.1;
                await Task.Delay(14);
            }
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _animTimer.Dispose();
            base.Dispose(disposing);
        }
    }
}
