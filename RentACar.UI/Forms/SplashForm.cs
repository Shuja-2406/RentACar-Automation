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

        public SplashForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(540, 310);
            DoubleBuffered = true;
            Opacity = 0;

            var lblBrand = new LabelControl
            {
                Text = "DRIVENOVA",
                Location = new Point(44, 68),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(450, 56)
            };
            lblBrand.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 34f, FontStyle.Bold);
            lblBrand.Appearance.ForeColor = DriveNovaTheme.AccentGold;
            lblBrand.Appearance.BackColor = Color.Transparent;

            var lblTag = new LabelControl
            {
                Text = "RENT A CAR AUTOMATION",
                Location = new Point(46, 126),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(450, 28)
            };
            lblTag.Appearance.Font = new Font("Bahnschrift Light Condensed", 15f, FontStyle.Regular);
            lblTag.Appearance.ForeColor = Color.White;
            lblTag.Appearance.BackColor = Color.Transparent;

            _lblStatus = new LabelControl
            {
                Text = LanguageManager.Instance.Get("Splash_Loading"),
                Location = new Point(46, 224),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(450, 22)
            };
            _lblStatus.Appearance.Font = new Font("Segoe UI", 9.5f);
            _lblStatus.Appearance.ForeColor = Color.FromArgb(215, 205, 235);
            _lblStatus.Appearance.BackColor = Color.Transparent;

            _progressTrack = new Panel
            {
                Location = new Point(46, 254),
                Size = new Size(448, 5),
                BackColor = Color.FromArgb(70, 255, 255, 255)
            };
            _progressFill = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(0, 5),
                BackColor = DriveNovaTheme.AccentGold
            };
            _progressTrack.Controls.Add(_progressFill);

            Controls.AddRange(new Control[] { lblBrand, lblTag, _lblStatus, _progressTrack });

            _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _animTimer.Tick += (_, _) =>
            {
                if (Opacity < 1.0) Opacity = Math.Min(1.0, Opacity + 0.08);
                if (_progressWidth < 430)
                {
                    _progressWidth += 7;
                    _progressFill.Width = Math.Min(448, _progressWidth);
                }
            };
            _animTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var brush = new LinearGradientBrush(
                ClientRectangle, DriveNovaTheme.DeepPurple, DriveNovaTheme.PrimaryPurple, 135f);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }

        public async Task CloseSmoothlyAsync()
        {
            _progressFill.Width = _progressTrack.Width;
            await Task.Delay(180);
            _animTimer.Stop();
            while (Opacity > 0.05)
            {
                Opacity -= 0.1;
                await Task.Delay(15);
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
