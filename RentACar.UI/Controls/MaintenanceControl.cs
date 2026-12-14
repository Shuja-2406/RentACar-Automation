using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Columns;
using RentACar.Business.Services;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class MaintenanceControl : BaseCrudControl
    {
        private readonly AppServices _services;
        private readonly DriveButton _btnFinish;

        protected override string TitleKey => "Menu_Maintenance";
        protected override string SubtitleKey => "Page_Maintenance_Sub";

        public MaintenanceControl(AppServices services)
        {
            _services = services;
            BtnEdit.Visible = false;
            BtnDelete.Visible = false;

            _btnFinish = MakeToolButton("svgimages/dashboards/automaticupdates.svg");
            _btnFinish.Width = 178;
            _btnFinish.Click += async (_, _) => await RunSafeAsync(CompleteSelectedAsync);
            RightActionsPanel.Controls.Add(_btnFinish);

            MainGridView.OptionsBehavior.AutoPopulateColumns = false;
            AddCol("Plate", "Col_Plate", 95);
            AddCol("VehicleName", "Col_Vehicle", 180);
            AddCol("Type", "Col_Type", 180);
            AddCol("Description", "Col_Address", 260);
            AddCol("StartDate", "Col_Pickup", 100, FormatType.DateTime, "d");
            AddCol("EndDate", "Col_Return", 100, FormatType.DateTime, "d");
            AddCol("Km", "Col_Mileage", 90, FormatType.Numeric, "N0");
            AddCol("Cost", "Col_Total", 105, FormatType.Numeric, "N0");
            AppCurrency.Instance.AttachGridCurrency(MainGridView, "Cost");

            ApplyLanguage();
            Load += async (_, _) => await LoadDataAsync();
        }

        private void AddCol(string field, string resKey, int width, FormatType ft = FormatType.None, string? fmt = null)
        {
            var col = new GridColumn { FieldName = field, Tag = resKey, Caption = LanguageManager.Instance.Get(resKey), Width = width, Visible = true };
            if (ft != FormatType.None && fmt != null) { col.DisplayFormat.FormatType = ft; col.DisplayFormat.FormatString = fmt; }
            MainGridView.Columns.Add(col);
        }

        public override void ApplyLanguage()
        {
            base.ApplyLanguage();
            if (_btnFinish == null) return;
            _btnFinish.Text = LanguageManager.Instance.Get("Maint_Complete");
            foreach (GridColumn c in MainGridView.Columns)
                if (c.Tag is string rk) c.Caption = LanguageManager.Instance.Get(rk);
        }

        protected override async Task LoadCoreAsync()
        {
            var list = await _services.CreateMaintenanceService().GetAllWithDetailsAsync();
            Grid.DataSource = list.Select(m => new MaintRow
            {
                Id = m.Id,
                Plate = m.Vehicle.Plate,
                VehicleName = $"{m.Vehicle.CarModel.Brand.Name} {m.Vehicle.CarModel.Name}",
                Type = m.Type,
                Description = m.Description,
                StartDate = m.StartDate,
                EndDate = m.EndDate,
                Km = m.Km,
                Cost = m.Cost
            }).ToList();
        }

        protected override async Task OnAddAsync()
        {
            var vehicles = await _services.CreateVehicleService().GetAllAsync();
            using var dlg = new XtraForm
            {
                Text = LanguageManager.Instance.Get("Menu_Maintenance"),
                Size = new Size(440, 340),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = DriveNovaTheme.SurfaceColor
            };

            var lueVeh = new LookUpEdit { Location = new Point(24, 42), Size = new Size(376, 32) };
            lueVeh.Properties.DataSource = vehicles.Select(v => new { v.Id, Name = $"{v.CarModel.Brand.Name} {v.CarModel.Name} ({v.Plate})" }).ToList();
            lueVeh.Properties.DisplayMember = "Name";
            lueVeh.Properties.ValueMember = "Id";
            lueVeh.Properties.Columns.Add(new LookUpColumnInfo("Name"));
            lueVeh.Properties.ShowHeader = false;
            if (vehicles.Count > 0) lueVeh.ItemIndex = 0;

            var txtType = new TextEdit { Location = new Point(24, 104), Size = new Size(376, 32), Text = "Periodic Service" };
            var txtDesc = new TextEdit { Location = new Point(24, 166), Size = new Size(376, 32) };
            var spnCost = new SpinEdit { Location = new Point(24, 224), Size = new Size(160, 32), Value = 4500 };
            spnCost.Properties.MaxValue = 500_000;

            var btnSave = new DriveButton { Location = new Point(270, 222), Size = new Size(130, 38), CornerRadius = 19, ButtonStyle = DriveButtonStyle.Primary, Text = LanguageManager.Instance.Get("Btn_Save") };
            btnSave.Click += async (_, _) =>
            {
                try
                {
                    if (lueVeh.EditValue is not int vId) return;
                    await _services.CreateMaintenanceService().StartMaintenanceAsync(vId, txtType.Text, txtDesc.Text, spnCost.Value);
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                }
                catch (Exception ex) { UiMessages.ShowError(ex); }
            };

            dlg.Controls.AddRange(new Control[]
            {
                new LabelControl { Text = LanguageManager.Instance.Get("Col_Vehicle"), Location = new Point(24, 22) }, lueVeh,
                new LabelControl { Text = LanguageManager.Instance.Get("Col_Type"), Location = new Point(24, 84) }, txtType,
                new LabelControl { Text = LanguageManager.Instance.Get("Col_Address"), Location = new Point(24, 146) }, txtDesc,
                new LabelControl { Text = LanguageManager.Instance.Get("Col_Total"), Location = new Point(24, 204) }, spnCost,
                btnSave
            });

            if (dlg.ShowDialog(this) == DialogResult.OK)
                await LoadDataAsync();
        }

        private async Task CompleteSelectedAsync()
        {
            if (MainGridView.GetFocusedRow() is not MaintRow row)
            {
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                return;
            }
            await _services.CreateMaintenanceService().CompleteMaintenanceAsync(row.Id);
            await LoadDataAsync();
        }

        private sealed class MaintRow
        {
            public int Id { get; set; }
            public string Plate { get; set; } = string.Empty;
            public string VehicleName { get; set; } = string.Empty;
            public string Type { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public DateTime StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public int Km { get; set; }
            public decimal Cost { get; set; }
        }
    }
}
