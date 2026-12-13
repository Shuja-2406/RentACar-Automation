using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Forms
{
    public class CustomerEditorForm : XtraForm
    {
        private readonly ICustomerService _service;
        private readonly Customer? _existing;
        private readonly bool _isNew;

        private readonly RadioGroup _rgType;
        private readonly TextEdit _txtFirstName;
        private readonly TextEdit _txtLastName;
        private readonly TextEdit _txtNationalId;
        private readonly TextEdit _txtPhone;
        private readonly TextEdit _txtEmail;
        private readonly DateEdit _dtBirth;
        private readonly TextEdit _txtLicenseNo;
        private readonly DateEdit _dtLicenseIssue;
        private readonly CheckEdit _chkBlacklisted;
        private readonly Panel _corpPanel;
        private readonly TextEdit _txtCompany;
        private readonly TextEdit _txtTaxNo;
        private readonly DXValidationProvider _validator;
        private readonly SimpleButton _btnSave;

        public CustomerEditorForm(ICustomerService service, Customer? existing = null)
        {
            _service = service;
            _existing = existing;
            _isNew = existing == null;

            var lm = LanguageManager.Instance;
            Text = lm.Get(_isNew ? "Edit_NewCustomer" : "Edit_EditCustomer");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Size = new Size(640, 580);
            BackColor = DriveNovaTheme.SurfaceColor;

            _validator = new DXValidationProvider();

            _rgType = new RadioGroup
            {
                Location = new Point(28, 20),
                Size = new Size(572, 36)
            };
            _rgType.Properties.Columns = 2;
            _rgType.Properties.Items.Add(new RadioGroupItem(CustomerType.Individual, lm.Get("CustType_Individual")));
            _rgType.Properties.Items.Add(new RadioGroupItem(CustomerType.Corporate, lm.Get("CustType_Corporate")));
            _rgType.EditValue = existing is CorporateCustomer ? CustomerType.Corporate : CustomerType.Individual;
            _rgType.Enabled = _isNew; // TPH discriminator shouldn't change on existing row

            var secPersonal = MakeSection(lm.Get("Edit_SectionPersonal"), 28, 70);
            _txtFirstName = AddText(lm.Get("Col_FirstName"), 28, 96, 276);
            _txtLastName = AddText(lm.Get("Col_LastName"), 324, 96, 276);
            _txtNationalId = AddText(lm.Get("Col_NationalId"), 28, 158, 276);
            _txtPhone = AddText(lm.Get("Col_Phone"), 324, 158, 276);
            _txtEmail = AddText(lm.Get("Col_Email"), 28, 220, 276);
            _dtBirth = AddDate(lm.Get("Col_BirthDate"), 324, 220, 276);

            var secLic = MakeSection(lm.Get("Edit_SectionLicense"), 28, 286);
            _txtLicenseNo = AddText(lm.Get("Col_License"), 28, 312, 276);
            _dtLicenseIssue = AddDate(lm.Get("Col_LicenseDate"), 324, 312, 276);

            _corpPanel = new Panel { Location = new Point(28, 376), Size = new Size(572, 86) };
            var secCorp = new LabelControl { Text = lm.Get("Edit_SectionCompany"), Location = new Point(0, 0) };
            secCorp.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            secCorp.Appearance.ForeColor = DriveNovaTheme.Palette.Primary;

            var lblComp = new LabelControl { Text = lm.Get("Col_Company"), Location = new Point(0, 24) };
            lblComp.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _txtCompany = new TextEdit { Location = new Point(0, 44), Size = new Size(276, 30) };

            var lblTax = new LabelControl { Text = lm.Get("Col_TaxNo"), Location = new Point(296, 24) };
            lblTax.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _txtTaxNo = new TextEdit { Location = new Point(296, 44), Size = new Size(276, 30) };

            _corpPanel.Controls.AddRange(new Control[] { secCorp, lblComp, _txtCompany, lblTax, _txtTaxNo });

            _chkBlacklisted = new CheckEdit
            {
                Location = new Point(28, 468),
                Size = new Size(260, 24),
                Text = lm.Get("Col_Blacklisted")
            };

            _btnSave = new SimpleButton
            {
                Location = new Point(470, 492),
                Size = new Size(130, 40),
                Text = lm.Get("Btn_Save")
            };
            DriveNovaTheme.StyleGoldPrimaryButton(_btnSave);
            DriveNovaTheme.ApplyRoundedRegion(_btnSave, 20);
            _btnSave.Click += async (_, _) => await SaveAsync();

            var btnCancel = new SimpleButton
            {
                Location = new Point(332, 492),
                Size = new Size(126, 40),
                Text = lm.Get("Btn_Cancel")
            };
            DriveNovaTheme.StyleSecondaryButton(btnCancel);
            DriveNovaTheme.ApplyRoundedRegion(btnCancel, 20);
            btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _rgType, secPersonal, secLic, _corpPanel, _chkBlacklisted, _btnSave, btnCancel
            });

            AddRequired(_txtFirstName);
            AddRequired(_txtLastName);
            AddRequired(_txtNationalId);
            AddRequired(_txtPhone);
            AddRequired(_txtEmail);
            AddRequired(_txtLicenseNo);

            _rgType.SelectedIndexChanged += (_, _) => UpdateCorpVisibility();
            PopulateExisting();
            UpdateCorpVisibility();
            MotionHelper.FadeIn(this, 200);
        }

        private void PopulateExisting()
        {
            if (_existing == null)
            {
                _dtBirth.DateTime = DateTime.Today.AddYears(-26);
                _dtLicenseIssue.DateTime = DateTime.Today.AddYears(-5);
                return;
            }

            _txtFirstName.Text = _existing.FirstName;
            _txtLastName.Text = _existing.LastName;
            _txtNationalId.Text = _existing.NationalIdOrPassport;
            _txtPhone.Text = _existing.Phone;
            _txtEmail.Text = _existing.Email;
            _dtBirth.DateTime = _existing.BirthDate;
            _txtLicenseNo.Text = _existing.LicenseNumber;
            _dtLicenseIssue.DateTime = _existing.LicenseIssueDate;
            _chkBlacklisted.Checked = _existing.IsBlacklisted;

            if (_existing is CorporateCustomer corp)
            {
                _txtCompany.Text = corp.CompanyName;
                _txtTaxNo.Text = corp.TaxNumber;
            }
        }

        private void UpdateCorpVisibility()
        {
            bool isCorp = _rgType.EditValue is CustomerType ct && ct == CustomerType.Corporate;
            _corpPanel.Visible = isCorp;
        }

        private async Task SaveAsync()
        {
            if (!_validator.Validate()) return;

            bool isCorp = _rgType.EditValue is CustomerType ct && ct == CustomerType.Corporate;
            if (isCorp && string.IsNullOrWhiteSpace(_txtCompany.Text))
            {
                UiMessages.ShowError(LanguageManager.Instance.Get("Err_RequiredFields"));
                return;
            }

            if (_dtLicenseIssue.DateTime.Date < _dtBirth.DateTime.Date.AddYears(18))
            {
                UiMessages.ShowError(LanguageManager.Instance.Get("Err_LicenseBeforeBirth"));
                return;
            }

            _btnSave.Enabled = false;
            try
            {
                Customer entity = _existing ?? (isCorp ? new CorporateCustomer() : new IndividualCustomer());
                entity.FirstName = _txtFirstName.Text.Trim();
                entity.LastName = _txtLastName.Text.Trim();
                entity.NationalIdOrPassport = _txtNationalId.Text.Trim();
                entity.Phone = _txtPhone.Text.Trim();
                entity.Email = _txtEmail.Text.Trim();
                entity.BirthDate = _dtBirth.DateTime.Date;
                entity.LicenseNumber = _txtLicenseNo.Text.Trim();
                entity.LicenseIssueDate = _dtLicenseIssue.DateTime.Date;
                entity.IsBlacklisted = _chkBlacklisted.Checked;
                entity.Rentals = new List<Rental>();
                entity.Reservations = new List<Reservation>();

                if (entity is CorporateCustomer corp)
                {
                    corp.CompanyName = _txtCompany.Text.Trim();
                    corp.TaxNumber = _txtTaxNo.Text.Trim();
                }

                await _service.SaveAsync(entity);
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

        private LabelControl MakeSection(string text, int x, int y)
        {
            var lbl = new LabelControl { Text = text, Location = new Point(x, y) };
            lbl.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lbl.Appearance.ForeColor = DriveNovaTheme.Palette.Primary;
            return lbl;
        }

        private TextEdit AddText(string label, int x, int y, int w)
        {
            var cap = new LabelControl { Text = label, Location = new Point(x, y) };
            cap.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            var ed = new TextEdit { Location = new Point(x, y + 20), Size = new Size(w, 30) };
            Controls.Add(cap);
            Controls.Add(ed);
            return ed;
        }

        private DateEdit AddDate(string label, int x, int y, int w)
        {
            var cap = new LabelControl { Text = label, Location = new Point(x, y) };
            cap.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            var ed = new DateEdit { Location = new Point(x, y + 20), Size = new Size(w, 30) };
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
    }
}
