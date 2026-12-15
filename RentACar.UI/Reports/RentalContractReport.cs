using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using RentACar.Entities.Models;
using RentACar.UI.Localization;

namespace RentACar.UI.Reports
{
    /// <summary>
    /// Bilingual (EN/TR) + live TRY/USD DevExpress XtraReport for Official Rental Contract & Invoice.
    /// </summary>
    public sealed class RentalContractReport : XtraReport
    {
        public RentalContractReport(Rental rental)
        {
            bool tr = LanguageManager.Instance.IsTurkish;
            var cm = AppCurrency.Instance;

            PaperKind = DXPaperKind.A4;
            Margins = new DXMargins(45, 45, 40, 40);

            var detail = new DetailBand { HeightF = 980f };
            Bands.Add(detail);

            float pageW = 737f; // A4 printable width (827 - 90)
            Color carbon = Color.FromArgb(14, 16, 22);
            Color crimson = Color.FromArgb(200, 16, 46);
            Color muted = Color.FromArgb(95, 102, 118);
            Color lightBg = Color.FromArgb(246, 247, 250);
            Color borderCol = Color.FromArgb(220, 224, 232);

            // Header Banner
            var hdrPanel = new XRPanel
            {
                BoundsF = new RectangleF(0, 0, pageW, 92),
                BackColor = carbon
            };
            hdrPanel.Controls.Add(new XRLabel
            {
                Text = "DRIVENOVA",
                BoundsF = new RectangleF(20, 14, 300, 34),
                Font = new DXFont("Bahnschrift", 22f, DXFontStyle.Bold),
                ForeColor = Color.White
            });
            hdrPanel.Controls.Add(new XRLabel
            {
                Text = tr ? "ARAÇ KİRALAMA SÖZLEŞMESİ VE FATURA" : "RENTAL CONTRACT & OFFICIAL INVOICE",
                BoundsF = new RectangleF(20, 52, 420, 22),
                Font = new DXFont("Segoe UI", 10f, DXFontStyle.Bold),
                ForeColor = Color.FromArgb(230, 80, 104)
            });
            hdrPanel.Controls.Add(new XRLabel
            {
                Text = $"{(tr ? "Sözleşme No" : "Contract No")}: #DNV-{rental.Id:D5}\n{(tr ? "Düzenleme Tarihi" : "Issue Date")}: {DateTime.Now:dd.MM.yyyy}",
                BoundsF = new RectangleF(pageW - 240, 20, 220, 52),
                Font = new DXFont("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(220, 226, 238),
                TextAlignment = TextAlignment.MiddleRight,
                Multiline = true
            });
            detail.Controls.Add(hdrPanel);

            // Crimson Accent Strip
            detail.Controls.Add(new XRPanel
            {
                BoundsF = new RectangleF(0, 92, pageW, 5),
                BackColor = crimson
            });

            // Two-column Info Cards (Customer + Vehicle)
            float y = 114f;
            float colW = (pageW - 18f) / 2f;

            string custName = rental.Customer?.GetDisplayName() ?? "-";
            string custId = rental.Customer?.NationalIdOrPassport ?? "-";
            string custPhone = rental.Customer?.Phone ?? "-";
            string custEmail = rental.Customer?.Email ?? "-";
            string custLic = rental.Customer?.LicenseNumber ?? "-";

            var custCard = BuildInfoBox(
                tr ? "MÜŞTERİ BİLGİLERİ" : "CUSTOMER DETAILS",
                $"{(tr ? "Ad / Ünvan" : "Name")}: {custName}\n" +
                $"{(tr ? "TC / Pasaport" : "ID / Passport")}: {custId}\n" +
                $"{(tr ? "Telefon" : "Phone")}: {custPhone}\n" +
                $"E-mail: {custEmail}\n" +
                $"{(tr ? "Ehliyet No" : "License No")}: {custLic}",
                0, y, colW, 148, lightBg, borderCol, crimson);
            detail.Controls.Add(custCard);

            string brandModel = $"{rental.Vehicle?.CarModel?.Brand?.Name} {rental.Vehicle?.CarModel?.Name}".Trim();
            string plate = rental.Vehicle?.Plate ?? "-";
            string catName = rental.Vehicle?.Category?.Name ?? "-";
            string branchName = rental.Vehicle?.Branch?.Name ?? "-";

            var vehCard = BuildInfoBox(
                tr ? "ARAÇ VE TESLİMAT BİLGİLERİ" : "VEHICLE & RENTAL DETAILS",
                $"{(tr ? "Araç" : "Vehicle")}: {brandModel} ({rental.Vehicle?.Year})\n" +
                $"{(tr ? "Plaka" : "Plate")}: {plate}   |   {(tr ? "Sınıf" : "Category")}: {catName}\n" +
                $"{(tr ? "Şube" : "Branch")}: {branchName}\n" +
                $"{(tr ? "Alış / İade" : "Pickup / Return")}: {rental.PickupDate:dd.MM.yyyy} → {(rental.ActualReturnDate ?? rental.PlannedReturnDate):dd.MM.yyyy}\n" +
                $"{(tr ? "Km (Çıkış / Dönüş)" : "Mileage (Out / In)")}: {rental.StartKm:N0} km / {(rental.EndKm?.ToString("N0") ?? "-")} km",
                colW + 18f, y, colW, 148, lightBg, borderCol, crimson);
            detail.Controls.Add(vehCard);

            // Financial Breakdown Table
            y += 170f;
            detail.Controls.Add(new XRLabel
            {
                Text = tr ? "ÖDEME VE ÜCRET DÖKÜMÜ" : "FINANCIAL BREAKDOWN",
                BoundsF = new RectangleF(0, y, pageW, 24),
                Font = new DXFont("Segoe UI", 10.5f, DXFontStyle.Bold),
                ForeColor = carbon
            });
            y += 28f;

            int days = Math.Max(1, (int)Math.Ceiling(((rental.ActualReturnDate ?? rental.PlannedReturnDate).Date - rental.PickupDate.Date).TotalDays));
            decimal baseLine = rental.DailyRate * days;

            var tbl = new XRTable
            {
                BoundsF = new RectangleF(0, y, pageW, 160),
                Borders = BorderSide.All,
                BorderColor = borderCol
            };

            tbl.Rows.Add(MakeTableRow(
                tr ? "Açıklama" : "Description",
                tr ? "Miktar / Detay" : "Qty / Detail",
                tr ? "Tutar" : "Amount",
                carbon, Color.White, true));

            tbl.Rows.Add(MakeTableRow(
                tr ? $"Araç Kiralama ({brandModel} — {plate})" : $"Vehicle Rental ({brandModel} — {plate})",
                $"{days} × {cm.Format(rental.DailyRate)}",
                cm.Format(baseLine),
                Color.White, carbon, false));

            tbl.Rows.Add(MakeTableRow(
                tr ? "Ek Hizmetler (GPS, Bebek Koltuğu, Sigorta vb.)" : "Extra Services (GPS, Baby Seat, Insurance, etc.)",
                rental.ExtrasTotal > 0 ? (tr ? "Dahil" : "Included") : "-",
                cm.Format(rental.ExtrasTotal),
                lightBg, carbon, false));

            tbl.Rows.Add(MakeTableRow(
                tr ? "Gecikme / Ek Ücretler" : "Late Return / Additional Fees",
                rental.LateFee > 0 ? (tr ? "Uygulandı" : "Applied") : "-",
                cm.Format(rental.LateFee),
                Color.White, carbon, false));

            tbl.Rows.Add(MakeTableRow(
                tr ? $"GENEL TOPLAM ({cm.Code})" : $"GRAND TOTAL ({cm.Code})",
                tr ? $"Durum: {rental.Status}" : $"Status: {rental.Status}",
                cm.Format(rental.TotalAmount),
                Color.FromArgb(253, 236, 240), crimson, true));

            detail.Controls.Add(tbl);

            // Terms & Conditions
            y += 186f;
            detail.Controls.Add(new XRLabel
            {
                Text = tr ? "SÖZLEŞME KOŞULLARI" : "TERMS & CONDITIONS",
                BoundsF = new RectangleF(0, y, pageW, 22),
                Font = new DXFont("Segoe UI", 10f, DXFontStyle.Bold),
                ForeColor = carbon
            });
            y += 24f;

            string terms = tr
                ? "1. Kiracı, aracı teslim aldığı yakıt seviyesi ve kondisyonda iade etmeyi taahhüt eder.\n" +
                  "2. Planlanan iade tarihini aşan gecikmelerde günlük kira bedelinin 1.5 katı gecikme ücreti uygulanır.\n" +
                  "3. Araç yalnızca sözleşmede belirtilen sürücü(ler) tarafından kullanılabilir; trafik cezaları kiracıya aittir.\n" +
                  "4. Hasar veya kaza durumunda derhal DriveNova destek hattı bilgilendirilmeli ve resmi tutanak tutulmalıdır."
                : "1. The renter agrees to return the vehicle in the same condition and fuel level as delivered.\n" +
                  "2. Late returns beyond the planned return date incur a penalty of 1.5x the daily rental rate per extra day.\n" +
                  "3. Only authorized driver(s) listed on this contract may operate the vehicle; traffic fines are the renter's responsibility.\n" +
                  "4. In the event of damage or an accident, DriveNova support must be notified immediately with an official report.";

            detail.Controls.Add(new XRLabel
            {
                Text = terms,
                BoundsF = new RectangleF(0, y, pageW, 104),
                Font = new DXFont("Segoe UI", 8.5f),
                ForeColor = muted,
                Multiline = true,
                Padding = new PaddingInfo(10, 10, 8, 8),
                BackColor = lightBg,
                Borders = BorderSide.All,
                BorderColor = borderCol
            });

            // Signature Section
            y += 136f;
            detail.Controls.Add(new XRLabel
            {
                Text = tr
                    ? $"KİRACI İMZASI\n\n\n_______________________________\n{custName}"
                    : $"CUSTOMER SIGNATURE\n\n\n_______________________________\n{custName}",
                BoundsF = new RectangleF(20, y, 280, 90),
                Font = new DXFont("Segoe UI", 9f, DXFontStyle.Bold),
                ForeColor = carbon,
                Multiline = true
            });

            detail.Controls.Add(new XRLabel
            {
                Text = tr
                    ? $"DRIVENOVA YETKİLİ İMZASI\n\n\n_______________________________\n{rental.User?.FullName ?? "DriveNova Agent"}"
                    : $"AUTHORIZED AGENT SIGNATURE\n\n\n_______________________________\n{rental.User?.FullName ?? "DriveNova Agent"}",
                BoundsF = new RectangleF(pageW - 300, y, 280, 90),
                Font = new DXFont("Segoe UI", 9f, DXFontStyle.Bold),
                ForeColor = carbon,
                TextAlignment = TextAlignment.TopRight,
                Multiline = true
            });

            // Footer note
            detail.Controls.Add(new XRLabel
            {
                Text = $"DriveNova Rent a Car Automation  •  {(tr ? "Otomatik oluşturulmuş resmi belge" : "System-generated official document")}  •  {DateTime.Now:yyyy-MM-dd HH:mm}",
                BoundsF = new RectangleF(0, y + 110, pageW, 20),
                Font = new DXFont("Segoe UI", 8f, DXFontStyle.Italic),
                ForeColor = muted,
                TextAlignment = TextAlignment.MiddleCenter
            });
        }

        private static XRPanel BuildInfoBox(string header, string body, float x, float y, float w, float h, Color bg, Color border, Color accent)
        {
            var p = new XRPanel
            {
                BoundsF = new RectangleF(x, y, w, h),
                BackColor = bg,
                Borders = BorderSide.All,
                BorderColor = border
            };
            p.Controls.Add(new XRLabel
            {
                Text = header,
                BoundsF = new RectangleF(12, 10, w - 24, 20),
                Font = new DXFont("Segoe UI", 9f, DXFontStyle.Bold),
                ForeColor = accent,
                Borders = BorderSide.None
            });
            p.Controls.Add(new XRLabel
            {
                Text = body,
                BoundsF = new RectangleF(12, 34, w - 24, h - 42),
                Font = new DXFont("Segoe UI", 9f),
                ForeColor = Color.FromArgb(30, 34, 46),
                Multiline = true,
                Borders = BorderSide.None
            });
            return p;
        }

        private static XRTableRow MakeTableRow(string c1, string c2, string c3, Color bg, Color fg, bool bold)
        {
            var row = new XRTableRow { HeightF = 32f };
            var font = new DXFont("Segoe UI", bold ? 9.5f : 9f, bold ? DXFontStyle.Bold : DXFontStyle.Regular);

            row.Cells.Add(new XRTableCell { Text = c1, Weight = 3.2, BackColor = bg, ForeColor = fg, Font = font, Padding = new PaddingInfo(10, 6, 4, 4), TextAlignment = TextAlignment.MiddleLeft });
            row.Cells.Add(new XRTableCell { Text = c2, Weight = 1.6, BackColor = bg, ForeColor = fg, Font = font, Padding = new PaddingInfo(6, 6, 4, 4), TextAlignment = TextAlignment.MiddleCenter });
            row.Cells.Add(new XRTableCell { Text = c3, Weight = 1.4, BackColor = bg, ForeColor = fg, Font = font, Padding = new PaddingInfo(6, 10, 4, 4), TextAlignment = TextAlignment.MiddleRight });
            return row;
        }
    }
}
