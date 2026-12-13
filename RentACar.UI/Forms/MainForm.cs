using DevExpress.Utils;
using DevExpress.Utils.Animation;
using DevExpress.XtraBars.Alerter;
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
    public class MainForm : XtraForm, ILocalizable
    {
        private readonly AppServices _services;
        private readonly User _currentUser;

        private readonly AccordionControl _accordion;
        private readonly BufferedPanel _brandHeader;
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

        // Always-visible sleek Top Command Bar
        private readonly BufferedPanel _commandBar;
        private readonly LabelControl _lblActiveSection;
        private readonly DriveButton _btnThemeMenu;
        private readonly DriveButton _btnLangToggle;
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

        public MainForm(AppServices services, User currentUser)
        {
            _services = services;
            _currentUser = currentUser;

            // Native DevExpress XtraForm title bar with Minimize, Maximize, Close & Snap Layouts
            FormBorderStyle = FormBorderStyle.Sizable;
            ControlBox = true;
            MinimizeBox = true;
            MaximizeBox = true;
            KeyPreview = true;
            Size = new Size(1420, 860);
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

            _accordion = new AccordionControl
            {
                Dock = DockStyle.Left,
                Width = 250,
                ViewType = AccordionControlViewType.HamburgerMenu,
                AllowItemSelection = true,
                ScrollBarMode = ScrollBarMode.Auto
            };

            _brandHeader = new BufferedPanel { Dock = DockStyle.Top, Height = 74 };
            _brandHeader.Paint += (_, e) => DriveNovaTheme.PaintCarbonSurface(e.Graphics, _brandHeader.ClientRectangle, addCrimsonEdgeGlow: true);

            _lblBrandTitle = new LabelControl { Text = "DRIVENOVA", Location = new Point(18, 12), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 210 };
            _lblBrandTitle.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 20f, FontStyle.Bold);
            _lblBrandTitle.Appearance.BackColor = Color.Transparent;

            _lblBrandSub = new LabelControl { Text = "CARBON · ROYAL EDITION", Location = new Point(20, 46), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 210 };
            _lblBrandSub.Appearance.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            _lblBrandSub.Appearance.BackColor = Color.Transparent;
            _brandHeader.Controls.AddRange(new Control[] { _lblBrandTitle, _lblBrandSub });

            _grpOperations = new AccordionControlElement { Style = ElementStyle.Group, Expanded = true };
            _grpManagement = new AccordionControlElement { Style = ElementStyle.Group, Expanded = true };
            _grpInsights = new AccordionControlElement { Style = ElementStyle.Group, Expanded = true };

            _navDashboard = MakeNavItem("dashboard", "svgimages/business%20objects/bo_dashboard.svg");
            _navNewRental = MakeNavItem("new_rental", "svgimages/dashboards/addcalculatedfield.svg");
            _navReturns = MakeNavItem("returns", "svgimages/dashboards/automaticupdates.svg");
            _navReservations = MakeNavItem("reservations", "svgimages/scheduling/calendar.svg");

            _navFleet = MakeNavItem("fleet", "svgimages/dashboards/cards.svg");
            _navCustomers = MakeNavItem("customers", "svgimages/business%20objects/bo_customer.svg");
            _navMaintenance = MakeNavItem("maintenance", "svgimages/dashboards/changechartseriestype.svg");
            _navLookups = MakeNavItem("lookups", "svgimages/dashboards/autofittogrid.svg");
            _navUsers = MakeNavItem("users", "svgimages/business%20objects/bo_user.svg");
            _navUsers.Visible = _currentUser.Role == UserRole.Admin;

            _navPayments = MakeNavItem("payments", "svgimages/business%20objects/bo_kpi_scorecard.svg");
            _navReports = MakeNavItem("reports", "svgimages/export/exporttopdf.svg");
            _navAi = MakeNavItem("ai", "svgimages/dashboards/chart.svg");

            _grpOperations.Elements.AddRange(new[] { _navDashboard, _navNewRental, _navReturns, _navReservations });
            _grpManagement.Elements.AddRange(new[] { _navFleet, _navCustomers, _navMaintenance, _navLookups, _navUsers });
            _grpInsights.Elements.AddRange(new[] { _navPayments, _navReports, _navAi });

            _accordion.Elements.AddRange(new[] { _grpOperations, _grpManagement, _grpInsights });

            // Always-visible sleek top command bar
            _commandBar = new BufferedPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(24, 9, 20, 9) };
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
                Padding = new Padding(0, 7, 0, 0)
            };
            _lblActiveSection.Appearance.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            _lblActiveSection.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

            var rightBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft,
                BackColor = Color.Transparent
            };

            _btnFullscreen = new DriveButton
            {
                Size = new Size(40, 34),
                CornerRadius = 9,
                ButtonStyle = DriveButtonStyle.Secondary,
                Text = "⛶",
                Margin = new Padding(8, 0, 0, 0)
            };
            _btnFullscreen.Click += (_, _) => ToggleFullscreen();

            _lblUserPill = new LabelControl
            {
                AutoSizeMode = LabelAutoSizeMode.Horizontal,
                Padding = new Padding(10, 8, 10, 6),
                Margin = new Padding(8, 0, 0, 0),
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
                Size = new Size(124, 34),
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
                Size = new Size(96, 34),
                CornerRadius = 9,
                ButtonStyle = DriveButtonStyle.Secondary,
                Margin = new Padding(8, 0, 0, 0)
            };
            _btnLangToggle.Click += (_, _) => LanguageManager.Instance.ToggleLanguage();

            rightBar.Controls.Add(_btnFullscreen);
            rightBar.Controls.Add(_lblUserPill);
            rightBar.Controls.Add(_btnThemeMenu);
            rightBar.Controls.Add(_btnLangToggle);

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
            Controls.Add(_accordion);
            _accordion.Controls.Add(_brandHeader);

            _alertControl = new AlertControl { AutoFormDelay = 5500 };

            RegisterPages();
            NavigateTo("dashboard");

            LanguageManager.Instance.LanguageChanged += OnLanguageChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            ApplyShellTheme();
            ApplyLanguage();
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
                var el = FindElementByTag(key);
                if (el != null)
                {
                    _accordion.SelectedElement = el;
                    _lblActiveSection.Text = el.Text;
                }
            }
        }

        private AccordionControlElement? FindElementByTag(string key)
        {
            foreach (var grp in _accordion.Elements)
                foreach (var item in grp.Elements)
                    if (Equals(item.Tag, key)) return item;
            return null;
        }

        private void OnThemeChanged(object? sender, EventArgs e) => ApplyShellTheme();

        private void ApplyShellTheme()
        {
            var pal = DriveNovaTheme.Palette;

            BackColor = DriveNovaTheme.CanvasColor;
            _brandHeader.Invalidate();
            _commandBar.Invalidate();
            _lblBrandTitle.Appearance.ForeColor = Color.White;
            _lblBrandSub.Appearance.ForeColor = pal.PrimaryHover;
            _lblActiveSection.Appearance.ForeColor = DriveNovaTheme.TextColor;
            _lblUserPill.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;

            _btnThemeMenu.Invalidate();
            _btnLangToggle.Invalidate();
            _btnFullscreen.Invalidate();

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

            _btnLangToggle.Text = lm.IsTurkish ? "English" : "Türkçe";
            _btnThemeMenu.Text = lm.Get("Btn_Theme") + " ▾";

            var activeEl = FindElementByTag(_activeKey);
            if (activeEl != null) _lblActiveSection.Text = activeEl.Text;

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
                DriveNovaTheme.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }
    }
}
