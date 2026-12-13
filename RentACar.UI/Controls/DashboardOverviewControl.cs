using System.Drawing.Drawing2D;
using DevExpress.XtraEditors;
using RentACar.Business.Services;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class DashboardOverviewControl : XtraUserControl, ILocalizable
    {
        private readonly AppServices _services;
        private readonly string _userFullName;
        private readonly Action<string> _navigate;

        private readonly Panel _heroPanel;
        private readonly LabelControl _lblWelcome;
        private readonly LabelControl _lblHeroSub;
        private readonly SimpleButton _btnBrowseFleet;
        private readonly SimpleButton _btnNewRental;

        private readonly TableLayoutPanel _kpiRow;
        private readonly KpiCard _cardTotal;
        private readonly KpiCard _cardAvailable;
        private readonly KpiCard _cardRented;
        private readonly KpiCard _cardRevenue;
        private readonly KpiCard _cardOverdue;

        public DashboardOverviewControl(AppServices services, string userFullName, Action<string> navigate)
        {
            _services = services;
            _userFullName = userFullName;
            _navigate = navigate;

            Dock = DockStyle.Fill;
            Padding = new Padding(24, 18, 24, 24);
            DoubleBuffered = true;

            _heroPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 200,
                Padding = new Padding(28, 24, 28, 24)
            };
            _heroPanel.Paint += PaintHero;
            _heroPanel.Resize += (_, _) => DriveNovaTheme.ApplyRoundedRegion(_heroPanel, 16);

            _lblWelcome = new LabelControl
            {
                Location = new Point(30, 32),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(760, 46)
            };
            _lblWelcome.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 28f, FontStyle.Bold);
            _lblWelcome.Appearance.ForeColor = Color.White;
            _lblWelcome.Appearance.BackColor = Color.Transparent;

            _lblHeroSub = new LabelControl
            {
                Location = new Point(32, 82),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(680, 26)
            };
            _lblHeroSub.Appearance.Font = new Font("Segoe UI", 10.5f);
            _lblHeroSub.Appearance.ForeColor = Color.FromArgb(228, 220, 245);
            _lblHeroSub.Appearance.BackColor = Color.Transparent;

            _btnBrowseFleet = new SimpleButton
            {
                Location = new Point(32, 128),
                Size = new Size(172, 40)
            };
            _btnBrowseFleet.Click += (_, _) => _navigate("fleet");

            _btnNewRental = new SimpleButton
            {
                Location = new Point(216, 128),
                Size = new Size(172, 40)
            };
            _btnNewRental.Click += (_, _) => _navigate("new_rental");

            _heroPanel.Controls.AddRange(new Control[]
            {
                _lblWelcome, _lblHeroSub, _btnBrowseFleet, _btnNewRental
            });

            _kpiRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 148,
                ColumnCount = 5,
                RowCount = 1,
                Padding = new Padding(0, 18, 0, 0)
            };
            for (int i = 0; i < 5; i++)
                _kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            _kpiRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _cardTotal = new KpiCard(() => DriveNovaTheme.Palette.Primary);
            _cardAvailable = new KpiCard(() => DriveNovaTheme.StatusAvailable);
            _cardRented = new KpiCard(() => DriveNovaTheme.StatusRented);
            _cardRevenue = new KpiCard(() => DriveNovaTheme.Palette.Accent);
            _cardOverdue = new KpiCard(() => DriveNovaTheme.StatusOverdue);

            _kpiRow.Controls.Add(_cardTotal, 0, 0);
            _kpiRow.Controls.Add(_cardAvailable, 1, 0);
            _kpiRow.Controls.Add(_cardRented, 2, 0);
            _kpiRow.Controls.Add(_cardRevenue, 3, 0);
            _kpiRow.Controls.Add(_cardOverdue, 4, 0);

            Controls.Add(_kpiRow);
            Controls.Add(_heroPanel);

            LanguageManager.Instance.LanguageChanged += OnLangChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            ApplyTheme();
            ApplyLanguage();
            Load += async (_, _) => await RefreshAsync();
        }

        private void PaintHero(object? sender, PaintEventArgs e)
        {
            var rect = _heroPanel.ClientRectangle;
            if (rect.Width <= 0 || rect.Height <= 0) return;

            var pal = DriveNovaTheme.Palette;
            var img = DriveNovaTheme.LoadAssetImage("hero_dashboard.jpg");
            if (img != null)
            {
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float scale = Math.Max((float)rect.Width / img.Width, (float)rect.Height / img.Height);
                int w = (int)(img.Width * scale);
                int h = (int)(img.Height * scale);
                e.Graphics.DrawImage(img, (rect.Width - w) / 2, (rect.Height - h) / 2, w, h);

                using var scrim = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(235, pal.PrimaryDeep),
                    Color.FromArgb(95, pal.Primary),
                    0f);
                e.Graphics.FillRectangle(scrim, rect);
            }
            else
            {
                using var brush = new LinearGradientBrush(rect, pal.PrimaryDeep, pal.Primary, 15f);
                e.Graphics.FillRectangle(brush, rect);
            }
        }

        private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

        private void ApplyTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            DriveNovaTheme.StyleGoldPrimaryButton(_btnBrowseFleet);
            DriveNovaTheme.StyleSecondaryButton(_btnNewRental);
            DriveNovaTheme.ApplyRoundedRegion(_btnBrowseFleet, 20);
            DriveNovaTheme.ApplyRoundedRegion(_btnNewRental, 20);

            _cardTotal.ApplyTheme();
            _cardAvailable.ApplyTheme();
            _cardRented.ApplyTheme();
            _cardRevenue.ApplyTheme();
            _cardOverdue.ApplyTheme();
            _heroPanel.Invalidate();
        }

        private void OnLangChanged(object? sender, EventArgs e)
        {
            ApplyLanguage();
            _ = RefreshAsync();
        }

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            _lblWelcome.Text = lm.Get("Dash_Welcome", _userFullName);
            _lblHeroSub.Text = lm.Get("Page_Dashboard_Sub");
            _btnBrowseFleet.Text = lm.Get("Menu_Fleet");
            _btnNewRental.Text = lm.Get("Menu_NewRental");
            _cardTotal.SetTitle(lm.Get("Dash_TotalFleet"));
            _cardAvailable.SetTitle(lm.Get("Dash_Available"));
            _cardRented.SetTitle(lm.Get("Dash_Rented"));
            _cardRevenue.SetTitle(lm.Get("Dash_MonthRevenue"));
            _cardOverdue.SetTitle(lm.Get("Dash_OverdueAlert"));
        }

        public async Task RefreshAsync()
        {
            try
            {
                var summary = await _services.CreateDashboardService().GetSummaryAsync();
                await Task.WhenAll(
                    _cardTotal.AnimateIntAsync(summary.TotalVehicles),
                    _cardAvailable.AnimateIntAsync(summary.AvailableVehicles),
                    _cardRented.AnimateIntAsync(summary.RentedVehicles),
                    _cardRevenue.AnimateCurrencyAsync(summary.MonthRevenue),
                    _cardOverdue.AnimateIntAsync(summary.OverdueRentalsCount));
            }
            catch
            {
                // Keep UI responsive if DB is temporarily unreachable
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                LanguageManager.Instance.LanguageChanged -= OnLangChanged;
                DriveNovaTheme.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }

        private sealed class KpiCard : Panel
        {
            private readonly Func<Color> _accentSelector;
            private readonly LabelControl _lblTitle;
            private readonly LabelControl _lblValue;

            public KpiCard(Func<Color> accentSelector)
            {
                _accentSelector = accentSelector;
                Dock = DockStyle.Fill;
                Margin = new Padding(0, 0, 12, 0);
                DoubleBuffered = true;

                _lblTitle = new LabelControl
                {
                    Location = new Point(18, 22),
                    AutoSizeMode = LabelAutoSizeMode.None,
                    Size = new Size(170, 22)
                };
                _lblTitle.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

                _lblValue = new LabelControl
                {
                    Text = "0",
                    Location = new Point(18, 56),
                    AutoSizeMode = LabelAutoSizeMode.None,
                    Size = new Size(170, 48)
                };
                _lblValue.Appearance.Font = new Font("Bahnschrift SemiBold", 24f, FontStyle.Bold);

                Controls.AddRange(new Control[] { _lblTitle, _lblValue });
                Paint += OnPaintCard;
                Resize += (_, _) => DriveNovaTheme.ApplyRoundedRegion(this, 12);
                ApplyTheme();
            }

            public void ApplyTheme()
            {
                BackColor = DriveNovaTheme.SurfaceColor;
                _lblTitle.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
                var acc = _accentSelector();
                _lblValue.Appearance.ForeColor = (acc == DriveNovaTheme.Palette.Accent && !DriveNovaTheme.IsDark)
                    ? DriveNovaTheme.Palette.Primary
                    : acc;
                Invalidate();
            }

            private void OnPaintCard(object? sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var acc = _accentSelector();
                using var barBrush = new SolidBrush(acc);
                e.Graphics.FillRectangle(barBrush, 0, 0, Width, 5);
                using var borderPen = new Pen(DriveNovaTheme.BorderColor, 1f);
                e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }

            public void SetTitle(string title) => _lblTitle.Text = title;

            public async Task AnimateIntAsync(int target)
            {
                const int steps = 12;
                for (int i = 1; i <= steps; i++)
                {
                    _lblValue.Text = ((int)Math.Round(target * (i / (double)steps))).ToString("N0", LanguageManager.Instance.CurrentCulture);
                    await Task.Delay(16);
                }
            }

            public async Task AnimateCurrencyAsync(decimal target)
            {
                const int steps = 12;
                for (int i = 1; i <= steps; i++)
                {
                    decimal val = target * (i / (decimal)steps);
                    _lblValue.Text = $"₺{val:N0}";
                    await Task.Delay(16);
                }
            }
        }
    }
}
