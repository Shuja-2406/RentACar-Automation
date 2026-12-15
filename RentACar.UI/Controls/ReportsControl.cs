using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraPrinting.Preview;
using DevExpress.XtraReports.UI;
using RentACar.Business.Services;
using RentACar.Entities.Models;
using RentACar.UI.Localization;
using RentACar.UI.Reports;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class ReportsControl : XtraUserControl, ILocalizable
    {
        private readonly AppServices _services;
        private readonly LabelControl _lblTitle;
        private readonly LabelControl _lblSub;
        private readonly DriveChip _chipContract;
        private readonly DriveChip _chipMonthly;
        private readonly LookUpEdit _lueRental;
        private readonly DriveButton _btnPreview;
        private readonly DriveButton _btnExportPdf;
        private readonly DriveButton _btnPrint;
        private readonly DocumentViewer _viewer;

        private List<Rental> _rentals = new();
        private XtraReport? _currentReport;
        private bool _isMonthlyMode;

        public ReportsControl(AppServices services)
        {
            _services = services;
            Dock = DockStyle.Fill;
            Padding = new Padding(24, 16, 24, 18);

            var header = new Panel { Dock = DockStyle.Top, Height = 78 };
            _lblTitle = new LabelControl { Location = new Point(0, 0), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 700 };
            _lblTitle.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            _lblTitle.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;

            _lblSub = new LabelControl { Location = new Point(2, 46), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 820 };
            _lblSub.Appearance.Font = new Font("Segoe UI", 9.5f);
            header.Controls.AddRange(new Control[] { _lblTitle, _lblSub });

            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                WrapContents = false,
                Padding = new Padding(0, 6, 0, 8)
            };

            _lueRental = new LookUpEdit { Size = new Size(310, 32), Margin = new Padding(0, 3, 12, 0) };
            _lueRental.Properties.NullText = string.Empty;
            _lueRental.Properties.ShowHeader = false;
            _lueRental.EditValueChanged += async (_, _) =>
            {
                if (!_isMonthlyMode && IsHandleCreated)
                    await BuildPreviewAsync();
            };

            _chipContract = new DriveChip { GroupIndex = 20, Checked = true, Height = 36, Margin = new Padding(0, 1, 8, 0) };
            _chipMonthly = new DriveChip { GroupIndex = 20, Height = 36, Margin = new Padding(0, 1, 14, 0) };
            _chipContract.CheckedChanged += async (_, _) =>
            {
                if (_chipContract.Checked)
                {
                    _isMonthlyMode = false;
                    _lueRental.Visible = true;
                    await BuildPreviewAsync();
                }
            };
            _chipMonthly.CheckedChanged += async (_, _) =>
            {
                if (_chipMonthly.Checked)
                {
                    _isMonthlyMode = true;
                    _lueRental.Visible = false;
                    await BuildPreviewAsync();
                }
            };

            _btnPreview = new DriveButton
            {
                Size = new Size(136, 36),
                CornerRadius = 10,
                ButtonStyle = DriveButtonStyle.Primary,
                SvgIcon = DriveNovaTheme.GetSvg("svgimages/dashboards/automaticupdates.svg"),
                Margin = new Padding(0, 1, 8, 0)
            };
            _btnPreview.Click += async (_, _) => await BuildPreviewAsync();

            _btnExportPdf = new DriveButton
            {
                Size = new Size(136, 36),
                CornerRadius = 10,
                ButtonStyle = DriveButtonStyle.Secondary,
                SvgIcon = DriveNovaTheme.GetSvg("svgimages/export/exporttopdf.svg"),
                Margin = new Padding(0, 1, 8, 0)
            };
            _btnExportPdf.Click += (_, _) => ExportPdf();

            _btnPrint = new DriveButton
            {
                Size = new Size(104, 36),
                CornerRadius = 10,
                ButtonStyle = DriveButtonStyle.Secondary,
                Margin = new Padding(0, 1, 0, 0)
            };
            _btnPrint.Click += (_, _) =>
            {
                if (_currentReport != null)
                {
                    using var printTool = new ReportPrintTool(_currentReport);
                    printTool.PrintDialog();
                }
            };

            toolbar.Controls.AddRange(new Control[] { _chipContract, _chipMonthly, _lueRental, _btnPreview, _btnExportPdf, _btnPrint });

            _viewer = new DocumentViewer { Dock = DockStyle.Fill };

            Controls.Add(_viewer);
            Controls.Add(toolbar);
            Controls.Add(header);

            LanguageManager.Instance.LanguageChanged += OnLangChanged;
            AppCurrency.Instance.CurrencyChanged += OnCurrencyChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;

            ApplyTheme();
            ApplyLanguage();
            Load += async (_, _) => await LoadRentalsAndPreviewAsync();
        }

        public async Task LoadRentalsAndPreviewAsync()
        {
            try
            {
                _rentals = await _services.CreateRentalService().GetAllAsync();
                var items = _rentals.Select(r => new
                {
                    r.Id,
                    Display = $"#{r.Id:D4} · {r.Vehicle?.Plate} · {r.Customer?.GetDisplayName()} ({r.PickupDate:dd.MM.yyyy})"
                }).ToList();

                _lueRental.Properties.DataSource = items;
                _lueRental.Properties.DisplayMember = "Display";
                _lueRental.Properties.ValueMember = "Id";
                _lueRental.Properties.Columns.Clear();
                _lueRental.Properties.Columns.Add(new LookUpColumnInfo("Display"));
                if (_lueRental.EditValue == null && items.Count > 0)
                    _lueRental.EditValue = items[0].Id;

                await BuildPreviewAsync();
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
        }

        private async Task BuildPreviewAsync()
        {
            try
            {
                XtraReport report;
                if (_isMonthlyMode)
                {
                    var summary = await _services.CreateDashboardService().GetSummaryAsync();
                    var vehicles = await _services.CreateVehicleService().GetAllAsync();
                    report = new MonthlyRevenueReport(summary, vehicles);
                }
                else
                {
                    int? selectedId = _lueRental.EditValue as int?;
                    var rental = _rentals.FirstOrDefault(r => r.Id == selectedId) ?? _rentals.FirstOrDefault();
                    if (rental == null) return;
                    report = new RentalContractReport(rental);
                }

                report.CreateDocument();
                _currentReport = report;
                _viewer.DocumentSource = report;
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
        }

        private void ExportPdf()
        {
            if (_currentReport == null) return;
            using var dlg = new SaveFileDialog
            {
                Filter = "PDF Document (*.pdf)|*.pdf",
                FileName = _isMonthlyMode
                    ? $"DriveNova_MonthlyReport_{DateTime.Now:yyyyMMdd}.pdf"
                    : $"DriveNova_Contract_{(_lueRental.EditValue ?? 0)}_{DateTime.Now:yyyyMMdd}.pdf"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                _currentReport.ExportToPdf(dlg.FileName);
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_Exported", dlg.FileName));
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
        }

        private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();
        private void OnLangChanged(object? sender, EventArgs e)
        {
            ApplyLanguage();
            if (IsHandleCreated) _ = BuildPreviewAsync();
        }
        private void OnCurrencyChanged(object? sender, EventArgs e)
        {
            if (IsHandleCreated) _ = BuildPreviewAsync();
        }

        private void ApplyTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            _lblTitle.Appearance.ForeColor = DriveNovaTheme.IsDark ? Color.White : DriveNovaTheme.Palette.PrimaryDeep;
            _lblSub.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
        }

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            _lblTitle.Text = lm.Get("Menu_Reports");
            _lblSub.Text = lm.Get("Page_Reports_Sub");
            _lblSub.Top = _lblTitle.Bottom + 4;
            if (_lblSub.Parent != null) _lblSub.Parent.Height = Math.Max(84, _lblSub.Bottom + 10);
            _chipContract.Text = lm.Get("Rep_Contract");
            _chipMonthly.Text = lm.Get("Rep_Monthly");
            _btnPreview.Text = lm.Get("Rep_Refresh");
            _btnPreview.FitWidth(124);
            _btnExportPdf.Text = lm.Get("Rep_ExportPdf");
            _btnExportPdf.FitWidth(134);
            _btnPrint.Text = lm.Get("Rep_Print");
            _btnPrint.FitWidth(96);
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
    }
}
