using DevExpress.Utils;
using DevExpress.Utils.Animation;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class NewRentalWizardControl : XtraUserControl, ILocalizable
    {
        private readonly AppServices _services;
        private readonly int _currentUserId;

        private readonly LabelControl _lblTitle;
        private readonly LabelControl _lblSub;
        private readonly StepProgressBar _stepBar;
        private readonly NavigationFrame _stepFrame;
        private readonly DriveButton _btnBack;
        private readonly DriveButton _btnNext;

        // Step 1: Dates & Branch
        private readonly DateEdit _dtPickup;
        private readonly DateEdit _dtReturn;
        private readonly LookUpEdit _lueBranch;
        private readonly SpinEdit _spnFuelOut;

        // Step 2: Available Vehicles
        private readonly GridControl _gridVehicles;
        private readonly GridView _gvVehicles;

        // Step 3: Customers
        private readonly GridControl _gridCustomers;
        private readonly GridView _gvCustomers;

        // Step 4: Extras
        private readonly CheckedListBoxControl _chkExtras;

        // Step 5: Payment & Confirm
        private readonly RadioGroup _rgPayment;
        private readonly LabelControl _lblConfirmSummary;

        // Right Sticky Price Summary Card
        private readonly BufferedPanel _summaryCard;
        private readonly PictureEdit _picPreview;
        private readonly LabelControl _lblSumCar;
        private readonly LabelControl _lblSumCustomer;
        private readonly LabelControl _lblSumStrategy;
        private readonly LabelControl _lblSumBreakdown;
        private readonly LabelControl _lblSumTotal;

        private List<Vehicle> _availableVehicles = new();
        private List<Customer> _customers = new();
        private List<ExtraService> _extras = new();
        private Vehicle? _selectedVehicle;
        private Customer? _selectedCustomer;
        private int _stepIndex;

        public event EventHandler<Rental>? RentalCreated;

        public NewRentalWizardControl(AppServices services, int currentUserId)
        {
            _services = services;
            _currentUserId = currentUserId;

            Dock = DockStyle.Fill;
            Padding = new Padding(24, 16, 24, 18);

            // Header
            var header = new Panel { Dock = DockStyle.Top, Height = 74 };
            _lblTitle = new LabelControl { Location = new Point(0, 0), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 700 };
            _lblTitle.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            _lblTitle.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

            _lblSub = new LabelControl { Location = new Point(2, 44), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 800 };
            _lblSub.Appearance.Font = new Font("Segoe UI", 9.5f);
            header.Controls.AddRange(new Control[] { _lblTitle, _lblSub });

            // DevExpress StepProgressBar
            _stepBar = new StepProgressBar
            {
                Dock = DockStyle.Top,
                Height = 66,
                ItemOptions = { Indicator = { Width = 30 } }
            };
            for (int i = 0; i < 5; i++)
                _stepBar.Items.Add(new StepProgressBarItem());

            // Right Sticky Summary Panel
            _summaryCard = new BufferedPanel { Dock = DockStyle.Right, Width = 320, Padding = new Padding(16) };
            _summaryCard.Paint += (_, e) =>
            {
                DriveNovaTheme.PaintCarbonSurface(e.Graphics, _summaryCard.ClientRectangle, addCrimsonEdgeGlow: true);
                using var p = new Pen(DriveNovaTheme.BorderColor, 1f);
                e.Graphics.DrawRectangle(p, 0, 0, _summaryCard.Width - 1, _summaryCard.Height - 1);
            };

            _picPreview = new PictureEdit { Dock = DockStyle.Top, Height = 152 };
            _picPreview.Properties.SizeMode = PictureSizeMode.Zoom;
            _picPreview.Properties.ShowMenu = false;
            _picPreview.Properties.Appearance.BackColor = Color.FromArgb(16, 18, 24);
            _picPreview.Properties.Appearance.Options.UseBackColor = true;

            _lblSumCar = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 12, 0, 4) };
            _lblSumCar.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 16f, FontStyle.Bold);
            _lblSumCar.Appearance.ForeColor = Color.White;

            _lblSumCustomer = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 2, 0, 8) };
            _lblSumCustomer.Appearance.Font = new Font("Segoe UI", 9f);
            _lblSumCustomer.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;

            _lblSumStrategy = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 4, 0, 8) };
            _lblSumStrategy.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);

            _lblSumBreakdown = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 4, 0, 12) };
            _lblSumBreakdown.Appearance.Font = new Font("Segoe UI", 9.5f);
            _lblSumBreakdown.Appearance.ForeColor = Color.FromArgb(216, 222, 236);
            _lblSumBreakdown.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _lblSumTotal = new LabelControl { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 8, 0, 6) };
            _lblSumTotal.Appearance.Font = new Font("Bahnschrift SemiBold", 22f, FontStyle.Bold);

            _summaryCard.Controls.Add(_lblSumTotal);
            _summaryCard.Controls.Add(_lblSumBreakdown);
            _summaryCard.Controls.Add(_lblSumStrategy);
            _summaryCard.Controls.Add(_lblSumCustomer);
            _summaryCard.Controls.Add(_lblSumCar);
            _summaryCard.Controls.Add(_picPreview);

            // Bottom Wizard Navigation
            var navFooter = new Panel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(0, 10, 16, 6) };
            _btnBack = new DriveButton { Dock = DockStyle.Left, Width = 130, CornerRadius = 18, ButtonStyle = DriveButtonStyle.Secondary };
            _btnNext = new DriveButton { Dock = DockStyle.Right, Width = 175, CornerRadius = 18, ButtonStyle = DriveButtonStyle.Primary };
            _btnBack.Click += (_, _) => GoStep(_stepIndex - 1);
            _btnNext.Click += async (_, _) => await NextOrConfirmAsync();
            navFooter.Controls.Add(_btnBack);
            navFooter.Controls.Add(_btnNext);

            // Center Step NavigationFrame
            _stepFrame = new NavigationFrame
            {
                Dock = DockStyle.Fill,
                AllowTransitionAnimation = DefaultBoolean.True,
                TransitionType = Transitions.SlideFade
            };

            // Build Step 1 Page
            var p1 = new NavigationPage { Padding = new Padding(8, 14, 24, 14) };
            _dtPickup = new DateEdit { Location = new Point(16, 44), Size = new Size(260, 34), DateTime = DateTime.Today };
            _dtReturn = new DateEdit { Location = new Point(304, 44), Size = new Size(260, 34), DateTime = DateTime.Today.AddDays(3) };
            _lueBranch = new LookUpEdit { Location = new Point(16, 120), Size = new Size(260, 34) };
            _lueBranch.Properties.NullText = string.Empty;
            _spnFuelOut = new SpinEdit { Location = new Point(304, 120), Size = new Size(260, 34), Value = 100 };
            _spnFuelOut.Properties.MinValue = 10;
            _spnFuelOut.Properties.MaxValue = 100;
            _spnFuelOut.Properties.IsFloatValue = false;

            _dtPickup.EditValueChanged += (_, _) => UpdateQuoteSummary();
            _dtReturn.EditValueChanged += (_, _) => UpdateQuoteSummary();

            p1.Controls.AddRange(new Control[]
            {
                MakeFieldCap("Col_Pickup", 16, 22), _dtPickup,
                MakeFieldCap("Col_Return", 304, 22), _dtReturn,
                MakeFieldCap("Col_Branch", 16, 98), _lueBranch,
                MakeFieldCap("Wiz_FuelOut", 304, 98), _spnFuelOut
            });

            // Build Step 2 Page (Vehicles)
            var p2 = new NavigationPage { Padding = new Padding(0, 8, 16, 8) };
            _gridVehicles = new GridControl { Dock = DockStyle.Fill };
            _gvVehicles = new GridView(_gridVehicles) { OptionsBehavior = { Editable = false, AutoPopulateColumns = false }, OptionsView = { ShowGroupPanel = false } };
            AddGridCol(_gvVehicles, "Plate", "Col_Plate", 95);
            AddGridCol(_gvVehicles, "Title", "Col_Vehicle", 180);
            AddGridCol(_gvVehicles, "Category", "Col_Category", 95);
            AddGridCol(_gvVehicles, "Branch", "Col_Branch", 130);
            AddGridCol(_gvVehicles, "Transmission", "Col_Transmission", 95);
            AddGridCol(_gvVehicles, "DailyPrice", "Col_DailyPrice", 105, "C0");
            _gvVehicles.FocusedRowChanged += (_, _) =>
            {
                if (_gvVehicles.GetFocusedRow() is VehPickRow vr)
                {
                    _selectedVehicle = vr.Entity;
                    UpdateQuoteSummary();
                }
            };
            _gridVehicles.MainView = _gvVehicles;
            p2.Controls.Add(_gridVehicles);

            // Build Step 3 Page (Customers)
            var p3 = new NavigationPage { Padding = new Padding(0, 8, 16, 8) };
            _gridCustomers = new GridControl { Dock = DockStyle.Fill };
            _gvCustomers = new GridView(_gridCustomers) { OptionsBehavior = { Editable = false, AutoPopulateColumns = false }, OptionsView = { ShowGroupPanel = false } };
            AddGridCol(_gvCustomers, "DisplayName", "Col_FullName", 200);
            AddGridCol(_gvCustomers, "Type", "Col_Type", 95);
            AddGridCol(_gvCustomers, "Phone", "Col_Phone", 130);
            AddGridCol(_gvCustomers, "Age", "Col_Age", 60);
            AddGridCol(_gvCustomers, "LicenseYears", "Col_LicenseYears", 85);
            AddGridCol(_gvCustomers, "Discount", "Wiz_Discount", 85);
            _gvCustomers.FocusedRowChanged += (_, _) =>
            {
                if (_gvCustomers.GetFocusedRow() is CustPickRow cr)
                {
                    _selectedCustomer = cr.Entity;
                    UpdateQuoteSummary();
                }
            };
            _gridCustomers.MainView = _gvCustomers;
            p3.Controls.Add(_gridCustomers);

            // Build Step 4 Page (Extras)
            var p4 = new NavigationPage { Padding = new Padding(12, 14, 24, 14) };
            _chkExtras = new CheckedListBoxControl { Dock = DockStyle.Fill, CheckOnClick = true, ItemHeight = 36 };
            _chkExtras.Appearance.Font = new Font("Segoe UI", 10.5f);
            _chkExtras.ItemCheck += (_, _) => UpdateQuoteSummary();
            p4.Controls.Add(_chkExtras);

            // Build Step 5 Page (Payment & Confirmation)
            var p5 = new NavigationPage { Padding = new Padding(16, 16, 24, 16) };
            _rgPayment = new RadioGroup { Location = new Point(12, 42), Size = new Size(460, 44) };
            _rgPayment.Properties.Columns = 3;
            _rgPayment.Properties.Items.Add(new RadioGroupItem(PaymentMethod.Card, "Card"));
            _rgPayment.Properties.Items.Add(new RadioGroupItem(PaymentMethod.Cash, "Cash"));
            _rgPayment.Properties.Items.Add(new RadioGroupItem(PaymentMethod.BankTransfer, "Bank Transfer"));
            _rgPayment.EditValue = PaymentMethod.Card;

            _lblConfirmSummary = new LabelControl { Location = new Point(12, 108), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 540 };
            _lblConfirmSummary.Appearance.Font = new Font("Segoe UI", 10.5f);
            _lblConfirmSummary.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            p5.Controls.AddRange(new Control[] { MakeFieldCap("Wiz_PayMethod", 12, 18), _rgPayment, _lblConfirmSummary });

            _stepFrame.Pages.AddRange(new[] { p1, p2, p3, p4, p5 });

            var mainBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
            var leftStack = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 16, 0) };
            leftStack.Controls.Add(_stepFrame);
            leftStack.Controls.Add(navFooter);
            mainBody.Controls.Add(leftStack);
            mainBody.Controls.Add(_summaryCard);

            Controls.Add(mainBody);
            Controls.Add(_stepBar);
            Controls.Add(header);

            LanguageManager.Instance.LanguageChanged += OnLangChanged;
            AppCurrency.Instance.CurrencyChanged += OnCurrencyChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            AppCurrency.Instance.AttachGridCurrency(_gvVehicles, "DailyPrice");
            ApplyTheme();
            ApplyLanguage();
            GoStep(0);
            Load += async (_, _) => await LoadLookupsAsync();
        }

        public async void PreselectVehicle(Vehicle vehicle)
        {
            _selectedVehicle = vehicle;
            if (_dtReturn.DateTime <= _dtPickup.DateTime)
                _dtReturn.DateTime = _dtPickup.DateTime.AddDays(3);
            await LoadLookupsAsync();
            await LoadAvailableVehiclesAsync();
            GoStep(2); // jump straight to Customer selection since car is already chosen!
            UpdateQuoteSummary();
        }

        private async Task LoadLookupsAsync()
        {
            try
            {
                var vSvc = _services.CreateVehicleService();
                var branches = await vSvc.GetBranchesAsync();
                _lueBranch.Properties.DataSource = branches;
                _lueBranch.Properties.DisplayMember = "Name";
                _lueBranch.Properties.ValueMember = "Id";
                _lueBranch.Properties.Columns.Clear();
                _lueBranch.Properties.Columns.Add(new LookUpColumnInfo("Name"));
                _lueBranch.Properties.ShowHeader = false;
                if (_lueBranch.EditValue == null && branches.Count > 0)
                    _lueBranch.EditValue = branches[0].Id;

                _customers = await _services.CreateCustomerService().GetAllAsync();
                var lm = LanguageManager.Instance;
                _gridCustomers.DataSource = _customers.Where(c => !c.IsBlacklisted).Select(c => new CustPickRow
                {
                    DisplayName = c.GetDisplayName(),
                    Type = c is CorporateCustomer ? lm.Get("CustType_Corporate") : lm.Get("CustType_Individual"),
                    Phone = c.Phone,
                    Age = c.Age,
                    LicenseYears = c.LicenseYears,
                    Discount = c.GetDiscountRate() > 0 ? $"-{c.GetDiscountRate():P0}" : "-",
                    Entity = c
                }).ToList();

                _extras = await _services.CreateRentalService().GetExtrasAsync();
                RefreshExtrasCaptions();

                UpdateQuoteSummary();
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
        }

        private async Task LoadAvailableVehiclesAsync()
        {
            int? branchId = _lueBranch.EditValue as int?;
            _availableVehicles = await _services.CreateVehicleService()
                .GetAvailableAsync(_dtPickup.DateTime.Date, _dtReturn.DateTime.Date, branchId);

            // If a preselected vehicle is at another branch, include it if available
            if (_selectedVehicle != null && !_availableVehicles.Any(v => v.Id == _selectedVehicle.Id))
            {
                var allAvail = await _services.CreateVehicleService()
                    .GetAvailableAsync(_dtPickup.DateTime.Date, _dtReturn.DateTime.Date, null);
                _availableVehicles = allAvail;
            }

            _gridVehicles.DataSource = _availableVehicles.Select(v => new VehPickRow
            {
                Plate = v.Plate,
                Title = $"{v.CarModel.Brand.Name} {v.CarModel.Name}",
                Category = UiMessages.TranslateCategory(v.Category.Name),
                Branch = v.Branch.Name,
                Transmission = v.Transmission.Translate(),
                DailyPrice = v.DailyPrice,
                Entity = v
            }).ToList();

            if (_selectedVehicle == null && _availableVehicles.Count > 0)
                _selectedVehicle = _availableVehicles[0];
        }

        private void GoStep(int index)
        {
            _stepIndex = Math.Clamp(index, 0, 4);
            _stepFrame.SelectedPageIndex = _stepIndex;
            _stepBar.SelectedItemIndex = _stepIndex;
            _btnBack.Enabled = _stepIndex > 0;
            var lm = LanguageManager.Instance;
            _btnNext.Text = _stepIndex == 4 ? lm.Get("Wiz_Confirm") : lm.Get("Wiz_Next");
            UpdateQuoteSummary();
        }

        private async Task NextOrConfirmAsync()
        {
            try
            {
                if (_stepIndex == 0)
                {
                    if (_dtReturn.DateTime.Date <= _dtPickup.DateTime.Date)
                    {
                        UiMessages.ShowError(LanguageManager.Instance.Get("Err_InvalidDateRange"));
                        return;
                    }
                    await LoadAvailableVehiclesAsync();
                    GoStep(1);
                    return;
                }
                if (_stepIndex == 1)
                {
                    if (_selectedVehicle == null)
                    {
                        UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                        return;
                    }
                    GoStep(2);
                    return;
                }
                if (_stepIndex == 2)
                {
                    if (_selectedCustomer == null)
                    {
                        UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                        return;
                    }
                    GoStep(3);
                    return;
                }
                if (_stepIndex == 3)
                {
                    GoStep(4);
                    return;
                }

                // Step 5: Confirm & Create Rental
                if (_selectedVehicle == null || _selectedCustomer == null) return;
                _btnNext.Enabled = false;
                var selectedExtraIds = GetSelectedExtras().Select(e => e.Id).ToList();
                var method = _rgPayment.EditValue is PaymentMethod pm ? pm : PaymentMethod.Card;

                var rental = await _services.CreateRentalService().StartRentalAsync(new CreateRentalRequest(
                    _selectedCustomer.Id,
                    _selectedVehicle.Id,
                    _currentUserId,
                    _dtPickup.DateTime.Date,
                    _dtReturn.DateTime.Date,
                    (int)_spnFuelOut.Value,
                    method,
                    selectedExtraIds));

                UiMessages.ShowInfo(LanguageManager.Instance.Get("Wiz_Success", _selectedVehicle.Plate, AppCurrency.Instance.Format(rental.TotalAmount)));
                RentalCreated?.Invoke(this, rental);
                _selectedVehicle = null;
                GoStep(0);
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
            finally
            {
                _btnNext.Enabled = true;
            }
        }

        private List<ExtraService> GetSelectedExtras()
        {
            var list = new List<ExtraService>();
            foreach (CheckedListBoxItem item in _chkExtras.CheckedItems)
                if (item.Value is ExtraService ex) list.Add(ex);
            return list;
        }

        private void UpdateQuoteSummary()
        {
            var lm = LanguageManager.Instance;
            if (_selectedVehicle == null)
            {
                _picPreview.Image = null;
                _lblSumCar.Text = lm.Get("Wiz_NoCar");
                _lblSumCustomer.Text = _selectedCustomer?.GetDisplayName() ?? "-";
                _lblSumStrategy.Text = string.Empty;
                _lblSumBreakdown.Text = string.Empty;
                _lblSumTotal.Text = AppCurrency.Instance.Format(0m);
                return;
            }

            _picPreview.Image = VehicleImageResolver.Resolve(_selectedVehicle);
            _lblSumCar.Text = $"{_selectedVehicle.CarModel?.Brand?.Name} {_selectedVehicle.CarModel?.Name} ({_selectedVehicle.Plate})";
            _lblSumCustomer.Text = _selectedCustomer != null
                ? $"{_selectedCustomer.GetDisplayName()} ({(_selectedCustomer is CorporateCustomer ? "-15%" : lm.Get("CustType_Individual"))})"
                : "-";

            var custForQuote = _selectedCustomer ?? new IndividualCustomer();
            var start = _dtPickup.DateTime.Date;
            var end = _dtReturn.DateTime.Date > start ? _dtReturn.DateTime.Date : start.AddDays(1);
            var quote = _services.CreateRentalService().PreviewQuote(_selectedVehicle, custForQuote, start, end, GetSelectedExtras());
            var cm = AppCurrency.Instance;

            _lblSumStrategy.Text = $"⚡ {lm.Get(quote.StrategyKey)}";
            var lines = new List<string>
            {
                $"{quote.Days} × {cm.Format(_selectedVehicle.DailyPrice)} = {cm.Format(quote.BaseSubtotal)}"
            };
            if (quote.StrategyAdjustment != 0)
                lines.Add($"{lm.Get("Wiz_StrategyAdj")}: {(quote.StrategyAdjustment > 0 ? "+" : "-")}{cm.Format(Math.Abs(quote.StrategyAdjustment))}");
            if (quote.CorporateDiscount > 0)
                lines.Add($"{lm.Get("Wiz_CorpDiscount")}: -{cm.Format(quote.CorporateDiscount)}");
            if (quote.ExtrasTotal > 0)
                lines.Add($"{lm.Get("Tab_Extras")}: +{cm.Format(quote.ExtrasTotal)}");

            _lblSumBreakdown.Text = string.Join("\n", lines);
            _lblSumTotal.Text = cm.Format(quote.TotalAmount);
            _lblConfirmSummary.Text = $"{_lblSumCar.Text}\n{_lblSumCustomer.Text}\n{start:d} → {end:d}\n\n{_lblSumBreakdown.Text}\n\nTOTAL: {cm.Format(quote.TotalAmount)}";
        }

        private LabelControl MakeFieldCap(string resKey, int x, int y)
        {
            var lbl = new LabelControl { Tag = resKey, Text = LanguageManager.Instance.Get(resKey), Location = new Point(x, y) };
            lbl.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            return lbl;
        }

        private static void AddGridCol(GridView gv, string field, string resKey, int width, string? fmt = null)
        {
            var col = new GridColumn { FieldName = field, Tag = resKey, Caption = LanguageManager.Instance.Get(resKey), Width = width, Visible = true };
            if (fmt != null) { col.DisplayFormat.FormatType = FormatType.Numeric; col.DisplayFormat.FormatString = fmt; }
            gv.Columns.Add(col);
        }

        private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

        private void ApplyTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            _lblTitle.Appearance.ForeColor = DriveNovaTheme.IsDark ? Color.White : DriveNovaTheme.Palette.PrimaryDeep;
            _lblSub.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
            _lblSumStrategy.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;
            _lblSumTotal.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;
            _summaryCard.Invalidate();
        }

        private void OnLangChanged(object? sender, EventArgs e) => ApplyLanguage();

        private void OnCurrencyChanged(object? sender, EventArgs e)
        {
            RefreshExtrasCaptions();
            UpdateQuoteSummary();
        }

        private void RefreshExtrasCaptions()
        {
            var checkedIds = GetSelectedExtras().Select(e => e.Id).ToHashSet();
            var perDay = LanguageManager.Instance.Get("Fleet_PerDay");
            _chkExtras.Items.Clear();
            foreach (var ex in _extras)
                _chkExtras.Items.Add(ex, $"{ex.Name}  (+{AppCurrency.Instance.Format(ex.PricePerDay)} {perDay})", checkedIds.Contains(ex.Id) ? CheckState.Checked : CheckState.Unchecked, true);
        }

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            _lblTitle.Text = lm.Get("Menu_NewRental");
            _lblSub.Text = lm.Get("Page_NewRental_Sub");
            _lblSub.Top = _lblTitle.Bottom + 4;
            if (_lblSub.Parent != null) _lblSub.Parent.Height = Math.Max(84, _lblSub.Bottom + 10);
            _btnBack.Text = lm.Get("Wiz_Back");
            _btnBack.FitWidth(120);
            _btnNext.Text = _stepIndex == 4 ? lm.Get("Wiz_Confirm") : lm.Get("Wiz_Next");
            _btnNext.FitWidth(160);

            string[] stepKeys = { "Wiz_Step1", "Wiz_Step2", "Wiz_Step3", "Wiz_Step4", "Wiz_Step5" };
            for (int i = 0; i < 5; i++)
                _stepBar.Items[i].ContentBlock1.Caption = lm.Get(stepKeys[i]);

            foreach (GridColumn c in _gvVehicles.Columns) if (c.Tag is string rk) c.Caption = lm.Get(rk);
            foreach (GridColumn c in _gvCustomers.Columns) if (c.Tag is string rk) c.Caption = lm.Get(rk);
            UpdateQuoteSummary();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                LanguageManager.Instance.LanguageChanged -= OnLangChanged;
                AppCurrency.Instance.CurrencyChanged -= OnCurrencyChanged;
                DriveNovaTheme.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }

        private sealed class VehPickRow
        {
            public string Plate { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Branch { get; set; } = string.Empty;
            public string Transmission { get; set; } = string.Empty;
            public decimal DailyPrice { get; set; }
            public Vehicle Entity { get; set; } = null!;
        }

        private sealed class CustPickRow
        {
            public string DisplayName { get; set; } = string.Empty;
            public string Type { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public int Age { get; set; }
            public int LicenseYears { get; set; }
            public string Discount { get; set; } = string.Empty;
            public Customer Entity { get; set; } = null!;
        }
    }
}
