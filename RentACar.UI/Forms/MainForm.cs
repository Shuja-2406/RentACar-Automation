using DevExpress.Utils;
using DevExpress.Utils.Animation;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using RentACar.AI.Services;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;
using RentACar.UI.Controls;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Forms
{
    public class MainForm : XtraForm, ILocalizable
    {
        private readonly AppServices _services;
        private readonly IAiService _ai;
        private readonly User _currentUser;
        private DashboardOverviewControl _dashboardCtrl = null!;
        private FleetControl _fleetCtrl = null!;
        private NewRentalWizardControl _wizardCtrl = null!;
        private VehicleReturnControl _returnCtrl = null!;

        private readonly DriveSidebar _sidebar;
        private readonly DriveSidebar.SidebarGroupHeader _grpOperations;
        private readonly DriveSidebar.SidebarGroupHeader _grpManagement;
        private readonly DriveSidebar.SidebarGroupHeader _grpInsights;

        private readonly DriveSidebar.SidebarEntry _navDashboard;
        private readonly DriveSidebar.SidebarEntry _navFleet;
        private readonly DriveSidebar.SidebarEntry _navCustomers;
        private readonly DriveSidebar.SidebarEntry _navReservations;
        private readonly DriveSidebar.SidebarEntry _navNewRental;
        private readonly DriveSidebar.SidebarEntry _navReturns;
        private readonly DriveSidebar.SidebarEntry _navPayments;
        private readonly DriveSidebar.SidebarEntry _navMaintenance;
        private readonly DriveSidebar.SidebarEntry _navReports;
        private readonly DriveSidebar.SidebarEntry _navAi;
        private readonly DriveSidebar.SidebarEntry _navLookups;
        private readonly DriveSidebar.SidebarEntry _navUsers;

        private readonly BufferedPanel _commandBar;
        private readonly LabelControl _lblActiveSection;
        private readonly DriveButton _btnThemeMenu;
        private readonly DriveButton _btnLangToggle;
        private readonly DriveButton _btnCurrencyToggle;
        private readonly DriveButton _btnFullscreen;
        private readonly LabelControl _lblUserPill;
        private readonly ContextMenuStrip _themeContextMenu;

        private readonly NavigationFrame _navFrame;
        private readonly AlertControl _alertControl;
        private readonly Dictionary<string, NavigationPage> _pages = new();
        private string _activeKey = "dashboard";
        private bool _isFullscreen;
        private FormWindowState _prevWindowState = FormWindowState.Normal;
        private Rectangle _prevBounds;

        public MainForm(AppServices services, IAiService ai, User currentUser)
        {
            _services = services;
            _ai = ai;
            _currentUser = currentUser;

            FormBorderStyle = FormBorderStyle.Sizable;
            ControlBox = true;
            MinimizeBox = true;
            MaximizeBox = true;
            KeyPreview = true;
            Size = new Size(1440, 880);
            MinimumSize = new Size(1120, 700);
            StartPosition = FormStartPosition.CenterScreen;

            KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.F11)
                {
                    ToggleFullscreen();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Escape && _isFullscreen)
                {
                    ToggleFullscreen();
                    e.Handled = true;
                }
            };

            _sidebar = new DriveSidebar();
            _sidebar.ItemSelected += (_, key) => NavigateTo(key);

            _grpOperations = _sidebar.AddGroup("OPERATIONS");
            _navDashboard = _sidebar.AddItem("dashboard", "Dashboard", "svgimages/business%20objects/bo_dashboard.svg");
            _navNewRental = _sidebar.AddItem("new_rental", "New Rental", "svgimages/dashboards/addcalculatedfield.svg");
            _navReturns = _sidebar.AddItem("returns", "Vehicle Return", "svgimages/dashboards/automaticupdates.svg");
            _navReservations = _sidebar.AddItem("reservations", "Reservations", "svgimages/scheduling/calendar.svg");

            _grpManagement = _sidebar.AddGroup("MANAGEMENT");
            _navFleet = _sidebar.AddItem("fleet", "Fleet & Vehicles", "svgimages/dashboards/cards.svg");
            _navCustomers = _sidebar.AddItem("customers", "Customers", "svgimages/business%20objects/bo_customer.svg");
            _navMaintenance = _sidebar.AddItem("maintenance", "Maintenance", "svgimages/dashboards/changechartseriestype.svg");
            _navLookups = _sidebar.AddItem("lookups", "Lookups", "svgimages/dashboards/autofittogrid.svg");
            _navUsers = _sidebar.AddItem("users", "Users", "svgimages/business%20objects/bo_user.svg");
            _navUsers.Visible = _currentUser.Role == UserRole.Admin;

            _grpInsights = _sidebar.AddGroup("INSIGHTS");
            _navPayments = _sidebar.AddItem("payments", "Payments", "svgimages/business%20objects/bo_kpi_scorecard.svg");
            _navReports = _sidebar.AddItem("reports", "Reports", "svgimages/export/exporttopdf.svg");
            _navAi = _sidebar.AddItem("ai", "AI Assistant", "svgimages/dashboards/chart.svg");

            // Always-visible sleek top command bar
            _commandBar = new BufferedPanel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(24, 10, 20, 10) };
            _commandBar.Paint += (_, e) =>
            {
                using var bg = new SolidBrush(DriveNovaTheme.SurfaceColor);
                e.Graphics.FillRectangle(bg, _commandBar.ClientRectangle);
                using var border = new Pen(DriveNovaTheme.BorderColor, 1f);
                e.Graphics.DrawLine(border, 0, _commandBar.Height - 1, _commandBar.Width, _commandBar.Height - 1);
            };

            _lblActiveSection = new LabelControl
            {
                Dock = DockStyle.Left,
                AutoSizeMode = LabelAutoSizeMode.Horizontal,
                Padding = new Padding(0, 8, 0, 0)
            };
            _lblActiveSection.Appearance.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            _lblActiveSection.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

            var rightBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft,
                BackColor = Color.Transparent,
                Padding = new Padding(0)
            };

            _btnFullscreen = new DriveButton
            {
                Size = new Size(42, 36),
                CornerRadius = 9,
                ButtonStyle = DriveButtonStyle.Secondary,
                Text = "⛶",
                Margin = new Padding(8, 0, 0, 0)
            };
            _btnFullscreen.Click += (_, _) => ToggleFullscreen();

            _lblUserPill = new LabelControl
            {
                AutoSizeMode = LabelAutoSizeMode.Horizontal,
                Padding = new Padding(12, 9, 12, 7),
                Margin = new Padding(10, 0, 0, 0),
                Text = $"{_currentUser.FullName} · {_currentUser.Role}"
            };
            _lblUserPill.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

            _themeContextMenu = new ContextMenuStrip
            {
                ShowImageMargin = false,
                Font = new Font("Segoe UI", 9.5f)
            };

            _btnThemeMenu = new DriveButton
            {
                Size = new Size(126, 36),
                CornerRadius = 9,
                ButtonStyle = DriveButtonStyle.Secondary,
                Margin = new Padding(8, 0, 0, 0)
            };
            _btnThemeMenu.Click += (_, _) =>
            {
                PopulateThemeMenu();
                _themeContextMenu.Show(_btnThemeMenu, new Point(0, _btnThemeMenu.Height + 2));
            };

            _btnLangToggle = new DriveButton
            {
                Size = new Size(100, 36),
                CornerRadius = 9,
                ButtonStyle = DriveButtonStyle.Secondary,
                Margin = new Padding(8, 0, 0, 0)
            };
            _btnLangToggle.Click += (_, _) => LanguageManager.Instance.ToggleLanguage();

            _btnCurrencyToggle = new DriveButton
            {
                Size = new Size(86, 36),
                CornerRadius = 9,
                ButtonStyle = DriveButtonStyle.Secondary,
                Margin = new Padding(8, 0, 0, 0)
            };
            _btnCurrencyToggle.Click += (_, _) => AppCurrency.Instance.ToggleCurrency();

            rightBar.Controls.Add(_btnFullscreen);
            rightBar.Controls.Add(_lblUserPill);
            rightBar.Controls.Add(_btnThemeMenu);
            rightBar.Controls.Add(_btnLangToggle);
            rightBar.Controls.Add(_btnCurrencyToggle);

            _commandBar.Controls.Add(rightBar);
            _commandBar.Controls.Add(_lblActiveSection);

            _navFrame = new NavigationFrame
            {
                Dock = DockStyle.Fill,
                AllowTransitionAnimation = DefaultBoolean.True,
                TransitionType = Transitions.SlideFade
            };

            var contentHost = new Panel { Dock = DockStyle.Fill };
            contentHost.Controls.Add(_navFrame);
            contentHost.Controls.Add(_commandBar);

            Controls.Add(contentHost);
            Controls.Add(_sidebar);

            _alertControl = new AlertControl { AutoFormDelay = 5500 };

            RegisterPages();
            NavigateTo("dashboard");

            LanguageManager.Instance.LanguageChanged += OnLanguageChanged;
            AppCurrency.Instance.CurrencyChanged += OnCurrencyChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            ApplyShellTheme();
            ApplyLanguage();
            UpdateCurrencyButton();
            MotionHelper.FadeIn(this, 240);

            Shown += async (_, _) => await ShowStartupAlertsAsync();
        }

        private void ToggleFullscreen()
        {
            if (!_isFullscreen)
            {
                _prevWindowState = WindowState;
                _prevBounds = Bounds;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
                _isFullscreen = true;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = _prevWindowState;
                if (_prevWindowState == FormWindowState.Normal && _prevBounds.Width > 0)
                    Bounds = _prevBounds;
                _isFullscreen = false;
            }
        }

        private void PopulateThemeMenu()
        {
            var lm = LanguageManager.Instance;
            _themeContextMenu.Items.Clear();
            _themeContextMenu.BackColor = DriveNovaTheme.SurfaceColor;
            _themeContextMenu.ForeColor = DriveNovaTheme.TextColor;

            foreach (ThemePreset preset in Enum.GetValues<ThemePreset>())
            {
                var p = preset;
                var key = p switch
                {
                    ThemePreset.CarbonRoyalRed => "Theme_CarbonRed",
                    ThemePreset.RoyalPurpleGold => "Theme_Royal",
                    ThemePreset.MidnightBlueAmber => "Theme_Midnight",
                    ThemePreset.EmeraldYellow => "Theme_Emerald",
                    _ => "Theme_CarbonRed"
                };
                var item = new ToolStripMenuItem(lm.Get(key))
                {
                    Checked = DriveNovaTheme.CurrentPreset == p,
                    BackColor = DriveNovaTheme.SurfaceColor,
                    ForeColor = DriveNovaTheme.TextColor
                };
                item.Click += (_, _) => DriveNovaTheme.SetPreset(p);
                _themeContextMenu.Items.Add(item);
            }

            _themeContextMenu.Items.Add(new ToolStripSeparator());
            var darkItem = new ToolStripMenuItem(lm.Get("Theme_DarkMode"))
            {
                Checked = DriveNovaTheme.IsDark,
                BackColor = DriveNovaTheme.SurfaceColor,
                ForeColor = DriveNovaTheme.TextColor
            };
            darkItem.Click += (_, _) => DriveNovaTheme.ToggleDark();
            _themeContextMenu.Items.Add(darkItem);
        }

        private void RegisterPages()
        {
            _dashboardCtrl = new DashboardOverviewControl(_services, _currentUser.FullName, NavigateTo);
            _fleetCtrl = new FleetControl(_services, _ai);
            _wizardCtrl = new NewRentalWizardControl(_services, _currentUser.Id);
            _returnCtrl = new VehicleReturnControl(_services, _ai);
            var aiCtrl = new AiAssistantControl(_services, _ai);

            void OpenWizardForVehicle(Vehicle v)
            {
                _wizardCtrl.PreselectVehicle(v);
                NavigateTo("new_rental");
            }

            _fleetCtrl.RentVehicleRequested += (_, v) => OpenWizardForVehicle(v);
            aiCtrl.RentVehicleRequested += (_, v) => OpenWizardForVehicle(v);

            _wizardCtrl.RentalCreated += async (_, r) =>
            {
                await _dashboardCtrl.RefreshAsync();
                await _fleetCtrl.LoadDataAsync();
                await _returnCtrl.LoadDataAsync();
                _alertControl.Show(this, LanguageManager.Instance.Get("Menu_NewRental"), $"#{r.Id} — {AppCurrency.Instance.Format(r.TotalAmount)}");
            };

            _returnCtrl.ReturnCompleted += async (_, res) =>
            {
                await _dashboardCtrl.RefreshAsync();
                await _fleetCtrl.LoadDataAsync();
                _alertControl.Show(this, LanguageManager.Instance.Get("Menu_Returns"), $"{res.Rental.Vehicle.Plate}");
            };

            AddPage("dashboard", _dashboardCtrl);
            AddPage("fleet", _fleetCtrl);
            AddPage("customers", new CustomersControl(_services));
            AddPage("reservations", new ReservationsControl(_services));
            AddPage("new_rental", _wizardCtrl);
            AddPage("returns", _returnCtrl);
            AddPage("payments", new PaymentsControl(_services));
            AddPage("maintenance", new MaintenanceControl(_services));
            AddPage("ai", aiCtrl);
            AddPage("lookups", new LookupsControl(_services));
            AddPage("users", new UsersControl(_services, _currentUser.Id));
            AddPage("reports", CreateModulePlaceholder("Menu_Reports"));
        }

        private void AddPage(string key, Control content)
        {
            var page = new NavigationPage();
            content.Dock = DockStyle.Fill;
            page.Controls.Add(content);
            _navFrame.Pages.Add(page);
            _pages[key] = page;
        }

        private static Control CreateModulePlaceholder(string resourceKey)
        {
            var panel = new PanelControl { BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
            var lbl = new LabelControl
            {
                Tag = resourceKey,
                Text = LanguageManager.Instance.Get(resourceKey),
                Location = new Point(32, 28),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 700
            };
            lbl.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 24f, FontStyle.Bold);
            lbl.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

            var sub = new LabelControl
            {
                Tag = "Page_Soon_Sub",
                Text = LanguageManager.Instance.Get("Page_Soon_Sub"),
                Location = new Point(34, 78),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 700
            };
            sub.Appearance.Font = new Font("Segoe UI", 10f);
            sub.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;

            panel.Controls.AddRange(new Control[] { lbl, sub });
            return panel;
        }

        public void NavigateTo(string key)
        {
            if (_pages.TryGetValue(key, out var page))
            {
                _activeKey = key;
                _navFrame.SelectedPage = page;
                _sidebar.SelectKey(key);
                _lblActiveSection.Text = _sidebar.GetText(key) ?? string.Empty;
            }
        }

        private void OnThemeChanged(object? sender, EventArgs e) => ApplyShellTheme();
        private void OnCurrencyChanged(object? sender, EventArgs e) => UpdateCurrencyButton();

        private void UpdateCurrencyButton()
        {
            _btnCurrencyToggle.Text = AppCurrency.Instance.IsUsd ? "$ USD" : "₺ TRY";
            _btnCurrencyToggle.FitWidth(84, 32);
        }

        private void ApplyShellTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            _commandBar.Invalidate();
            _lblActiveSection.Appearance.ForeColor = DriveNovaTheme.TextColor;
            _lblUserPill.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
            _btnThemeMenu.Invalidate();
            _btnLangToggle.Invalidate();
            _btnCurrencyToggle.Invalidate();
            _btnFullscreen.Invalidate();
        }

        private void OnLanguageChanged(object? sender, EventArgs e) => ApplyLanguage();

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            Text = lm.Get("AppTitle");
            _grpOperations.Text = lm.Get("Menu_GroupOperations");
            _grpManagement.Text = lm.Get("Menu_GroupManagement");
            _grpInsights.Text = lm.Get("Menu_GroupInsights");

            _navDashboard.Text = lm.Get("Menu_Dashboard");
            _navFleet.Text = lm.Get("Menu_Fleet");
            _navCustomers.Text = lm.Get("Menu_Customers");
            _navReservations.Text = lm.Get("Menu_Reservations");
            _navNewRental.Text = lm.Get("Menu_NewRental");
            _navReturns.Text = lm.Get("Menu_Returns");
            _navPayments.Text = lm.Get("Menu_Payments");
            _navMaintenance.Text = lm.Get("Menu_Maintenance");
            _navReports.Text = lm.Get("Menu_Reports");
            _navAi.Text = lm.Get("Menu_AiAssistant");
            _navLookups.Text = lm.Get("Menu_Lookups");
            _navUsers.Text = lm.Get("Menu_Users");

            _btnLangToggle.Text = lm.IsTurkish ? "English" : "Türkçe";
            _btnLangToggle.FitWidth(96, 36);
            _btnThemeMenu.Text = lm.Get("Btn_Theme") + " ▾";
            _btnThemeMenu.FitWidth(116, 36);
            _lblActiveSection.Text = _sidebar.GetText(_activeKey) ?? string.Empty;

            foreach (var page in _pages.Values)
            {
                foreach (Control c in page.Controls)
                {
                    if (c is ILocalizable loc)
                        loc.ApplyLanguage();
                    else if (c is PanelControl p)
                    {
                        foreach (Control child in p.Controls)
                            if (child is LabelControl lbl && lbl.Tag is string rk)
                                lbl.Text = lm.Get(rk);
                    }
                }
            }
        }

        private async Task ShowStartupAlertsAsync()
        {
            try
            {
                var expiring = await _services.CreateVehicleService().GetExpiringAlertsAsync(15);
                if (expiring.Count > 0)
                {
                    var lm = LanguageManager.Instance;
                    _alertControl.Show(this,
                        lm.Get("Dash_InsuranceAlertTitle"),
                        lm.Get("Dash_InsuranceAlertBody", expiring.Count));
                }
            }
            catch
            {
                // Ignore startup alert error
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _themeContextMenu.Dispose();
                LanguageManager.Instance.LanguageChanged -= OnLanguageChanged;
                AppCurrency.Instance.CurrencyChanged -= OnCurrencyChanged;
                DriveNovaTheme.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }
    }
}
