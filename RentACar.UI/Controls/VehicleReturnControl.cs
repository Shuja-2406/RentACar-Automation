using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using RentACar.AI.Services;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class VehicleReturnControl : XtraUserControl, ILocalizable
    {
        private readonly AppServices _services;
        private readonly IAiService _ai;

        private readonly LabelControl _lblTitle;
        private readonly LabelControl _lblSub;
        private readonly GridControl _grid;
        private readonly GridView _gv;

        private readonly BufferedPanel _rightCard;
        private readonly PictureEdit _picCar;
        private readonly LabelControl _lblSelectedCar;
        private readonly DateEdit _dtActualReturn;
        private readonly SpinEdit _spnEndKm;
        private readonly TrackBarControl _trkFuel;
        private readonly LabelControl _lblFuelVal;
        private readonly LabelControl _lblFees;
        private readonly MemoEdit _txtDamageNotes;
        private readonly DriveButton _btnAiDamage;
        private readonly LabelControl _lblAiDamageOut;
        private readonly SpinEdit _spnDamageCost;
        private readonly DriveButton _btnComplete;
        private readonly DriveButton _btnRefresh;

        private Rental? _selectedRental;
        private string? _lastAiSummary;

        public event EventHandler<CompleteRentalResult>? ReturnCompleted;

        public VehicleReturnControl(AppServices services, IAiService ai)
        {
            _services = services;
            _ai = ai;

            Dock = DockStyle.Fill;
            Padding = new Padding(24, 16, 24, 18);

            var header = new Panel { Dock = DockStyle.Top, Height = 78 };
            _lblTitle = new LabelControl { Location = new Point(0, 0), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 680 };
            _lblTitle.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            _lblSub = new LabelControl { Location = new Point(2, 46), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 720 };
            _lblSub.Appearance.Font = new Font("Segoe UI", 9.5f);
            _btnRefresh = new DriveButton
            {
                Size = new Size(120, 36),
                Location = new Point(header.Width - 120, 16),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                CornerRadius = 10,
                ButtonStyle = DriveButtonStyle.Secondary,
                SvgIcon = DriveNovaTheme.GetSvg("svgimages/dashboards/automaticupdates.svg")
            };
            _btnRefresh.Click += async (_, _) => await LoadDataAsync();
            header.Controls.AddRange(new Control[] { _lblTitle, _lblSub, _btnRefresh });

            // Left: Active & Overdue Rentals Grid
            _grid = new GridControl { Dock = DockStyle.Fill };
            _gv = new GridView(_grid) { OptionsBehavior = { Editable = false, AutoPopulateColumns = false }, OptionsView = { ShowGroupPanel = false } };
            AddCol("Plate", "Col_Plate", 95);
            AddCol("VehicleName", "Col_Vehicle", 170);
            AddCol("CustomerName", "Col_FullName", 170);
            AddCol("PickupDate", "Col_Pickup", 95, FormatType.DateTime, "d");
            AddCol("PlannedReturnDate", "Col_Return", 95, FormatType.DateTime, "d");
            AddCol("StatusText", "Col_Status", 95);
            _gv.RowStyle += (_, e) =>
            {
                if (_gv.GetRow(e.RowHandle) is ActiveRow r && r.IsOverdue)
                {
                    e.Appearance.BackColor = Color.FromArgb(48, DriveNovaTheme.StatusOverdue);
                    e.Appearance.ForeColor = Color.FromArgb(255, 195, 195);
                    e.HighPriority = true;
                }
            };
            _gv.FocusedRowChanged += (_, _) => BindSelectedRental();
            _grid.MainView = _gv;

            // Right: Return Inspection Card
            _rightCard = new BufferedPanel { Dock = DockStyle.Right, Width = 420, Padding = new Padding(18), AutoScroll = true };
            _rightCard.Paint += (_, e) =>
            {
                DriveNovaTheme.PaintCarbonSurface(e.Graphics, _rightCard.ClientRectangle, addCrimsonEdgeGlow: true);
                using var p = new Pen(DriveNovaTheme.BorderColor, 1f);
                e.Graphics.DrawRectangle(p, 0, 0, _rightCard.Width - 1, _rightCard.Height - 1);
            };

            _picCar = new PictureEdit { Location = new Point(18, 16), Size = new Size(374, 130) };
            _picCar.Properties.SizeMode = PictureSizeMode.Zoom;
            _picCar.Properties.ShowMenu = false;
            _picCar.Properties.Appearance.BackColor = Color.FromArgb(16, 18, 24);
            _picCar.Properties.Appearance.Options.UseBackColor = true;

            _lblSelectedCar = new LabelControl { Location = new Point(18, 154), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 374 };
            _lblSelectedCar.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 16f, FontStyle.Bold);
            _lblSelectedCar.Appearance.ForeColor = Color.White;

            _dtActualReturn = new DateEdit { Location = new Point(18, 214), Size = new Size(180, 32), DateTime = DateTime.Today };
            _spnEndKm = new SpinEdit { Location = new Point(212, 214), Size = new Size(180, 32) };
            _spnEndKm.Properties.MaxValue = 2_000_000;
            _spnEndKm.Properties.IsFloatValue = false;

            _lblFuelVal = new LabelControl { Location = new Point(18, 258), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 374 };
            _lblFuelVal.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _lblFuelVal.Appearance.ForeColor = Color.White;

            _trkFuel = new TrackBarControl { Location = new Point(18, 280), Size = new Size(374, 38) };
            _trkFuel.Properties.Minimum = 0;
            _trkFuel.Properties.Maximum = 100;
            _trkFuel.Properties.TickFrequency = 10;
            _trkFuel.Value = 100;

            _lblFees = new LabelControl { Location = new Point(18, 324), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 374 };
            _lblFees.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            _txtDamageNotes = new MemoEdit { Location = new Point(18, 396), Size = new Size(374, 62) };
            _btnAiDamage = new DriveButton { Location = new Point(18, 466), Size = new Size(176, 34), CornerRadius = 17, ButtonStyle = DriveButtonStyle.Secondary };
            _btnAiDamage.Click += async (_, _) => await RunAiDamageSummaryAsync();

            _spnDamageCost = new SpinEdit { Location = new Point(212, 468), Size = new Size(180, 32) };
            _spnDamageCost.Properties.MinValue = 0;
            _spnDamageCost.Properties.MaxValue = 500_000;

            _lblAiDamageOut = new LabelControl { Location = new Point(18, 508), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 374 };
            _lblAiDamageOut.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
            _lblAiDamageOut.Appearance.ForeColor = Color.FromArgb(205, 214, 232);
            _lblAiDamageOut.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _btnComplete = new DriveButton { Location = new Point(18, 578), Size = new Size(374, 44), CornerRadius = 22, ButtonStyle = DriveButtonStyle.Primary };
            _btnComplete.Click += async (_, _) => await CompleteReturnAsync();

            _dtActualReturn.EditValueChanged += (_, _) => RecalcFees();
            _trkFuel.EditValueChanged += (_, _) => RecalcFees();

            _rightCard.Controls.AddRange(new Control[]
            {
                _picCar, _lblSelectedCar,
                MakeCap("Col_Return", 18, 194), _dtActualReturn,
                MakeCap("Col_Mileage", 212, 194), _spnEndKm,
                _lblFuelVal, _trkFuel, _lblFees,
                MakeCap("Ret_DamageNotes", 18, 376), _txtDamageNotes,
                _btnAiDamage, _spnDamageCost, _lblAiDamageOut, _btnComplete
            });

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
            var leftPad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 16, 0) };
            leftPad.Controls.Add(_grid);
            body.Controls.Add(leftPad);
            body.Controls.Add(_rightCard);

            Controls.Add(body);
            Controls.Add(header);

            LanguageManager.Instance.LanguageChanged += OnLangChanged;
            AppCurrency.Instance.CurrencyChanged += OnCurrencyChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            ApplyTheme();
            ApplyLanguage();
            Load += async (_, _) => await LoadDataAsync();
        }

        private LabelControl MakeCap(string resKey, int x, int y)
        {
            var l = new LabelControl { Tag = resKey, Text = LanguageManager.Instance.Get(resKey), Location = new Point(x, y) };
            l.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            l.Appearance.ForeColor = Color.FromArgb(196, 204, 222);
            return l;
        }

        private void AddCol(string field, string resKey, int width, FormatType ft = FormatType.None, string? fmt = null)
        {
            var c = new GridColumn { FieldName = field, Tag = resKey, Caption = LanguageManager.Instance.Get(resKey), Width = width, Visible = true };
            if (ft != FormatType.None && fmt != null) { c.DisplayFormat.FormatType = ft; c.DisplayFormat.FormatString = fmt; }
            _gv.Columns.Add(c);
        }

        public async Task LoadDataAsync()
        {
            try
            {
                var active = await _services.CreateRentalService().GetActiveOrOverdueAsync();
                var today = DateTime.Today;
                _grid.DataSource = active.Select(r => new ActiveRow
                {
                    Plate = r.Vehicle.Plate,
                    VehicleName = $"{r.Vehicle.CarModel.Brand.Name} {r.Vehicle.CarModel.Name}",
                    CustomerName = r.Customer.GetDisplayName(),
                    PickupDate = r.PickupDate,
                    PlannedReturnDate = r.PlannedReturnDate,
                    IsOverdue = r.Status == RentalStatus.Overdue || r.PlannedReturnDate.Date < today,
                    StatusText = (r.Status == RentalStatus.Overdue || r.PlannedReturnDate.Date < today)
                        ? RentalStatus.Overdue.Translate()
                        : r.Status.Translate(),
                    Entity = r
                }).ToList();
                BindSelectedRental();
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
        }

        private void BindSelectedRental()
        {
            _selectedRental = (_gv.GetFocusedRow() as ActiveRow)?.Entity;
            _lastAiSummary = null;
            _lblAiDamageOut.Text = string.Empty;
            _txtDamageNotes.Text = string.Empty;
            _spnDamageCost.Value = 0;

            if (_selectedRental == null)
            {
                _picCar.Image = null;
                _lblSelectedCar.Text = LanguageManager.Instance.Get("Ret_NoneSelected");
                _btnComplete.Enabled = false;
                return;
            }

            _btnComplete.Enabled = true;
            _picCar.Image = VehicleImageResolver.Resolve(_selectedRental.Vehicle);
            _lblSelectedCar.Text = $"{_selectedRental.Vehicle.CarModel.Brand.Name} {_selectedRental.Vehicle.CarModel.Name} ({_selectedRental.Vehicle.Plate})";
            _dtActualReturn.DateTime = DateTime.Today;
            _spnEndKm.Value = _selectedRental.StartKm + 250;
            _trkFuel.Value = _selectedRental.FuelOut;
            RecalcFees();
        }

        private void RecalcFees()
        {
            if (_selectedRental == null) return;
            var lm = LanguageManager.Instance;
            _lblFuelVal.Text = $"{lm.Get("Ret_FuelIn")}: {_trkFuel.Value}% (Out: {_selectedRental.FuelOut}%)";

            int extraDays = Math.Max(0, (int)Math.Ceiling((_dtActualReturn.DateTime.Date - _selectedRental.PlannedReturnDate.Date).TotalDays));
            decimal lateFee = Math.Round(extraDays * _selectedRental.DailyRate * 1.5m, 2);
            int missingFuel = Math.Max(0, _selectedRental.FuelOut - _trkFuel.Value);
            decimal fuelCharge = Math.Round(missingFuel * 12m, 2);

            _lblFees.Text = $"{lm.Get("Ret_LateFee")} ({extraDays}d): {AppCurrency.Instance.Format(lateFee)}   |   {lm.Get("Ret_FuelCharge")}: {AppCurrency.Instance.Format(fuelCharge)}";
        }

        private async Task RunAiDamageSummaryAsync()
        {
            if (string.IsNullOrWhiteSpace(_txtDamageNotes.Text)) return;
            _btnAiDamage.Enabled = false;
            try
            {
                var res = await _ai.SummarizeDamageAsync(_txtDamageNotes.Text, LanguageManager.Instance.IsTurkish);
                _lastAiSummary = $"[{res.Severity}] {res.Summary}";
                _lblAiDamageOut.Text = $"✨ ({res.ProviderUsed}) {_lastAiSummary}";
                _spnDamageCost.Value = res.SuggestedCost;
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
            finally
            {
                _btnAiDamage.Enabled = true;
            }
        }

        private async Task CompleteReturnAsync()
        {
            if (_selectedRental == null) return;
            _btnComplete.Enabled = false;
            try
            {
                var res = await _services.CreateRentalService().CompleteReturnAsync(
                    _selectedRental.Id,
                    (int)_spnEndKm.Value,
                    _trkFuel.Value,
                    _dtActualReturn.DateTime.Date,
                    PaymentMethod.Card,
                    _txtDamageNotes.Text,
                    _spnDamageCost.Value,
                    _lastAiSummary);

                string msg = LanguageManager.Instance.Get("Ret_CompletedMsg", _selectedRental.Vehicle.Plate, $"₺{res.LateFee + res.FuelCharge:N0}");
                if (res.MaintenanceDue)
                    msg += "\n" + LanguageManager.Instance.Get("Ret_MaintDue");
                UiMessages.ShowInfo(msg);

                ReturnCompleted?.Invoke(this, res);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
            finally
            {
                _btnComplete.Enabled = true;
            }
        }

        private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

        private void ApplyTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            _lblTitle.Appearance.ForeColor = DriveNovaTheme.IsDark ? Color.White : DriveNovaTheme.Palette.PrimaryDeep;
            _lblSub.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
            _lblFees.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;
            _rightCard.Invalidate();
        }

        private void OnLangChanged(object? sender, EventArgs e) => ApplyLanguage();
        private void OnCurrencyChanged(object? sender, EventArgs e) => RecalcFees();

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            _lblTitle.Text = lm.Get("Menu_Returns");
            _lblSub.Text = lm.Get("Page_Returns_Sub");
            _lblSub.Top = _lblTitle.Bottom + 4;
            if (_lblSub.Parent != null) _lblSub.Parent.Height = Math.Max(84, _lblSub.Bottom + 10);
            _btnRefresh.Text = lm.Get("Btn_Refresh");
            _btnRefresh.FitWidth(112);
            if (_btnRefresh.Parent != null)
                _btnRefresh.Left = _btnRefresh.Parent.ClientSize.Width - _btnRefresh.Width;
            _btnAiDamage.Text = lm.Get("Ret_AiSummarize");
            _btnComplete.Text = lm.Get("Ret_CompleteBtn");
            foreach (GridColumn c in _gv.Columns) if (c.Tag is string rk) c.Caption = lm.Get(rk);
            RecalcFees();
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

        private sealed class ActiveRow
        {
            public string Plate { get; set; } = string.Empty;
            public string VehicleName { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public DateTime PickupDate { get; set; }
            public DateTime PlannedReturnDate { get; set; }
            public bool IsOverdue { get; set; }
            public string StatusText { get; set; } = string.Empty;
            public Rental Entity { get; set; } = null!;
        }
    }
}
