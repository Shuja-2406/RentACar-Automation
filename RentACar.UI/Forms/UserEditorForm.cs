using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Forms
{
    public class UserEditorForm : XtraForm
    {
        private readonly IAuthService _authService;
        private readonly TextEdit _txtUsername;
        private readonly TextEdit _txtFullName;
        private readonly TextEdit _txtPassword;
        private readonly ComboBoxEdit _cmbRole;
        private readonly DXValidationProvider _validator;
        private readonly SimpleButton _btnSave;

        public UserEditorForm(IAuthService authService)
        {
            _authService = authService;
            var lm = LanguageManager.Instance;

            Text = lm.Get("Edit_NewUser");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Size = new Size(420, 360);
            BackColor = DriveNovaTheme.SurfaceColor;

            _validator = new DXValidationProvider();

            _txtUsername = AddField(lm.Get("Col_Username"), 28, 24);
            _txtFullName = AddField(lm.Get("Col_FullName"), 28, 88);
            _txtPassword = AddField(lm.Get("Col_Password"), 28, 152);
            _txtPassword.Properties.UseSystemPasswordChar = true;

            var lblRole = new LabelControl { Text = lm.Get("Col_Role"), Location = new Point(28, 216) };
            lblRole.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _cmbRole = new ComboBoxEdit { Location = new Point(28, 236), Size = new Size(348, 30) };
            _cmbRole.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbRole.Properties.Items.Add(new RoleItem(UserRole.Employee, UserRole.Employee.Translate()));
            _cmbRole.Properties.Items.Add(new RoleItem(UserRole.Admin, UserRole.Admin.Translate()));
            _cmbRole.SelectedIndex = 0;

            _btnSave = new SimpleButton { Location = new Point(246, 276), Size = new Size(130, 38), Text = lm.Get("Btn_Save") };
            DriveNovaTheme.StyleGoldPrimaryButton(_btnSave);
            DriveNovaTheme.ApplyRoundedRegion(_btnSave, 19);
            _btnSave.Click += async (_, _) => await SaveAsync();

            var btnCancel = new SimpleButton { Location = new Point(112, 276), Size = new Size(122, 38), Text = lm.Get("Btn_Cancel") };
            DriveNovaTheme.StyleSecondaryButton(btnCancel);
            DriveNovaTheme.ApplyRoundedRegion(btnCancel, 19);
            btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { lblRole, _cmbRole, _btnSave, btnCancel });

            AddRequired(_txtUsername);
            AddRequired(_txtFullName);
            AddRequired(_txtPassword);
            MotionHelper.FadeIn(this, 200);
        }

        private TextEdit AddField(string label, int x, int y)
        {
            var cap = new LabelControl { Text = label, Location = new Point(x, y) };
            cap.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            var ed = new TextEdit { Location = new Point(x, y + 20), Size = new Size(348, 30) };
            Controls.Add(cap);
            Controls.Add(ed);
            return ed;
        }

        private void AddRequired(Control ctrl)
        {
            _validator.SetValidationRule(ctrl, new ConditionValidationRule
            {
                ConditionOperator = ConditionOperator.IsNotBlank,
                ErrorText = LanguageManager.Instance.Get("Err_Required")
            });
        }

        private async Task SaveAsync()
        {
            if (!_validator.Validate()) return;
            if (_txtPassword.Text.Length < 6)
            {
                UiMessages.ShowError(LanguageManager.Instance.Get("Err_PasswordTooShort"));
                return;
            }

            _btnSave.Enabled = false;
            try
            {
                var role = ((RoleItem)_cmbRole.SelectedItem).Role;
                await _authService.CreateUserAsync(_txtUsername.Text, _txtPassword.Text, _txtFullName.Text, role);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
            finally
            {
                _btnSave.Enabled = true;
            }
        }

        private sealed record RoleItem(UserRole Role, string Label)
        {
            public override string ToString() => Label;
        }
    }
}
