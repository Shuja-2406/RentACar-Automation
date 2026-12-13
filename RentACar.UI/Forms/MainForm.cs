using DevExpress.Utils.Animation;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;
using RentACar.UI.Controls;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Forms
{
    public class MainForm : FluentDesignForm, ILocalizable
    {
        private readonly AppServices _services;
        private readonly User _currentUser;

        private readonly AccordionControl _accordion;
        private readonly Panel _brandHeader;
        private readonly LabelControl _lblBrandTitle;
        private readonly LabelControl _lblBrandSub;

        private readonly AccordionControlElement _grpOperations;
        private readonly AccordionControlElement _grpManagement;
        private readonly AccordionControlElement _grpInsights;

        private readonly AccordionControlElement _navDashboard;
        private readonly AccordionControlElement _navFleet;
        private readonly AccordionControlElement _navCustomers;
        private readonly AccordionControlElement _navReservations;
        private readonly AccordionControlElement _navNewRental;
        private readonly AccordionControlElement _navReturns;
        private readonly AccordionControlElement _navPayments;
        private readonly AccordionControlElement _navMaintenance;
        private readonly AccordionControlElement _navReports;
        private readonly AccordionControlElement _navAi;
        private readonly AccordionControlElement _navLookups;
        private readonly AccordionControlElement _navUsers;

        private readonly FluentDesignFormControl _topBar;
        private readonly BarButtonItem _btnLanguage;
        private readonly BarSubItem _menuTheme;
        private readonly BarCheckItem _chkDark;
        private readonly List<(BarCheckItem Item, ThemePreset Preset, string ResKey)> _presetItems = new();
        private readonly BarStaticItem _lblUserBadge;

        private readonly NavigationFrame _navFrame;
        private readonly AlertControl _alertControl;
        private readonly Dictionary<string, NavigationPage> _pages = new();

        public MainForm(AppServices services, User currentUser)
        {
            _services = services;
            _currentUser = currentUser;

            Size = new Size(1400, 860);
            MinimumSize = new Size(1120, 700);
            StartPosition = FormStartPosition.CenterScreen;
            EnableAcrylicAccent = true;

            _topBar = new FluentDesignFormControl { Dock = DockStyle.Top };
            _btnLanguage = new BarButtonItem();
            _menuTheme = new BarSubItem();
            _chkDark = new BarCheckItem { Checked = DriveNovaTheme.IsDark };
            _lblUserBadge = new BarStaticItem
            {
                Caption = $"{_currentUser.FullName} ({_currentUser.Role})"
            };

            _btnLanguage.ItemClick += (_, _) => LanguageManager.Instance.ToggleLanguage();
            _chkDark.CheckedChanged += (_, _) =>
            {
                if (_chkDark.Checked != DriveNovaTheme.IsDark)
                    DriveNovaTheme.ToggleDark();
            };

            var barManager = new BarManager { Form = this };
            barManager.Items.AddRange(new BarItem[] { _btnLanguage, _menuTheme, _chkDark, _lblUserBadge });

            foreach (ThemePreset preset in Enum.GetValues<ThemePreset>())
            {
                var p = preset;
                var resKey = p switch
                {
                    ThemePreset.CarbonRoyalRed => "Theme_CarbonRed",
                    ThemePreset.RoyalPurpleGold => "Theme_Royal",
                    ThemePreset.MidnightBlueAmber => "Theme_Midnight",
                    ThemePreset.EmeraldYellow => "Theme_Emerald",
                    _ => "Theme_CarbonRed"
                };
                var item = new BarCheckItem { Checked = DriveNovaTheme.CurrentPreset == p };
                item.ItemClick += (_, _) =>
                {
                    DriveNovaTheme.SetPreset(p);
                    SyncThemeChecks();
                };
                barManager.Items.Add(item);
                _menuTheme.AddItem(item);
                _presetItems.Add((item, p, resKey));
            }
            _menuTheme.AddItem(_chkDark).BeginGroup = true;

            _topBar.Manager = barManager;
            _topBar.Items.Add(_lblUserBadge);
            _topBar.Items.Add(_btnLanguage);
            _topBar.Items.Add(_menuTheme);

            _accordion = new AccordionControl
            {
                Dock = DockStyle.Left,
                Width = 250,
                ViewType = AccordionControlViewType.HamburgerMenu,
                AllowItemSelection = true,
                ScrollBarMode = ScrollBarMode.Auto
            };

            _brandHeader = new Panel { Dock = DockStyle.Top, Height = 72, Padding = new Padding(18, 12, 12, 8) };
            _brandHeader.Paint += (_, e) => DriveNovaTheme.PaintCarbonSurface(e.Graphics, _brandHeader.ClientRectangle, addCrimsonEdgeGlow: true);

            _lblBrandTitle = new LabelControl { Text = "DRIVENOVA", Location = new Point(18, 12), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(210, 30) };
            _lblBrandTitle.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 21f, FontStyle.Bold);
            _lblBrandTitle.Appearance.BackColor = Color.Transparent;

            _lblBrandSub = new LabelControl { Text = "CARBON · ROYAL EDITION", Location = new Point(20, 44), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(210, 16) };
            _lblBrandSub.Appearance.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            _lblBrandSub.Appearance.BackColor = Color.Transparent;
            _brandHeader.Controls.AddRange(new Control[] { _lblBrandTitle, _lblBrandSub });

            _grpOperations = new AccordionControlElement { Style = ElementStyle.Group, Expanded = true };
            _grpManagement = new AccordionControlElement { Style = ElementStyle.Group, Expanded = true };
            _grpInsights = new AccordionControlElement { Style = ElementStyle.Group, Expanded = true };

            _navDashboard = MakeNavItem("dashboard", "svgimages/business%20objects/bo_dashboard.svg");
            _navNewRental = MakeNavItem("new_rental", "svgimages/icon builder/actions_add.svg");
            _navReturns = MakeNavItem("returns", "svgimages/icon builder/actions_refresh.svg");
            _navReservations = MakeNavItem("reservations", "svgimages/scheduling/calendar.svg");

            _navFleet = MakeNavItem("fleet", "svgimages/dashboards/cards.svg");
            _navCustomers = MakeNavItem("customers", "svgimages/business%20objects/bo_customer.svg");
            _navMaintenance = MakeNavItem("maintenance", "svgimages/icon builder/actions_settings.svg");
            _navLookups = MakeNavItem("lookups", "svgimages/dashboards/grid.svg");
            _navUsers = MakeNavItem("users", "svgimages/business%20objects/bo_user.svg");
            _navUsers.Visible = _currentUser.Role == UserRole.Admin;

            _navPayments = MakeNavItem("payments", "svgimages/business%20objects/bo_kpi_scorecard.svg");
            _navReports = MakeNavItem("reports", "svgimages/export/exporttopdf.svg");
            _navAi = MakeNavItem("ai", "svgimages/dashboards/chart.svg");

            _grpOperations.Elements.AddRange(new[] { _navDashboard, _navNewRental, _navReturns, _navReservations });
            _grpManagement.Elements.AddRange(new[] { _navFleet, _navCustomers, _navMaintenance, _navLookups, _navUsers });
            _grpInsights.Elements.AddRange(new[] { _navPayments, _navReports, _navAi });

            _accordion.Elements.AddRange(new[] { _grpOperations, _grpManagement, _grpInsights });

            _navFrame = new NavigationFrame
            {
                Dock = DockStyle.Fill,
                AllowTransitionAnimation = DevExpress.Utils.DefaultBoolean.True,
                TransitionType = Transitions.SlideFade
            };

            var container = new FluentDesignFormContainer { Dock = DockStyle.Fill };
            container.Controls.Add(_navFrame);

            Controls.Add(container);
            Controls.Add(_accordion);
            _accordion.Controls.Add(_brandHeader);
            Controls.Add(_topBar);
            NavigationControl = _accordion;
            FluentDesignFormControl = _topBar;

            _alertControl = new AlertControl { AutoFormDelay = 5500 };

            RegisterPages();
            NavigateTo("dashboard");

            LanguageManager.Instance.LanguageChanged += OnLanguageChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            ApplyShellTheme();
            ApplyLanguage();
            MotionHelper.FadeIn(this, 260);

            Shown += async (_, _) => await ShowStartupAlertsAsync();
        }

        private AccordionControlElement MakeNavItem(string key, string svgUri)
        {
            var el = new AccordionControlElement
            {
                Style = ElementStyle.Item,
                Tag = key
            };
            var svg = DriveNovaTheme.GetSvg(svgUri);
            if (svg != null)
            {
                el.ImageOptions.SvgImage = svg;
                el.ImageOptions.SvgImageSize = new Size(18, 18);
            }
            el.Click += (_, _) => NavigateTo(key);
            return el;
        }

        private void RegisterPages()
        {
            AddPage("dashboard", new DashboardOverviewControl(_services, _currentUser.FullName, NavigateTo));
            AddPage("fleet", new FleetControl(_services));
            AddPage("customers", new CustomersControl(_services));
            AddPage("lookups", new LookupsControl(_services));
            AddPage("users", new UsersControl(_services, _currentUser.Id));

            AddPage("reservations", CreateModulePlaceholder("Menu_Reservations"));
            AddPage("new_rental", CreateModulePlaceholder("Menu_NewRental"));
            AddPage("returns", CreateModulePlaceholder("Menu_Returns"));
            AddPage("payments", CreateModulePlaceholder("Menu_Payments"));
            AddPage("maintenance", CreateModulePlaceholder("Menu_Maintenance"));
            AddPage("reports", CreateModulePlaceholder("Menu_Reports"));
            AddPage("ai", CreateModulePlaceholder("Menu_AiAssistant"));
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
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(700, 44)
            };
            lbl.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 24f, FontStyle.Bold);

            var sub = new LabelControl
            {
                Tag = "Page_Soon_Sub",
                Text = LanguageManager.Instance.Get("Page_Soon_Sub"),
                Location = new Point(34, 74),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(700, 24)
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
                _navFrame.SelectedPage = page;
                var el = FindElementByTag(key);
                if (el != null) _accordion.SelectedElement = el;
            }
        }

        private AccordionControlElement? FindElementByTag(string key)
        {
            foreach (var grp in _accordion.Elements)
                foreach (var item in grp.Elements)
                    if (Equals(item.Tag, key)) return item;
            return null;
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            ApplyShellTheme();
            SyncThemeChecks();
        }

        private void SyncThemeChecks()
        {
            foreach (var (item, preset, _) in _presetItems)
                item.Checked = preset == DriveNovaTheme.CurrentPreset;
            _chkDark.Checked = DriveNovaTheme.IsDark;
        }

        private void ApplyShellTheme()
        {
            var pal = DriveNovaTheme.Palette;

            _brandHeader.Invalidate();
            _lblBrandTitle.Appearance.ForeColor = Color.White;
            _lblBrandSub.Appearance.ForeColor = pal.PrimaryHover;

            _accordion.Appearance.AccordionControl.BackColor = pal.PrimaryDeep;
            _accordion.Appearance.AccordionControl.Options.UseBackColor = true;

            _accordion.Appearance.Group.Normal.ForeColor = Color.FromArgb(148, 156, 178);
            _accordion.Appearance.Group.Normal.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _accordion.Appearance.Group.Normal.Options.UseForeColor = true;
            _accordion.Appearance.Group.Normal.Options.UseFont = true;

            _accordion.Appearance.Item.Normal.ForeColor = Color.FromArgb(232, 236, 244);
            _accordion.Appearance.Item.Normal.BackColor = Color.Transparent;
            _accordion.Appearance.Item.Normal.Options.UseForeColor = true;
            _accordion.Appearance.Item.Normal.Options.UseBackColor = true;

            _accordion.Appearance.Item.Hovered.BackColor = Color.FromArgb(32, 35, 48);
            _accordion.Appearance.Item.Hovered.ForeColor = Color.White;
            _accordion.Appearance.Item.Hovered.Options.UseBackColor = true;
            _accordion.Appearance.Item.Hovered.Options.UseForeColor = true;

            _accordion.Appearance.Item.Pressed.BackColor = pal.Primary;
            _accordion.Appearance.Item.Pressed.ForeColor = Color.White;
            _accordion.Appearance.Item.Pressed.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _accordion.Appearance.Item.Pressed.Options.UseBackColor = true;
            _accordion.Appearance.Item.Pressed.Options.UseForeColor = true;
            _accordion.Appearance.Item.Pressed.Options.UseFont = true;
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

            _btnLanguage.Caption = lm.IsTurkish ? "English" : "Türkçe";
            _menuTheme.Caption = lm.Get("Btn_Theme");
            _chkDark.Caption = lm.Get("Theme_DarkMode");
            foreach (var (item, _, resKey) in _presetItems)
                item.Caption = lm.Get(resKey);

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
                // Ignore background alert error on startup
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                LanguageManager.Instance.LanguageChanged -= OnLanguageChanged;
                DriveNovaTheme.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }
    }
}
