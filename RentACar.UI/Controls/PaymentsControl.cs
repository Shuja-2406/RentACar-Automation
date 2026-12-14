using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraGrid.Columns;
using RentACar.Business.Services;
using RentACar.UI.Localization;

namespace RentACar.UI.Controls
{
    public class PaymentsControl : BaseCrudControl
    {
        private readonly AppServices _services;

        protected override string TitleKey => "Menu_Payments";
        protected override string SubtitleKey => "Page_Payments_Sub";

        public PaymentsControl(AppServices services)
        {
            _services = services;
            BtnAdd.Visible = false;
            BtnEdit.Visible = false;
            BtnDelete.Visible = false;

            MainGridView.OptionsBehavior.AutoPopulateColumns = false;
            MainGridView.OptionsView.ShowGroupPanel = true;
            MainGridView.OptionsView.ShowFooter = true;

            AddCol("Date", "Col_Created", 110, FormatType.DateTime, "d");
            AddCol("CustomerName", "Col_FullName", 190);
            AddCol("VehicleInfo", "Col_Vehicle", 200);
            AddCol("Method", "Wiz_PayMethod", 120);
            AddCol("Type", "Col_Type", 110);
            var amtCol = AddCol("Amount", "Col_Total", 130, FormatType.Numeric, "N0");
            amtCol.Summary.Add(SummaryItemType.Sum, "Amount", "{0}");
            AppCurrency.Instance.AttachGridCurrency(MainGridView, "Amount");
            MainGridView.CustomDrawFooterCell += (_, e) =>
            {
                if (e.Column.FieldName == "Amount" && e.Info.Value != null &&
                    decimal.TryParse(Convert.ToString(e.Info.Value, System.Globalization.CultureInfo.InvariantCulture),
                        System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal sum))
                {
                    e.Info.DisplayText = $"Σ = {AppCurrency.Instance.Format(sum)}";
                }
            };

            ApplyLanguage();
            Load += async (_, _) => await LoadDataAsync();
        }

        private GridColumn AddCol(string field, string resKey, int width, FormatType ft = FormatType.None, string? fmt = null)
        {
            var col = new GridColumn { FieldName = field, Tag = resKey, Caption = LanguageManager.Instance.Get(resKey), Width = width, Visible = true };
            if (ft != FormatType.None && fmt != null) { col.DisplayFormat.FormatType = ft; col.DisplayFormat.FormatString = fmt; }
            MainGridView.Columns.Add(col);
            return col;
        }

        public override void ApplyLanguage()
        {
            base.ApplyLanguage();
            foreach (GridColumn c in MainGridView.Columns)
                if (c.Tag is string rk) c.Caption = LanguageManager.Instance.Get(rk);
        }

        protected override async Task LoadCoreAsync()
        {
            var payments = await _services.CreatePaymentService().GetAllWithDetailsAsync();
            Grid.DataSource = payments.Select(p => new
            {
                p.Date,
                CustomerName = p.Rental?.Customer?.GetDisplayName() ?? "-",
                VehicleInfo = p.Rental?.Vehicle != null
                    ? $"{p.Rental.Vehicle.CarModel?.Brand?.Name} {p.Rental.Vehicle.CarModel?.Name} ({p.Rental.Vehicle.Plate})"
                    : "-",
                Method = p.Method.ToString(),
                Type = p.Type.ToString(),
                p.Amount
            }).ToList();
        }
    }
}
