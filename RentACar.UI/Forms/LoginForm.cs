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
            Size = new Size(860, 500);
            BackColor = Color.White;
            DoubleBuffered = true;
            Opacity = 0;

            // Left Hero Panel (Carwiz purple + gold typography)
            _heroPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 430
            };
            _heroPanel.Paint += (_, e) =>
            {
                using var brush = new LinearGradientBrush(
                    _heroPanel.ClientRectangle, DriveNovaTheme.DeepPurple, DriveNovaTheme.PrimaryPurple, 135f);
                e.Graphics.FillRectangle(brush, _heroPanel.ClientRectangle);
            };

            _lblBrand = new LabelControl
            {
                Text = "DRIVENOVA",
                Location = new Point(40, 44),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(340, 40)
            };
            _lblBrand.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            _lblBrand.Appearance.ForeColor = DriveNovaTheme.AccentGold;
            _lblBrand.Appearance.BackColor = Color.Transparent;

            _lblHeadline = new LabelControl
            {
                Location = new Point(40, 150),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(350, 140)
            };
            _lblHeadline.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 28f, FontStyle.Bold);
            _lblHeadline.Appearance.ForeColor = Color.White;
            _lblHeadline.Appearance.BackColor = Color.Transparent;
            _lblHeadline.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            _lblSubtitle = new LabelControl
            {
                Location = new Point(40, 298),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(340, 55)
            };
            _lblSubtitle.Appearance.Font = new Font("Segoe UI", 10f);
            _lblSubtitle.Appearance.ForeColor = Color.FromArgb(215, 205, 235);
            _lblSubtitle.Appearance.BackColor = Color.Transparent;
            _lblSubtitle.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            _heroPanel.Controls.AddRange(new Control[] { _lblBrand, _lblHeadline, _lblSubtitle });

            // Right Form Area
            _btnLang = new SimpleButton
            {
                Location = new Point(695, 18),
                Size = new Size(88, 30),
                Text = "TR / EN"
            };
            _btnLang.Click += (_, _) => LanguageManager.Instance.ToggleLanguage();

            _btnClose = new SimpleButton
            {
                Location = new Point(798, 18),
                Size = new Size(38, 30),
                Text = "X"
            };
            _btnClose.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            _lblUser = new LabelControl { Location = new Point(478, 118) };
            _lblUser.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            _txtUsername = new TextEdit
            {
                Location = new Point(478, 142),
                Size = new Size(334, 38),
                EditValue = "admin"
            };
            _txtUsername.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);

            _lblPass = new LabelControl { Location = new Point(478, 200) };
            _lblPass.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            _txtPassword = new ButtonEdit
            {
                Location = new Point(478, 224),
                Size = new Size(334, 38),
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
                Location = new Point(478, 276),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(334, 36),
                Visible = false
            };
            _lblError.Appearance.ForeColor = DriveNovaTheme.StatusOverdue;
            _lblError.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _lblError.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            _btnSignIn = new SimpleButton
            {
                Location = new Point(478, 332),
                Size = new Size(334, 44)
            };
            DriveNovaTheme.StyleGoldPrimaryButton(_btnSignIn);
            _btnSignIn.Click += async (_, _) => await AttemptLoginAsync();

            AcceptButton = _btnSignIn;

            Controls.AddRange(new Control[]
            {
                _heroPanel, _btnLang, _btnClose,
                _lblUser, _txtUsername, _lblPass, _txtPassword, _lblError, _btnSignIn
            });

            LanguageManager.Instance.LanguageChanged += OnLanguageChanged;
            ApplyLanguage();
            Shown += async (_, _) =>
            {
                while (Opacity < 1.0)
                {
                    Opacity = Math.Min(1.0, Opacity + 0.12);
                    await Task.Delay(15);
                }
            };
        }

        private void OnLanguageChanged(object? sender, EventArgs e) => ApplyLanguage();

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            Text = lm.Get("AppTitle");
            _lblHeadline.Text = lm.Get("Login_Headline");
            _lblSubtitle.Text = lm.Get("Login_Subtitle");
            _lblUser.Text = lm.Get("Login_Username");
            _lblPass.Text = lm.Get("Login_Password");
            _btnSignIn.Text = lm.Get("Login_SignIn");
            _btnLang.Text = lm.IsTurkish ? "EN" : "TR";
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
            int[] offsets = { -10, 10, -8, 8, -5, 5, 0 };
            foreach (int dx in offsets)
            {
                Location = new Point(original.X + dx, original.Y);
                await Task.Delay(25);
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
