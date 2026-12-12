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
        private readonly BarButtonItem _btnTheme;
        private readonly BarStaticItem _lblUserBadge;

        private readonly NavigationFrame _navFrame;
        private readonly AlertControl _alertControl;
        private readonly Dictionary<string, NavigationPage> _pages = new();

        public MainForm(AppServices services, User currentUser)
        {
            _services = services;
            _currentUser = currentUser;

            Size = new Size(1340, 820);
            MinimumSize = new Size(1060, 680);
            StartPosition = FormStartPosition.CenterScreen;
            EnableAcrylicAccent = true;

            _topBar = new FluentDesignFormControl { Dock = DockStyle.Top };
            _btnLanguage = new BarButtonItem();
            _btnTheme = new BarButtonItem();
            _lblUserBadge = new BarStaticItem
            {
                Caption = $"{_currentUser.FullName} ({_currentUser.Role})"
            };

            _btnLanguage.ItemClick += (_, _) => LanguageManager.Instance.ToggleLanguage();
            _btnTheme.ItemClick += (_, _) => DriveNovaTheme.Toggle();

            var barManager = new BarManager { Form = this };
            barManager.Items.AddRange(new BarItem[] { _btnLanguage, _btnTheme, _lblUserBadge });
            _topBar.Manager = barManager;
            _topBar.Items.Add(_lblUserBadge);
            _topBar.Items.Add(_btnLanguage);
            _topBar.Items.Add(_btnTheme);

            _accordion = new AccordionControl
            {
                Dock = DockStyle.Left,
                Width = 235,
                ViewType = AccordionControlViewType.HamburgerMenu,
                ScrollBarMode = ScrollBarMode.Auto
            };

            _navDashboard = MakeNavItem("dashboard");
            _navFleet = MakeNavItem("fleet");
            _navCustomers = MakeNavItem("customers");
            _navReservations = MakeNavItem("reservations");
            _navNewRental = MakeNavItem("new_rental");
            _navReturns = MakeNavItem("returns");
            _navPayments = MakeNavItem("payments");
            _navMaintenance = MakeNavItem("maintenance");
            _navReports = MakeNavItem("reports");
            _navAi = MakeNavItem("ai");
            _navLookups = MakeNavItem("lookups");
            _navUsers = MakeNavItem("users");
            _navUsers.Visible = _currentUser.Role == UserRole.Admin;

            _accordion.Elements.AddRange(new[]
            {
                _navDashboard, _navFleet, _navCustomers, _navReservations,
                _navNewRental, _navReturns, _navPayments, _navMaintenance,
                _navReports, _navAi, _navLookups, _navUsers
            });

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
            Controls.Add(_topBar);
            NavigationControl = _accordion;
            FluentDesignFormControl = _topBar;

            _alertControl = new AlertControl { AutoFormDelay = 5500 };

            RegisterPages();
            NavigateTo("dashboard");

            LanguageManager.Instance.LanguageChanged += OnLanguageChanged;
            ApplyLanguage();

            Shown += async (_, _) => await ShowStartupAlertsAsync();
        }

        private AccordionControlElement MakeNavItem(string key)
        {
            var el = new AccordionControlElement
            {
                Style = ElementStyle.Item,
                Tag = key
            };
            el.Click += (_, _) => NavigateTo(key);
            return el;
        }

        private void RegisterPages()
        {
            AddPage("dashboard", new DashboardOverviewControl(_services, _currentUser.FullName));
            AddPage("fleet", CreateModulePlaceholder("Menu_Fleet"));
            AddPage("customers", CreateModulePlaceholder("Menu_Customers"));
            AddPage("reservations", CreateModulePlaceholder("Menu_Reservations"));
            AddPage("new_rental", CreateModulePlaceholder("Menu_NewRental"));
            AddPage("returns", CreateModulePlaceholder("Menu_Returns"));
            AddPage("payments", CreateModulePlaceholder("Menu_Payments"));
            AddPage("maintenance", CreateModulePlaceholder("Menu_Maintenance"));
            AddPage("reports", CreateModulePlaceholder("Menu_Reports"));
            AddPage("ai", CreateModulePlaceholder("Menu_AiAssistant"));
            AddPage("lookups", CreateModulePlaceholder("Menu_Lookups"));
            AddPage("users", CreateModulePlaceholder("Menu_Users"));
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
            lbl.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            panel.Controls.Add(lbl);
            return panel;
        }

        private void NavigateTo(string key)
        {
            if (_pages.TryGetValue(key, out var page))
                _navFrame.SelectedPage = page;
        }

        private void OnLanguageChanged(object? sender, EventArgs e) => ApplyLanguage();

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            Text = lm.Get("AppTitle");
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
            _btnLanguage.Caption = lm.IsTurkish ? "English" : "Turkce";
            _btnTheme.Caption = lm.Get("Btn_Theme");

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
                LanguageManager.Instance.LanguageChanged -= OnLanguageChanged;
            base.Dispose(disposing);
        }
    }
}
