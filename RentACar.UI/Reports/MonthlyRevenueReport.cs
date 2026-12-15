using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;
using RentACar.UI.Localization;

namespace RentACar.UI.Reports
{
    /// <summary>
    /// Bilingual (EN/TR) + live TRY/USD DevExpress XtraReport for Monthly Revenue & Fleet Utilization.
    /// </summary>
    public sealed class MonthlyRevenueReport : XtraReport
    {
        public MonthlyRevenueReport(DashboardSummary summary, IReadOnlyList<Vehicle> vehicles)
        {
            bool tr = LanguageManager.Instance.IsTurkish;
            var cm = AppCurrency.Instance;

            PaperKind = DXPaperKind.A4;
            Margins = new DXMargins(45, 45, 40, 40);

            var detail = new DetailBand { HeightF = 980f };
            Bands.Add(detail);

            float pageW = 737f;
            Color carbon = Color.FromArgb(14, 16, 22);
            Color crimson = Color.FromArgb(200, 16, 46);
            Color muted = Color.FromArgb(95, 102, 118);
            Color lightBg = Color.FromArgb(246, 247, 250);
            Color borderCol = Color.FromArgb(220, 224, 232);

            // Header Banner
            var hdr = new XRPanel { BoundsF = new RectangleF(0, 0, pageW, 90), BackColor = carbon };
            hdr.Controls.Add(new XRLabel
            {
                Text = "DRIVENOVA",
                BoundsF = new RectangleF(20, 14, 280, 34),
                Font = new DXFont("Bahnschrift", 22f, DXFontStyle.Bold),
                ForeColor = Color.White
            });
            hdr.Controls.Add(new XRLabel
            {
                Text = tr ? "FİLO VE AYLIK GELİR ÖZET RAPORU" : "EXECUTIVE FLEET & MONTHLY REVENUE REPORT",
                BoundsF = new RectangleF(20, 52, 460, 22),
                Font = new DXFont("Segoe UI", 10f, DXFontStyle.Bold),
                ForeColor = Color.FromArgb(230, 80, 104)
            });
            hdr.Controls.Add(new XRLabel
            {
                Text = $"{(tr ? "Para Birimi" : "Currency")}: {cm.Code}\n{(tr ? "Tarih" : "Generated")}: {DateTime.Now:dd.MM.yyyy HH:mm}",
                BoundsF = new RectangleF(pageW - 220, 20, 200, 50),
                Font = new DXFont("Segoe UI", 9f),
                ForeColor = Color.FromArgb(220, 226, 238),
                TextAlignment = TextAlignment.MiddleRight,
                Multiline = true
            });
            detail.Controls.Add(hdr);
            detail.Controls.Add(new XRPanel { BoundsF = new RectangleF(0, 90, pageW, 5), BackColor = crimson });

            // 4 KPI Summary Cards
            float y = 114f;
            float kpiW = (pageW - 36f) / 4f;
            var kpis = new[]
            {
                (tr ? "TOPLAM FİLO" : "TOTAL FLEET", summary.TotalVehicles.ToString()),
                (tr ? "MÜSAİT" : "AVAILABLE", summary.AvailableVehicles.ToString()),
                (tr ? "KİRADA / REZERVE" : "ACTIVE / RESERVED", $"{summary.RentedVehicles} / {summary.ReservedVehicles}"),
                (tr ? "BU AY GELİR" : "THIS MONTH", cm.Format(summary.MonthRevenue))
            };
            for (int i = 0; i < 4; i++)
            {
                var box = new XRPanel
                {
                    BoundsF = new RectangleF(i * (kpiW + 12f), y, kpiW, 74),
                    BackColor = lightBg,
                    Borders = BorderSide.All,
                    BorderColor = borderCol
                };
                box.Controls.Add(new XRLabel
                {
                    Text = kpis[i].Item1,
                    BoundsF = new RectangleF(10, 10, kpiW - 20, 18),
                    Font = new DXFont("Segoe UI", 8f, DXFontStyle.Bold),
                    ForeColor = muted,
                    Borders = BorderSide.None
                });
                box.Controls.Add(new XRLabel
                {
                    Text = kpis[i].Item2,
                    BoundsF = new RectangleF(10, 32, kpiW - 20, 30),
                    Font = new DXFont("Bahnschrift", 16f, DXFontStyle.Bold),
                    ForeColor = i == 3 ? crimson : carbon,
                    Borders = BorderSide.None
                });
                detail.Controls.Add(box);
            }

            // Table 1: 6-Month Revenue Breakdown
            y += 96f;
            detail.Controls.Add(new XRLabel
            {
                Text = tr ? "SON 6 AYLIK GELİR DAĞILIMI" : "6-MONTH REVENUE BREAKDOWN",
                BoundsF = new RectangleF(0, y, pageW, 24),
                Font = new DXFont("Segoe UI", 10.5f, DXFontStyle.Bold),
                ForeColor = carbon
            });
            y += 28f;

            var revTbl = new XRTable { BoundsF = new RectangleF(0, y, pageW, 30f * (summary.MonthlyRevenue.Count + 2)), Borders = BorderSide.All, BorderColor = borderCol };
            revTbl.Rows.Add(MakeRow(tr ? "Dönem / Ay" : "Period / Month", tr ? "Gelir Tutarı" : "Revenue Amount", carbon, Color.White, true));

            decimal sixMonthTotal = 0m;
            for (int i = 0; i < summary.MonthlyRevenue.Count; i++)
            {
                var pt = summary.MonthlyRevenue[i];
                sixMonthTotal += pt.Revenue;
                revTbl.Rows.Add(MakeRow(pt.MonthLabel, cm.Format(pt.Revenue), i % 2 == 0 ? Color.White : lightBg, carbon, false));
            }
            revTbl.Rows.Add(MakeRow(tr ? "6 AYLIK TOPLAM GELİR" : "6-MONTH GRAND TOTAL", cm.Format(sixMonthTotal), Color.FromArgb(253, 236, 240), crimson, true));
            detail.Controls.Add(revTbl);

            // Table 2: Fleet Breakdown by Category
            y += revTbl.HeightF + 28f;
            detail.Controls.Add(new XRLabel
            {
                Text = tr ? "KATEGORİ BAZLI FİLO DAĞILIMI" : "FLEET BREAKDOWN BY CATEGORY",
                BoundsF = new RectangleF(0, y, pageW, 24),
                Font = new DXFont("Segoe UI", 10.5f, DXFontStyle.Bold),
                ForeColor = carbon
            });
            y += 28f;

            var catGroups = vehicles
                .GroupBy(v => v.Category?.Name ?? "Other")
                .OrderByDescending(g => g.Count())
                .ToList();

            var catTbl = new XRTable { BoundsF = new RectangleF(0, y, pageW, 30f * (catGroups.Count + 1)), Borders = BorderSide.All, BorderColor = borderCol };
            catTbl.Rows.Add(Make4ColRow(
                tr ? "Kategori" : "Category",
                tr ? "Toplam Araç" : "Total Vehicles",
                tr ? "Müsait" : "Available",
                tr ? "Ort. Günlük Ücret" : "Avg Daily Rate",
                carbon, Color.White, true));

            for (int i = 0; i < catGroups.Count; i++)
            {
                var g = catGroups[i];
                int avail = g.Count(v => v.Status == VehicleStatus.Available);
                decimal avg = g.Average(v => v.DailyPrice);
                catTbl.Rows.Add(Make4ColRow(
                    UiMessages.TranslateCategory(g.Key),
                    g.Count().ToString(),
                    avail.ToString(),
                    cm.Format(avg),
                    i % 2 == 0 ? Color.White : lightBg, carbon, false));
            }
            detail.Controls.Add(catTbl);

            // Footer
            detail.Controls.Add(new XRLabel
            {
                Text = $"DriveNova Rent a Car Automation  •  {(tr ? "Yönetici Raporu" : "Executive Report")}  •  {DateTime.Now:yyyy-MM-dd HH:mm}",
                BoundsF = new RectangleF(0, y + catTbl.HeightF + 36f, pageW, 20),
                Font = new DXFont("Segoe UI", 8f, DXFontStyle.Italic),
                ForeColor = muted,
                TextAlignment = TextAlignment.MiddleCenter
            });
        }

