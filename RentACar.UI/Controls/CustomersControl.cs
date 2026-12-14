using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using RentACar.Business.Services;
using RentACar.Entities.Models;
using RentACar.UI.Forms;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class CustomersControl : BaseCrudControl
    {
        private readonly AppServices _services;
        private readonly DriveButton _btnBlacklist;
        private readonly GridView _detailView;

        protected override string TitleKey => "Menu_Customers";
        protected override string SubtitleKey => "Page_Customers_Sub";

        public CustomersControl(AppServices services)
        {
            _services = services;

            _btnBlacklist = MakeToolButton("svgimages/scheduling/delete.svg");
            _btnBlacklist.Width = 156;
            _btnBlacklist.Click += async (_, _) => await RunSafeAsync(ToggleBlacklistAsync);
            RightActionsPanel.Controls.Add(_btnBlacklist);

            // Configure Master-Detail Grid
            MainGridView.OptionsDetail.EnableMasterViewMode = true;
            MainGridView.OptionsDetail.ShowDetailTabs = false;
            MainGridView.OptionsBehavior.AutoPopulateColumns = false;
            MainGridView.RowStyle += OnMasterRowStyle;

            _detailView = new GridView(Grid)
            {
                OptionsBehavior = { Editable = false },
                OptionsView = { ShowGroupPanel = false }
            };
            _detailView.OptionsBehavior.AutoPopulateColumns = false;
            Grid.LevelTree.Nodes.Add("Rentals", _detailView);

            BuildColumns();
            AppCurrency.Instance.AttachGridCurrency(MainGridView, "TotalSpent");
            AppCurrency.Instance.AttachGridCurrency(_detailView, "TotalAmount");
            ApplyLanguage();
            Load += async (_, _) => await LoadDataAsync();
        }

        private void BuildColumns()
        {
            MainGridView.Columns.Clear();
            AddMasterCol("TypeLabel", "Col_Type", 90);
            AddMasterCol("DisplayName", "Col_FullName", 190);
            AddMasterCol("NationalIdOrPassport", "Col_NationalId", 130);
            AddMasterCol("Phone", "Col_Phone", 130);
            AddMasterCol("Email", "Col_Email", 190);
            AddMasterCol("Age", "Col_Age", 60);
            AddMasterCol("LicenseYears", "Col_LicenseYears", 85);
            AddMasterCol("RentalCount", "Col_RentalCount", 75);
            AddMasterCol("TotalSpent", "Col_TotalSpent", 110, "C0");
            AddMasterCol("IsBlacklisted", "Col_Blacklisted", 85);

            _detailView.Columns.Clear();
            AddDetailCol("Plate", "Col_Plate", 95);
            AddDetailCol("VehicleName", "Col_Vehicle", 180);
            AddDetailCol("PickupDate", "Col_Pickup", 105, FormatType.DateTime, "d");
            AddDetailCol("PlannedReturnDate", "Col_Return", 105, FormatType.DateTime, "d");
            AddDetailCol("TotalAmount", "Col_Total", 105, FormatType.Numeric, "C0");
            AddDetailCol("StatusText", "Col_Status", 105);
        }

        private void AddMasterCol(string field, string resKey, int width, string? numericFormat = null)
        {
            var col = new GridColumn
            {
                FieldName = field,
                Tag = resKey,
                Caption = LanguageManager.Instance.Get(resKey),
                Width = width,
                Visible = true
            };
            if (!string.IsNullOrEmpty(numericFormat))
            {
                col.DisplayFormat.FormatType = FormatType.Numeric;
                col.DisplayFormat.FormatString = numericFormat;
            }
            MainGridView.Columns.Add(col);
        }

        private void AddDetailCol(string field, string resKey, int width, FormatType fmtType = FormatType.None, string? fmtStr = null)
        {
            var col = new GridColumn
            {
                FieldName = field,
                Tag = resKey,
                Caption = LanguageManager.Instance.Get(resKey),
                Width = width,
                Visible = true
            };
            if (fmtType != FormatType.None && fmtStr != null)
            {
                col.DisplayFormat.FormatType = fmtType;
                col.DisplayFormat.FormatString = fmtStr;
            }
            _detailView.Columns.Add(col);
        }

        private void OnMasterRowStyle(object sender, RowStyleEventArgs e)
        {
            if (MainGridView.GetRow(e.RowHandle) is CustomerRow row && row.IsBlacklisted)
            {
                e.Appearance.BackColor = Color.FromArgb(45, DriveNovaTheme.StatusOverdue);
                e.Appearance.ForeColor = DriveNovaTheme.IsDark ? Color.FromArgb(255, 190, 190) : Color.FromArgb(145, 20, 20);
                e.HighPriority = true;
            }
        }

        protected override void ApplyCrudTheme()
        {
            base.ApplyCrudTheme();
            _btnBlacklist?.Invalidate();
        }

        public override void ApplyLanguage()
        {
            base.ApplyLanguage();
            var lm = LanguageManager.Instance;
            if (_btnBlacklist == null) return;

            _btnBlacklist.Text = lm.Get("Btn_ToggleBlacklist");
            _btnBlacklist.FitWidth(160);
            foreach (GridColumn col in MainGridView.Columns)
                if (col.Tag is string rk) col.Caption = lm.Get(rk);
            foreach (GridColumn col in _detailView.Columns)
                if (col.Tag is string rk) col.Caption = lm.Get(rk);
        }

        protected override async Task LoadCoreAsync()
        {
            var lm = LanguageManager.Instance;
            var list = await _services.CreateCustomerService().GetAllAsync();
            var rows = list.Select(c => new CustomerRow
            {
                Id = c.Id,
                TypeLabel = c is CorporateCustomer ? lm.Get("CustType_Corporate") : lm.Get("CustType_Individual"),
                DisplayName = c.GetDisplayName(),
                NationalIdOrPassport = c.NationalIdOrPassport,
                Phone = c.Phone,
                Email = c.Email,
                Age = c.Age,
                LicenseYears = c.LicenseYears,
                RentalCount = c.Rentals.Count,
                TotalSpent = c.Rentals.Sum(r => r.TotalAmount),
                IsBlacklisted = c.IsBlacklisted,
                Entity = c,
                Rentals = c.Rentals.OrderByDescending(r => r.PickupDate).Select(r => new CustomerRentalDetail
                {
                    Plate = r.Vehicle?.Plate ?? "-",
                    VehicleName = r.Vehicle != null ? $"{r.Vehicle.CarModel?.Brand?.Name} {r.Vehicle.CarModel?.Name}" : "-",
                    PickupDate = r.PickupDate,
                    PlannedReturnDate = r.PlannedReturnDate,
                    TotalAmount = r.TotalAmount,
                    StatusText = r.Status.Translate()
                }).ToList()
            }).ToList();

            Grid.DataSource = rows;
        }

        private Customer? GetSelected() => (MainGridView.GetFocusedRow() as CustomerRow)?.Entity;

        protected override async Task OnAddAsync()
        {
            using var dlg = new CustomerEditorForm(_services.CreateCustomerService());
            if (dlg.ShowDialog(this) == DialogResult.OK)
                await LoadDataAsync();
        }

        protected override async Task OnEditAsync()
        {
            var selected = GetSelected();
            if (selected == null)
            {
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                return;
            }
            using var dlg = new CustomerEditorForm(_services.CreateCustomerService(), selected);
            if (dlg.ShowDialog(this) == DialogResult.OK)
                await LoadDataAsync();
        }

        protected override async Task OnDeleteAsync()
        {
            var selected = GetSelected();
            if (selected == null)
            {
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                return;
            }
            if (!UiMessages.ConfirmDelete(selected.GetDisplayName())) return;

            await _services.CreateCustomerService().DeleteAsync(selected.Id);
            await LoadDataAsync();
        }

        private async Task ToggleBlacklistAsync()
        {
            var selected = GetSelected();
            if (selected == null)
            {
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                return;
            }
            bool next = !selected.IsBlacklisted;
            await _services.CreateCustomerService().SetBlacklistedAsync(selected.Id, next);
            await LoadDataAsync();
            UiMessages.ShowInfo(LanguageManager.Instance.Get(
                next ? "Msg_BlacklistOn" : "Msg_BlacklistOff", selected.GetDisplayName()));
        }

        public sealed class CustomerRow
        {
            public int Id { get; set; }
            public string TypeLabel { get; set; } = string.Empty;
            public string DisplayName { get; set; } = string.Empty;
            public string NationalIdOrPassport { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public int Age { get; set; }
            public int LicenseYears { get; set; }
            public int RentalCount { get; set; }
            public decimal TotalSpent { get; set; }
            public bool IsBlacklisted { get; set; }
            public Customer Entity { get; set; } = null!;
            public List<CustomerRentalDetail> Rentals { get; set; } = new();
        }

        public sealed class CustomerRentalDetail
        {
            public string Plate { get; set; } = string.Empty;
            public string VehicleName { get; set; } = string.Empty;
            public DateTime PickupDate { get; set; }
            public DateTime PlannedReturnDate { get; set; }
            public decimal TotalAmount { get; set; }
            public string StatusText { get; set; } = string.Empty;
        }
    }
}
