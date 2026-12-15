using System.Drawing.Drawing2D;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using RentACar.Business.Services;
using RentACar.Entities.Models;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Forms
{
    public class LoginForm : XtraForm, ILocalizable
    {
        private readonly IAuthService _authService;
        private readonly BufferedPanel _heroPanel;
        private readonly LabelControl _lblBrand;
        private readonly LabelControl _lblHeadline;
        private readonly LabelControl _lblSubtitle;
        private readonly LabelControl _lblWelcome;
        private readonly LabelControl _lblWelcomeSub;
        private readonly LabelControl _lblUser;
        private readonly LabelControl _lblPass;
        private readonly LabelControl _lblError;
        private readonly TextEdit _txtUsername;
        private readonly ButtonEdit _txtPassword;
        private readonly DriveButton _btnSignIn;
        private readonly DriveButton _btnLang;
        private readonly DriveButton _btnClose;
        private bool _showPassword;

        public User? AuthenticatedUser { get; private set; }

        public LoginForm(IAuthService authService)
        {
            _authService = authService;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(940, 560);
            BackColor = DriveNovaTheme.SurfaceColor;
            DoubleBuffered = true;

            _heroPanel = new BufferedPanel
            {
                Dock = DockStyle.Left,
                Width = 480
            };
            _heroPanel.Paint += PaintHeroPanel;

            _lblBrand = new LabelControl
            {
                Text = "DRIVENOVA",
                Location = new Point(38, 34),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 400
            };
            _lblBrand.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            _lblBrand.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;
            _lblBrand.Appearance.BackColor = Color.Transparent;

            _lblHeadline = new LabelControl
            {
                Location = new Point(38, 86),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 404
            };
            _lblHeadline.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 26f, FontStyle.Bold);
            _lblHeadline.Appearance.ForeColor = Color.White;
            _lblHeadline.Appearance.BackColor = Color.Transparent;
            _lblHeadline.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _lblHeadline.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

            _lblSubtitle = new LabelControl
            {
                Location = new Point(38, 194),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 400
            };
            _lblSubtitle.Appearance.Font = new Font("Segoe UI", 9.5f);
            _lblSubtitle.Appearance.ForeColor = Color.FromArgb(212, 218, 232);
            _lblSubtitle.Appearance.BackColor = Color.Transparent;
            _lblSubtitle.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _lblSubtitle.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

            _heroPanel.Controls.AddRange(new Control[] { _lblBrand, _lblHeadline, _lblSubtitle });

            _btnLang = new DriveButton
            {
                Location = new Point(764, 18),
                Size = new Size(94, 32),
                CornerRadius = 10,
                ButtonStyle = DriveButtonStyle.Secondary,
                Text = "Türkçe"
            };
            _btnLang.Click += (_, _) => LanguageManager.Instance.ToggleLanguage();

            _btnClose = new DriveButton
            {
                Location = new Point(868, 18),
                Size = new Size(38, 32),
                CornerRadius = 10,
                ButtonStyle = DriveButtonStyle.Secondary,
                Text = "✕"
            };
            _btnClose.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            _lblWelcome = new LabelControl
            {
                Location = new Point(530, 88),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 360
            };
            _lblWelcome.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 24f, FontStyle.Bold);
            _lblWelcome.Appearance.ForeColor = DriveNovaTheme.TextColor;

            _lblWelcomeSub = new LabelControl
            {
                Location = new Point(530, 134),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 360
            };
            _lblWelcomeSub.Appearance.Font = new Font("Segoe UI", 9.5f);
            _lblWelcomeSub.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;

            _lblUser = new LabelControl { Location = new Point(530, 184) };
            _lblUser.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _lblUser.Appearance.ForeColor = DriveNovaTheme.TextColor;

            _txtUsername = new TextEdit
            {
                Location = new Point(530, 210),
                Size = new Size(358, 40),
                EditValue = "Shuja06"
            };
            _txtUsername.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);

            _lblPass = new LabelControl { Location = new Point(530, 268) };
            _lblPass.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _lblPass.Appearance.ForeColor = DriveNovaTheme.TextColor;

            _txtPassword = new ButtonEdit
            {
                Location = new Point(530, 294),
                Size = new Size(358, 40),
                EditValue = "admin123"
            };
            _txtPassword.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);
            _txtPassword.Properties.UseSystemPasswordChar = true;
            _txtPassword.Properties.Buttons.Clear();
            _txtPassword.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Glyph) { Caption = "👁" });
            _txtPassword.ButtonClick += (_, _) =>
            {
                _showPassword = !_showPassword;
                _txtPassword.Properties.UseSystemPasswordChar = !_showPassword;
            };

            _lblError = new LabelControl
            {
                Location = new Point(530, 346),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 358,
                Visible = false
            };
            _lblError.Appearance.ForeColor = DriveNovaTheme.StatusOverdue;
            _lblError.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _lblError.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _btnSignIn = new DriveButton
            {
                Location = new Point(530, 398),
                Size = new Size(358, 46),
                CornerRadius = 23,
                ButtonStyle = DriveButtonStyle.Primary
            };
            _btnSignIn.Click += async (_, _) => await AttemptLoginAsync();

            KeyPreview = true;
            KeyDown += async (_, e) =>
            {
                if (e.KeyCode == Keys.Enter && _btnSignIn.Enabled)
                {
                    e.Handled = true;
                    await AttemptLoginAsync();
                }
            };

            Controls.AddRange(new Control[]
            {
                _heroPanel, _btnLang, _btnClose,
                _lblWelcome, _lblWelcomeSub,
                _lblUser, _txtUsername, _lblPass, _txtPassword, _lblError, _btnSignIn
            });

            Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(110, DriveNovaTheme.Palette.Primary), 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            };

            LanguageManager.Instance.LanguageChanged += OnLanguageChanged;
            ApplyLanguage();
            MotionHelper.FadeIn(this, 240);
        }

        private static void StyleFlatTopButton(SimpleButton btn)
        {
            btn.LookAndFeel.UseDefaultLookAndFeel = false;
            btn.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
            btn.ButtonStyle = BorderStyles.NoBorder;
            btn.Appearance.BackColor = Color.FromArgb(30, 33, 44);
            btn.Appearance.ForeColor = Color.FromArgb(236, 240, 248);
            btn.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.AppearanceHovered.BackColor = DriveNovaTheme.Palette.Primary;
            btn.AppearanceHovered.ForeColor = Color.White;
            btn.AppearanceHovered.Options.UseBackColor = true;
            btn.AppearanceHovered.Options.UseForeColor = true;
            DriveNovaTheme.ApplyRoundedRegion(btn, 8);
        }

        private void PaintHeroPanel(object? sender, PaintEventArgs e)
        {
            var rect = _heroPanel.ClientRectangle;
            var pal = DriveNovaTheme.Palette;
            var img = DriveNovaTheme.LoadAssetImage("hero_login_carbon.jpg");

            if (img != null)
            {
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float scale = Math.Max((float)rect.Width / img.Width, (float)rect.Height / img.Height);
                int w = (int)(img.Width * scale);
                int h = (int)(img.Height * scale);
                e.Graphics.DrawImage(img, (rect.Width - w) / 2, (rect.Height - h) / 2, w, h);

                using var scrim = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(215, 11, 12, 16),
                    Color.FromArgb(25, 11, 12, 16),
                    90f);
                e.Graphics.FillRectangle(scrim, rect);
            }
            else
            {
                DriveNovaTheme.PaintCarbonSurface(e.Graphics, rect);
            }

            using var seam = new SolidBrush(pal.Primary);
            e.Graphics.FillRectangle(seam, rect.Width - 3, 0, 3, rect.Height);
        }

        private void OnLanguageChanged(object? sender, EventArgs e) => ApplyLanguage();

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            Text = lm.Get("AppTitle");
            _lblHeadline.Text = lm.Get("Login_Headline");
            _lblSubtitle.Text = lm.Get("Login_Subtitle");
            _lblSubtitle.Top = _lblHeadline.Bottom + 10;

            _lblWelcome.Text = lm.Get("Login_Welcome");
            _lblWelcomeSub.Text = lm.Get("Login_WelcomeSub");
            _lblWelcomeSub.Top = _lblWelcome.Bottom + 6;

            _lblUser.Text = lm.Get("Login_Username");
            _lblUser.Top = _lblWelcomeSub.Bottom + 22;
            _txtUsername.Top = _lblUser.Bottom + 6;

            _lblPass.Text = lm.Get("Login_Password");
            _lblPass.Top = _txtUsername.Bottom + 16;
            _txtPassword.Top = _lblPass.Bottom + 6;

            _lblError.Top = _txtPassword.Bottom + 10;
            _btnSignIn.Text = lm.Get("Login_SignIn");
            _btnSignIn.Top = Math.Max(398, _txtPassword.Bottom + 48);

            _btnLang.Text = lm.IsTurkish ? "English" : "Türkçe";
            _btnLang.FitWidth(94, 30);
            _btnLang.Left = _btnClose.Left - _btnLang.Width - 10;
        }

        private async Task AttemptLoginAsync()
        {
            _btnSignIn.Enabled = false;
            _lblError.Visible = false;
            try
            {
                var user = await _authService.LoginAsync(_txtUsername.Text, _txtPassword.Text);
                if (user == null)
                {
                    _lblError.Text = LanguageManager.Instance.Get("Login_InvalidCredentials");
                    _lblError.Visible = true;
                    await ShakeAsync();
                    return;
                }

                AuthenticatedUser = user;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                _lblError.Text = LanguageManager.Instance.FormatException(ex);
                _lblError.Visible = true;
            }
            finally
            {
                _btnSignIn.Enabled = true;
            }
        }

        private async Task ShakeAsync()
        {
            var original = Location;
            int[] offsets = { -12, 12, -9, 9, -6, 6, -3, 3, 0 };
            foreach (int dx in offsets)
            {
                Location = new Point(original.X + dx, original.Y);
                await Task.Delay(22);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                LanguageManager.Instance.LanguageChanged -= OnLanguageChanged;
            base.Dispose(disposing);
        }
    }
}
