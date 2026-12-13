using System.IO;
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
    public class VehicleEditorForm : XtraForm
    {
        private readonly IVehicleService _service;
        private readonly Vehicle _vehicle;
        private readonly bool _isNew;

        private readonly LookUpEdit _lueBrand;
        private readonly LookUpEdit _lueModel;
        private readonly LookUpEdit _lueCategory;
        private readonly LookUpEdit _lueBranch;
        private readonly TextEdit _txtPlate;
        private readonly TextEdit _txtColor;
        private readonly SpinEdit _spnYear;
        private readonly SpinEdit _spnSeats;
        private readonly SpinEdit _spnLuggage;
        private readonly SpinEdit _spnMileage;
        private readonly SpinEdit _spnPrice;
        private readonly ComboBoxEdit _cmbFuel;
        private readonly ComboBoxEdit _cmbTrans;
        private readonly ComboBoxEdit _cmbStatus;
        private readonly DateEdit _dtInsurance;
        private readonly DateEdit _dtInspection;
        private readonly CheckEdit _chkAc;
        private readonly PictureEdit _picCar;
        private readonly DXValidationProvider _validator;
        private readonly DriveButton _btnSave;

        private List<CarModel> _allModels = new();
        private byte[]? _imageBytes;

        public VehicleEditorForm(IVehicleService service, Vehicle? existing = null)
        {
            _service = service;
            _isNew = existing == null;
            _vehicle = existing ?? new Vehicle
            {
                Year = DateTime.Today.Year,
                Seats = 5,
                LuggageCount = 3,
                HasAirConditioning = true,
                Status = VehicleStatus.Available,
                FuelType = FuelType.Gasoline,
                Transmission = TransmissionType.Automatic,
                InsuranceExpiry = DateTime.Today.AddYears(1),
                InspectionExpiry = DateTime.Today.AddYears(1)
            };
            _imageBytes = _vehicle.Image;

            var lm = LanguageManager.Instance;
            Text = lm.Get(_isNew ? "Edit_NewVehicle" : "Edit_EditVehicle");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Size = new Size(760, 620);
            BackColor = DriveNovaTheme.SurfaceColor;

            _validator = new DXValidationProvider();

            // Left Column: Photo + Compliance
            _picCar = new PictureEdit
            {
                Location = new Point(24, 24),
                Size = new Size(260, 175)
            };
            _picCar.Properties.SizeMode = PictureSizeMode.Zoom;
            _picCar.Properties.ShowMenu = false;
            _picCar.Properties.Appearance.BackColor = Color.FromArgb(18, 20, 26);
            _picCar.Properties.Appearance.Options.UseBackColor = true;
            _picCar.Image = VehicleImageResolver.Resolve(_vehicle);

            var btnBrowse = new DriveButton
            {
                Location = new Point(24, 208),
                Size = new Size(165, 34),
                CornerRadius = 10,
                ButtonStyle = DriveButtonStyle.Secondary,
                Text = lm.Get("Btn_Browse")
            };
            btnBrowse.Click += (_, _) => ChoosePhoto();

            var btnClear = new DriveButton
            {
                Location = new Point(196, 208),
                Size = new Size(88, 34),
                CornerRadius = 10,
                ButtonStyle = DriveButtonStyle.Secondary,
                Text = lm.Get("Btn_Clear")
            };
            btnClear.Click += (_, _) => { _imageBytes = null; _picCar.Image = null; };

            var lblSecComp = MakeSectionLabel(lm.Get("Edit_SectionCompliance"), 24, 262);
            _dtInsurance = AddDateField(lm.Get("Col_Insurance"), 24, 290, 260);
            _dtInspection = AddDateField(lm.Get("Col_Inspection"), 24, 352, 260);
            _cmbStatus = AddComboField(lm.Get("Col_Status"), 24, 414, 260,
                Enum.GetValues<VehicleStatus>().Select(s => new EnumItem<VehicleStatus>(s, s.Translate())).ToList());

            _chkAc = new CheckEdit
            {
                Location = new Point(24, 486),
                Size = new Size(260, 24),
                Text = lm.Get("Col_AC"),
                Checked = _vehicle.HasAirConditioning
            };

            // Right Column: Vehicle Details + Specs
            var lblSecVeh = MakeSectionLabel(lm.Get("Edit_SectionVehicle"), 312, 20);
            _txtPlate = AddTextField(lm.Get("Col_Plate"), 312, 48, 200);
            _spnYear = AddSpinField(lm.Get("Col_Year"), 526, 48, 198, 2000, DateTime.Today.Year + 1, 0);

            _lueBrand = AddLookupField(lm.Get("Col_Brand"), 312, 110, 200);
            _lueModel = AddLookupField(lm.Get("Col_Model"), 526, 110, 198);
            _lueCategory = AddLookupField(lm.Get("Col_Category"), 312, 172, 200);
            _lueBranch = AddLookupField(lm.Get("Col_Branch"), 526, 172, 198);

            var lblSecSpecs = MakeSectionLabel(lm.Get("Edit_SectionSpecs"), 312, 238);
            _cmbFuel = AddComboField(lm.Get("Col_Fuel"), 312, 266, 200,
                Enum.GetValues<FuelType>().Select(f => new EnumItem<FuelType>(f, f.Translate())).ToList());
            _cmbTrans = AddComboField(lm.Get("Col_Transmission"), 526, 266, 198,
                Enum.GetValues<TransmissionType>().Select(t => new EnumItem<TransmissionType>(t, t.Translate())).ToList());

            _txtColor = AddTextField(lm.Get("Col_Color"), 312, 328, 200);
            _spnMileage = AddSpinField(lm.Get("Col_Mileage"), 526, 328, 198, 0, 1_500_000, 0);
            _spnSeats = AddSpinField(lm.Get("Col_Seats"), 312, 390, 94, 2, 16, 0);
            _spnLuggage = AddSpinField(lm.Get("Col_Luggage"), 418, 390, 94, 1, 12, 0);
            _spnPrice = AddSpinField(lm.Get("Col_DailyPrice"), 526, 390, 198, 100, 100_000, 2);

            // Bottom buttons
            _btnSave = new DriveButton
            {
                Location = new Point(594, 524),
                Size = new Size(130, 40),
                CornerRadius = 20,
                ButtonStyle = DriveButtonStyle.Primary,
                Text = lm.Get("Btn_Save")
            };
            _btnSave.Click += async (_, _) => await SaveAsync();

            var btnCancel = new DriveButton
            {
                Location = new Point(454, 524),
                Size = new Size(126, 40),
                CornerRadius = 20,
                ButtonStyle = DriveButtonStyle.Secondary,
                Text = lm.Get("Btn_Cancel")
            };
            btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _picCar, btnBrowse, btnClear, lblSecComp, _chkAc,
                lblSecVeh, lblSecSpecs, _btnSave, btnCancel
            });

            AddNotBlankRule(_txtPlate);
            AddNotBlankRule(_lueModel);
            AddNotBlankRule(_lueCategory);
            AddNotBlankRule(_lueBranch);

            _lueBrand.EditValueChanged += (_, _) => FilterModelsByBrand();
            _lueModel.EditValueChanged += (_, _) =>
            {
                if (_imageBytes == null && _lueModel.GetSelectedDataRow() is CarModel cm)
                {
                    var preview = new Vehicle { CarModel = cm };
                    _picCar.Image = VehicleImageResolver.Resolve(preview);
                }
            };
            _lueCategory.EditValueChanged += (_, _) =>
            {
                if (_isNew && _lueCategory.GetSelectedDataRow() is Category cat)
                    _spnPrice.Value = cat.BaseDailyRate;
            };

            Load += async (_, _) => await PopulateLookupsAsync();
            MotionHelper.FadeIn(this, 200);
        }

        private async Task PopulateLookupsAsync()
        {
            var brands = await _service.GetBrandsAsync();
            _allModels = await _service.GetModelsAsync();
            var categories = await _service.GetCategoriesAsync();
            var branches = await _service.GetBranchesAsync();

            ConfigureLookup(_lueBrand, brands, "Name", "Id");
            ConfigureLookup(_lueModel, _allModels, "Name", "Id");
            ConfigureLookup(_lueCategory, categories, "Name", "Id");
            ConfigureLookup(_lueBranch, branches, "Name", "Id");

            if (!_isNew)
            {
                _txtPlate.Text = _vehicle.Plate;
                _txtColor.Text = _vehicle.Color;
                _spnYear.Value = _vehicle.Year;
                _spnSeats.Value = _vehicle.Seats;
                _spnLuggage.Value = _vehicle.LuggageCount;
                _spnMileage.Value = _vehicle.Mileage;
                _spnPrice.Value = _vehicle.DailyPrice;
                _dtInsurance.DateTime = _vehicle.InsuranceExpiry;
                _dtInspection.DateTime = _vehicle.InspectionExpiry;
                _lueBrand.EditValue = _vehicle.CarModel?.BrandId;
                FilterModelsByBrand();
                _lueModel.EditValue = _vehicle.CarModelId;
                _lueCategory.EditValue = _vehicle.CategoryId;
                _lueBranch.EditValue = _vehicle.BranchId;
                SelectCombo(_cmbFuel, _vehicle.FuelType);
                SelectCombo(_cmbTrans, _vehicle.Transmission);
                SelectCombo(_cmbStatus, _vehicle.Status);
            }
            else
            {
                if (brands.Count > 0) _lueBrand.EditValue = brands[0].Id;
                if (categories.Count > 0) _lueCategory.EditValue = categories[0].Id;
                if (branches.Count > 0) _lueBranch.EditValue = branches[0].Id;
                _spnYear.Value = DateTime.Today.Year;
                _spnSeats.Value = 5;
                _spnLuggage.Value = 3;
                _dtInsurance.DateTime = DateTime.Today.AddYears(1);
                _dtInspection.DateTime = DateTime.Today.AddYears(1);
                SelectCombo(_cmbFuel, FuelType.Gasoline);
                SelectCombo(_cmbTrans, TransmissionType.Automatic);
                SelectCombo(_cmbStatus, VehicleStatus.Available);
            }
        }

        private void FilterModelsByBrand()
        {
            if (_lueBrand.EditValue is int brandId)
            {
                var filtered = _allModels.Where(m => m.BrandId == brandId).ToList();
                _lueModel.Properties.DataSource = filtered;
                if (filtered.Count > 0 && (_lueModel.EditValue == null || !filtered.Any(m => m.Id.Equals(_lueModel.EditValue))))
                    _lueModel.EditValue = filtered[0].Id;
            }
        }

        private void ChoosePhoto()
        {
            using var dlg = new OpenFileDialog
            {
                Filter = "Images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            _imageBytes = File.ReadAllBytes(dlg.FileName);
            using var ms = new MemoryStream(_imageBytes);
            _picCar.Image = Image.FromStream(ms);
        }

        private async Task SaveAsync()
        {
            if (!_validator.Validate()) return;

            _btnSave.Enabled = false;
            try
            {
                int year = (int)_spnYear.Value;
                if (year < 2000 || year > DateTime.Today.Year + 1)
                {
                    UiMessages.ShowError(LanguageManager.Instance.Get("Err_InvalidYear", DateTime.Today.Year + 1));
                    return;
                }

                _vehicle.Plate = _txtPlate.Text;
                _vehicle.CarModelId = (int)_lueModel.EditValue;
                _vehicle.CategoryId = (int)_lueCategory.EditValue;
                _vehicle.BranchId = (int)_lueBranch.EditValue;
                _vehicle.Year = year;
                _vehicle.Color = _txtColor.Text.Trim();
                _vehicle.Seats = (int)_spnSeats.Value;
                _vehicle.LuggageCount = (int)_spnLuggage.Value;
                _vehicle.Mileage = (int)_spnMileage.Value;
                _vehicle.DailyPrice = _spnPrice.Value;
                _vehicle.HasAirConditioning = _chkAc.Checked;
                _vehicle.InsuranceExpiry = _dtInsurance.DateTime;
                _vehicle.InspectionExpiry = _dtInspection.DateTime;
                _vehicle.Image = _imageBytes;
                _vehicle.FuelType = ((EnumItem<FuelType>)_cmbFuel.SelectedItem).Value;
                _vehicle.Transmission = ((EnumItem<TransmissionType>)_cmbTrans.SelectedItem).Value;
                _vehicle.Status = ((EnumItem<VehicleStatus>)_cmbStatus.SelectedItem).Value;
                // Detach navigation props before EF update to avoid duplicate tracking
                _vehicle.CarModel = null!;
                _vehicle.Category = null!;
                _vehicle.Branch = null!;

                await _service.SaveAsync(_vehicle);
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

        private LabelControl MakeSectionLabel(string text, int x, int y)
        {
            var lbl = new LabelControl { Text = text, Location = new Point(x, y) };
            lbl.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lbl.Appearance.ForeColor = DriveNovaTheme.Palette.Primary;
            return lbl;
        }

        private TextEdit AddTextField(string label, int x, int y, int w)
        {
            AddCaption(label, x, y);
            var ed = new TextEdit { Location = new Point(x, y + 20), Size = new Size(w, 30) };
            Controls.Add(ed);
            return ed;
        }

        private SpinEdit AddSpinField(string label, int x, int y, int w, decimal min, decimal max, int decimals)
        {
            AddCaption(label, x, y);
            var ed = new SpinEdit { Location = new Point(x, y + 20), Size = new Size(w, 30) };
            ed.Properties.MinValue = min;
            ed.Properties.MaxValue = max;
            ed.Properties.IsFloatValue = decimals > 0;
            ed.Properties.EditMask = decimals > 0 ? "N2" : "N0";
            Controls.Add(ed);
            return ed;
        }

        private LookUpEdit AddLookupField(string label, int x, int y, int w)
        {
            AddCaption(label, x, y);
            var ed = new LookUpEdit { Location = new Point(x, y + 20), Size = new Size(w, 30) };
            ed.Properties.NullText = string.Empty;
            Controls.Add(ed);
            return ed;
        }

        private ComboBoxEdit AddComboField<T>(string label, int x, int y, int w, List<EnumItem<T>> items) where T : struct
        {
            AddCaption(label, x, y);
            var ed = new ComboBoxEdit { Location = new Point(x, y + 20), Size = new Size(w, 30) };
            ed.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            ed.Properties.Items.AddRange(items);
            Controls.Add(ed);
            return ed;
        }

        private DateEdit AddDateField(string label, int x, int y, int w)
        {
            AddCaption(label, x, y);
            var ed = new DateEdit { Location = new Point(x, y + 20), Size = new Size(w, 30) };
            Controls.Add(ed);
            return ed;
        }

        private void AddCaption(string text, int x, int y)
        {
            var lbl = new LabelControl { Text = text, Location = new Point(x, y) };
            lbl.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            Controls.Add(lbl);
        }

        private void AddNotBlankRule(Control ctrl)
        {
            _validator.SetValidationRule(ctrl, new ConditionValidationRule
            {
                ConditionOperator = ConditionOperator.IsNotBlank,
                ErrorText = LanguageManager.Instance.Get("Err_Required")
            });
        }

        private static void ConfigureLookup<T>(LookUpEdit lue, List<T> data, string displayMember, string valueMember)
        {
            lue.Properties.DataSource = data;
            lue.Properties.DisplayMember = displayMember;
            lue.Properties.ValueMember = valueMember;
            lue.Properties.Columns.Clear();
            lue.Properties.Columns.Add(new LookUpColumnInfo(displayMember));
            lue.Properties.ShowHeader = false;
        }

        private static void SelectCombo<T>(ComboBoxEdit cmb, T value) where T : struct
        {
            foreach (var item in cmb.Properties.Items)
            {
                if (item is EnumItem<T> ei && EqualityComparer<T>.Default.Equals(ei.Value, value))
                {
                    cmb.SelectedItem = item;
                    break;
                }
            }
        }

        private sealed record EnumItem<T>(T Value, string Label)
        {
            public override string ToString() => Label;
        }
    }
}