        private static XRTableRow MakeRow(string left, string right, Color bg, Color fg, bool bold)
        {
            var row = new XRTableRow { HeightF = 30f };
            var font = new DXFont("Segoe UI", bold ? 9.5f : 9f, bold ? DXFontStyle.Bold : DXFontStyle.Regular);
            row.Cells.Add(new XRTableCell { Text = left, Weight = 2.5, BackColor = bg, ForeColor = fg, Font = font, Padding = new PaddingInfo(12, 8, 4, 4), TextAlignment = TextAlignment.MiddleLeft });
            row.Cells.Add(new XRTableCell { Text = right, Weight = 1.5, BackColor = bg, ForeColor = fg, Font = font, Padding = new PaddingInfo(8, 12, 4, 4), TextAlignment = TextAlignment.MiddleRight });
            return row;
        }

        private static XRTableRow Make4ColRow(string c1, string c2, string c3, string c4, Color bg, Color fg, bool bold)
        {
            var row = new XRTableRow { HeightF = 30f };
            var font = new DXFont("Segoe UI", bold ? 9.5f : 9f, bold ? DXFontStyle.Bold : DXFontStyle.Regular);
            row.Cells.Add(new XRTableCell { Text = c1, Weight = 2.0, BackColor = bg, ForeColor = fg, Font = font, Padding = new PaddingInfo(10, 6, 4, 4), TextAlignment = TextAlignment.MiddleLeft });
            row.Cells.Add(new XRTableCell { Text = c2, Weight = 1.2, BackColor = bg, ForeColor = fg, Font = font, Padding = new PaddingInfo(6, 6, 4, 4), TextAlignment = TextAlignment.MiddleCenter });
            row.Cells.Add(new XRTableCell { Text = c3, Weight = 1.2, BackColor = bg, ForeColor = fg, Font = font, Padding = new PaddingInfo(6, 6, 4, 4), TextAlignment = TextAlignment.MiddleCenter });
            row.Cells.Add(new XRTableCell { Text = c4, Weight = 1.6, BackColor = bg, ForeColor = fg, Font = font, Padding = new PaddingInfo(6, 10, 4, 4), TextAlignment = TextAlignment.MiddleRight });
            return row;
        }
    }
}
