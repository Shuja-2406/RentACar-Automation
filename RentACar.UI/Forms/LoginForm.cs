using System.Drawing.Drawing2D;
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
        private readonly Panel _heroPanel;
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
        private readonly SimpleButton _btnSignIn;
        private readonly SimpleButton _btnLang;
        private readonly SimpleButton _btnClose;
        private bool _showPassword;

        public User? AuthenticatedUser { get; private set; }

        public LoginForm(IAuthService authService)
        {
            _authService = authService;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(900, 540);
            BackColor = DriveNovaTheme.SurfaceColor;
            DoubleBuffered = true;

            _heroPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 460
            };
            _heroPanel.Paint += PaintHeroPanel;

            _lblBrand = new LabelControl
            {
                Text = "DRIVENOVA",
                Location = new Point(38, 36),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(370, 42)
            };
            _lblBrand.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 24f, FontStyle.Bold);
            _lblBrand.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;
            _lblBrand.Appearance.BackColor = Color.Transparent;

            _lblHeadline = new LabelControl
            {
                Location = new Point(38, 98),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(380, 128)
            };
            _lblHeadline.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 28f, FontStyle.Bold);
            _lblHeadline.Appearance.ForeColor = Color.White;
            _lblHeadline.Appearance.BackColor = Color.Transparent;
            _lblHeadline.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            _lblSubtitle = new LabelControl
            {
                Location = new Point(38, 222),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(370, 50)
            };
            _lblSubtitle.Appearance.Font = new Font("Segoe UI", 9.5f);
            _lblSubtitle.Appearance.ForeColor = Color.FromArgb(212, 218, 232);
            _lblSubtitle.Appearance.BackColor = Color.Transparent;
            _lblSubtitle.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            _heroPanel.Controls.AddRange(new Control[] { _lblBrand, _lblHeadline, _lblSubtitle });

            _btnLang = new SimpleButton
            {
                Location = new Point(734, 18),
                Size = new Size(92, 30),
                Text = "TR / EN"
            };
            DriveNovaTheme.StyleSecondaryButton(_btnLang);
            DriveNovaTheme.ApplyRoundedRegion(_btnLang, 15);
            _btnLang.Click += (_, _) => LanguageManager.Instance.ToggleLanguage();

            _btnClose = new SimpleButton
            {
                Location = new Point(838, 18),
                Size = new Size(38, 30),
                Text = "X"
            };
            DriveNovaTheme.StyleSecondaryButton(_btnClose);
            DriveNovaTheme.ApplyRoundedRegion(_btnClose, 15);
            _btnClose.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            _lblWelcome = new LabelControl
            {
                Location = new Point(510, 92),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(340, 38)
            };
            _lblWelcome.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 24f, FontStyle.Bold);
            _lblWelcome.Appearance.ForeColor = DriveNovaTheme.TextColor;

            _lblWelcomeSub = new LabelControl
            {
                Location = new Point(510, 132),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(340, 22)
            };
            _lblWelcomeSub.Appearance.Font = new Font("Segoe UI", 9.5f);
            _lblWelcomeSub.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;

            _lblUser = new LabelControl { Location = new Point(510, 180) };
            _lblUser.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _lblUser.Appearance.ForeColor = DriveNovaTheme.TextColor;

            _txtUsername = new TextEdit
            {
                Location = new Point(510, 204),
                Size = new Size(340, 40),
                EditValue = "admin"
            };
            _txtUsername.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);

            _lblPass = new LabelControl { Location = new Point(510, 260) };
            _lblPass.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _lblPass.Appearance.ForeColor = DriveNovaTheme.TextColor;

            _txtPassword = new ButtonEdit
            {
                Location = new Point(510, 284),
                Size = new Size(340, 40),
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
                Location = new Point(510, 336),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(340, 36),
                Visible = false
            };
            _lblError.Appearance.ForeColor = DriveNovaTheme.StatusOverdue;
            _lblError.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _lblError.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            _btnSignIn = new SimpleButton
            {
                Location = new Point(510, 386),
                Size = new Size(340, 46)
            };
            DriveNovaTheme.StyleGoldPrimaryButton(_btnSignIn);
            DriveNovaTheme.ApplyRoundedRegion(_btnSignIn, 23);
            _btnSignIn.Click += async (_, _) => await AttemptLoginAsync();

            AcceptButton = _btnSignIn;

            Controls.AddRange(new Control[]
            {
                _heroPanel, _btnLang, _btnClose,
                _lblWelcome, _lblWelcomeSub,
                _lblUser, _txtUsername, _lblPass, _txtPassword, _lblError, _btnSignIn
            });

            Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(95, DriveNovaTheme.Palette.Primary), 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            };

            LanguageManager.Instance.LanguageChanged += OnLanguageChanged;
            ApplyLanguage();
            MotionHelper.FadeIn(this, 260);
        }

        private void PaintHeroPanel(object? sender, PaintEventArgs e)
        {
            var rect = _heroPanel.ClientRectangle;
            var pal = DriveNovaTheme.Palette;
            var img = DriveNovaTheme.LoadAssetImage("hero_login_carbon.jpg")
                      ?? DriveNovaTheme.LoadAssetImage("hero_login.jpg");

            if (img != null)
            {
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float scale = Math.Max((float)rect.Width / img.Width, (float)rect.Height / img.Height);
                int w = (int)(img.Width * scale);
                int h = (int)(img.Height * scale);
                e.Graphics.DrawImage(img, (rect.Width - w) / 2, (rect.Height - h) / 2, w, h);

                using var scrim = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(225, pal.PrimaryDeep),
                    Color.FromArgb(35, pal.Primary),
                    90f);
                e.Graphics.FillRectangle(scrim, rect);
            }
            else
            {
                DriveNovaTheme.PaintCarbonSurface(e.Graphics, rect);
            }

            // Crimson racing vertical accent bar on the seam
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
            _lblWelcome.Text = lm.Get("Login_Welcome");
            _lblWelcomeSub.Text = lm.Get("Login_WelcomeSub");
            _lblUser.Text = lm.Get("Login_Username");
            _lblPass.Text = lm.Get("Login_Password");
            _btnSignIn.Text = lm.Get("Login_SignIn");
            _btnLang.Text = lm.IsTurkish ? "English" : "Türkçe";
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
