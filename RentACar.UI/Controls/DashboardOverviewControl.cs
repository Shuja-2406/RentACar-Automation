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
        private readonly LabelControl _lblWelcome;
        private readonly Panel _cardsPanel;
        private readonly KpiCard _cardTotal;
        private readonly KpiCard _cardAvailable;
        private readonly KpiCard _cardRented;
        private readonly KpiCard _cardRevenue;
        private readonly KpiCard _cardOverdue;

        public DashboardOverviewControl(AppServices services, string userFullName)
        {
            _services = services;
            _userFullName = userFullName;
            Dock = DockStyle.Fill;
            Padding = new Padding(24);

            _lblWelcome = new LabelControl
            {
                Location = new Point(24, 20),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(800, 42)
            };
            _lblWelcome.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 24f, FontStyle.Bold);

            _cardsPanel = new Panel
            {
                Location = new Point(24, 78),
                Size = new Size(1060, 140),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _cardTotal = new KpiCard(DriveNovaTheme.PrimaryPurple, 0);
            _cardAvailable = new KpiCard(DriveNovaTheme.StatusAvailable, 212);
            _cardRented = new KpiCard(DriveNovaTheme.StatusRented, 424);
            _cardRevenue = new KpiCard(DriveNovaTheme.AccentGold, 636);
            _cardOverdue = new KpiCard(DriveNovaTheme.StatusOverdue, 848);

            _cardsPanel.Controls.AddRange(new Control[]
            {
                _cardTotal, _cardAvailable, _cardRented, _cardRevenue, _cardOverdue
            });

            Controls.AddRange(new Control[] { _lblWelcome, _cardsPanel });
            LanguageManager.Instance.LanguageChanged += OnLangChanged;
            ApplyLanguage();
            Load += async (_, _) => await RefreshAsync();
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
                LanguageManager.Instance.LanguageChanged -= OnLangChanged;
            base.Dispose(disposing);
        }

        private sealed class KpiCard : PanelControl
        {
            private readonly Panel _accentBar;
            private readonly LabelControl _lblTitle;
            private readonly LabelControl _lblValue;

            public KpiCard(Color accent, int x)
            {
                Location = new Point(x, 0);
                Size = new Size(198, 126);
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;

                _accentBar = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 5,
                    BackColor = accent
                };

                _lblTitle = new LabelControl
                {
                    Location = new Point(16, 20),
                    AutoSizeMode = LabelAutoSizeMode.None,
                    Size = new Size(166, 22)
                };
                _lblTitle.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

                _lblValue = new LabelControl
                {
                    Text = "0",
                    Location = new Point(16, 52),
                    AutoSizeMode = LabelAutoSizeMode.None,
                    Size = new Size(166, 48)
                };
                _lblValue.Appearance.Font = new Font("Bahnschrift SemiBold", 22f, FontStyle.Bold);
                _lblValue.Appearance.ForeColor = accent == DriveNovaTheme.AccentGold
                    ? DriveNovaTheme.PrimaryPurple
                    : accent;

                Controls.AddRange(new Control[] { _lblValue, _lblTitle, _accentBar });
            }

            public void SetTitle(string title) => _lblTitle.Text = title;

            public async Task AnimateIntAsync(int target)
            {
                const int steps = 12;
                for (int i = 1; i <= steps; i++)
                {
                    _lblValue.Text = ((int)Math.Round(target * (i / (double)steps))).ToString("N0", LanguageManager.Instance.CurrentCulture);
                    await Task.Delay(18);
                }
            }

            public async Task AnimateCurrencyAsync(decimal target)
            {
                const int steps = 12;
                for (int i = 1; i <= steps; i++)
                {
                    decimal val = target * (i / (decimal)steps);
                    _lblValue.Text = $"₺{val:N0}";
                    await Task.Delay(18);
                }
            }
        }
    }
}
