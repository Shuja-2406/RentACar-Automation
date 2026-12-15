using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraScheduler;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class ReservationsControl : XtraUserControl, ILocalizable
    {
        private readonly AppServices _services;
        private readonly LabelControl _lblTitle;
        private readonly LabelControl _lblSub;
        private readonly DriveButton _btnNew;
        private readonly DriveButton _btnCancelRes;
        private readonly DriveButton _btnRefresh;
        private readonly SchedulerControl _scheduler;
        private readonly SchedulerDataStorage _storage;

        public ReservationsControl(AppServices services)
        {
            _services = services;
            Dock = DockStyle.Fill;
            Padding = new Padding(24, 16, 24, 18);

            var header = new Panel { Dock = DockStyle.Top, Height = 74 };
            _lblTitle = new LabelControl { Location = new Point(0, 0), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 680 };
            _lblTitle.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            _lblSub = new LabelControl { Location = new Point(2, 44), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 720 };
            _lblSub.Appearance.Font = new Font("Segoe UI", 9.5f);
            header.Controls.AddRange(new Control[] { _lblTitle, _lblSub });

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, WrapContents = false, Padding = new Padding(0, 6, 0, 8) };
            _btnNew = new DriveButton { Size = new Size(164, 36), CornerRadius = 10, ButtonStyle = DriveButtonStyle.Primary, Margin = new Padding(0, 1, 8, 0) };
            _btnCancelRes = new DriveButton { Size = new Size(164, 36), CornerRadius = 10, ButtonStyle = DriveButtonStyle.Secondary, Margin = new Padding(0, 1, 8, 0) };
            _btnRefresh = new DriveButton { Size = new Size(116, 36), CornerRadius = 10, ButtonStyle = DriveButtonStyle.Secondary, Margin = new Padding(0, 1, 8, 0) };
            _btnNew.Click += async (_, _) => await CreateReservationAsync();
            _btnCancelRes.Click += async (_, _) => await CancelSelectedAsync();
            _btnRefresh.Click += async (_, _) => await LoadDataAsync();
            toolbar.Controls.AddRange(new Control[] { _btnNew, _btnCancelRes, _btnRefresh });

            _storage = new SchedulerDataStorage();
            _scheduler = new SchedulerControl
            {
                Dock = DockStyle.Fill,
                DataStorage = _storage,
                ActiveViewType = SchedulerViewType.Timeline,
                GroupType = SchedulerGroupType.Resource,
                Start = DateTime.Today.AddDays(-1)
            };
            _scheduler.TimelineView.ResourcesPerPage = 10;
            _scheduler.OptionsCustomization.AllowAppointmentCreate = UsedAppointmentType.None;
            _scheduler.OptionsCustomization.AllowAppointmentEdit = UsedAppointmentType.None;
            _scheduler.OptionsCustomization.AllowAppointmentDelete = UsedAppointmentType.None;
            _scheduler.AppointmentDrop += OnAppointmentDrop;

            Controls.Add(_scheduler);
            Controls.Add(toolbar);
            Controls.Add(header);

            LanguageManager.Instance.LanguageChanged += OnLangChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            ApplyTheme();
            ApplyLanguage();
            Load += async (_, _) => await LoadDataAsync();
        }

        public async Task LoadDataAsync()
        {
            try
            {
                var vehicles = await _services.CreateVehicleService().GetAllAsync();
                var reservations = await _services.CreateReservationService().GetAllWithDetailsAsync();
                var activeRentals = await _services.CreateRentalService().GetActiveOrOverdueAsync();

                _storage.Resources.Clear();
                _storage.Appointments.Clear();

                foreach (var v in vehicles)
                {
                    var res = _storage.CreateResource(v.Id, $"{v.CarModel.Brand.Name} {v.CarModel.Name} ({v.Plate})");
                    _storage.Resources.Add(res);
                }

                foreach (var r in reservations.Where(x => x.Status == ReservationStatus.Pending || x.Status == ReservationStatus.Confirmed))
                {
                    var apt = _storage.CreateAppointment(AppointmentType.Normal);
                    apt.Start = r.StartDate;
                    apt.End = r.EndDate;
                    apt.ResourceId = r.VehicleId;
                    apt.Subject = $"[RES #{r.Id}] {r.Customer.GetDisplayName()}";
                    apt.LabelKey = 2; // Amber/Confirmed
                    apt.CustomFields["Kind"] = "Reservation";
                    apt.CustomFields["EntityId"] = r.Id;
                    _storage.Appointments.Add(apt);
                }

                foreach (var rent in activeRentals)
                {
                    var apt = _storage.CreateAppointment(AppointmentType.Normal);
                    apt.Start = rent.PickupDate;
                    apt.End = rent.PlannedReturnDate > rent.PickupDate ? rent.PlannedReturnDate : rent.PickupDate.AddDays(1);
                    apt.ResourceId = rent.VehicleId;
                    apt.Subject = $"[RENT #{rent.Id}] {rent.Customer.GetDisplayName()}";
                    apt.LabelKey = rent.Status == RentalStatus.Overdue ? 1 : 3;
                    apt.CustomFields["Kind"] = "Rental";
                    apt.CustomFields["EntityId"] = rent.Id;
                    _storage.Appointments.Add(apt);
                }
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
        }

        private async void OnAppointmentDrop(object sender, AppointmentDragEventArgs e)
        {
            var kind = e.SourceAppointment.CustomFields["Kind"] as string;
            if (kind != "Reservation" || e.SourceAppointment.CustomFields["EntityId"] is not int resId)
            {
                e.Allow = false;
                return;
            }

            if (e.EditedAppointment.ResourceId is not int newVehicleId)
            {
                e.Allow = false;
                return;
            }

            try
            {
                await _services.CreateReservationService().RescheduleAsync(
                    resId, newVehicleId, e.EditedAppointment.Start, e.EditedAppointment.End);
            }
            catch (Exception ex)
            {
                e.Allow = false;
                UiMessages.ShowError(ex);
                await LoadDataAsync();
            }
        }

        private async Task CreateReservationAsync()
        {
            var vehicles = await _services.CreateVehicleService().GetAllAsync();
            var customers = await _services.CreateCustomerService().GetAllAsync();
            var branches = await _services.CreateVehicleService().GetBranchesAsync();

            using var dlg = new XtraForm
            {
                Text = LanguageManager.Instance.Get("Res_New"),
                Size = new Size(460, 390),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = DriveNovaTheme.SurfaceColor
            };

            var lueVeh = MakeLue(vehicles.Select(v => new { v.Id, Name = $"{v.CarModel.Brand.Name} {v.CarModel.Name} ({v.Plate})" }).ToList(), 24, 44);
            var lueCust = MakeLue(customers.Where(c => !c.IsBlacklisted).Select(c => new { c.Id, Name = c.GetDisplayName() }).ToList(), 24, 108);
            var lueBr = MakeLue(branches.Select(b => new { b.Id, b.Name }).ToList(), 24, 172);
            var dtStart = new DateEdit { Location = new Point(24, 236), Size = new Size(190, 32), DateTime = DateTime.Today.AddDays(1) };
            var dtEnd = new DateEdit { Location = new Point(230, 236), Size = new Size(190, 32), DateTime = DateTime.Today.AddDays(4) };

            var btnSave = new DriveButton { Location = new Point(290, 294), Size = new Size(130, 38), CornerRadius = 19, ButtonStyle = DriveButtonStyle.Primary, Text = LanguageManager.Instance.Get("Btn_Save") };
            var btnCancel = new DriveButton { Location = new Point(150, 294), Size = new Size(126, 38), CornerRadius = 19, ButtonStyle = DriveButtonStyle.Secondary, Text = LanguageManager.Instance.Get("Btn_Cancel") };
            btnCancel.Click += (_, _) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
            btnSave.Click += async (_, _) =>
            {
                try
                {
                    if (lueVeh.EditValue is not int vId || lueCust.EditValue is not int cId || lueBr.EditValue is not int bId) return;
                    await _services.CreateReservationService().CreateAsync(cId, vId, bId, bId, dtStart.DateTime.Date, dtEnd.DateTime.Date);
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                }
                catch (Exception ex) { UiMessages.ShowError(ex); }
            };

            dlg.Controls.AddRange(new Control[]
            {
                new LabelControl { Text = LanguageManager.Instance.Get("Col_Vehicle"), Location = new Point(24, 24) }, lueVeh,
                new LabelControl { Text = LanguageManager.Instance.Get("Menu_Customers"), Location = new Point(24, 88) }, lueCust,
                new LabelControl { Text = LanguageManager.Instance.Get("Col_Branch"), Location = new Point(24, 152) }, lueBr,
                new LabelControl { Text = LanguageManager.Instance.Get("Col_Pickup"), Location = new Point(24, 216) }, dtStart,
                new LabelControl { Text = LanguageManager.Instance.Get("Col_Return"), Location = new Point(230, 216) }, dtEnd,
                btnSave, btnCancel
            });

            if (dlg.ShowDialog(this) == DialogResult.OK)
                await LoadDataAsync();
        }

        private static LookUpEdit MakeLue<T>(List<T> data, int x, int y)
        {
            var lue = new LookUpEdit { Location = new Point(x, y), Size = new Size(396, 32) };
            lue.Properties.DataSource = data;
            lue.Properties.DisplayMember = "Name";
            lue.Properties.ValueMember = "Id";
            lue.Properties.Columns.Add(new LookUpColumnInfo("Name"));
            lue.Properties.ShowHeader = false;
            lue.Properties.NullText = string.Empty;
            if (data.Count > 0) lue.ItemIndex = 0;
            return lue;
        }

        private async Task CancelSelectedAsync()
        {
            if (_scheduler.SelectedAppointments.Count == 0)
            {
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                return;
            }
            var apt = _scheduler.SelectedAppointments[0];
            if (apt.CustomFields["Kind"] as string != "Reservation" || apt.CustomFields["EntityId"] is not int resId)
                return;

            if (!UiMessages.ConfirmDelete(apt.Subject)) return;
            await _services.CreateReservationService().CancelAsync(resId);
            await LoadDataAsync();
        }

        private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

        private void ApplyTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            _lblTitle.Appearance.ForeColor = DriveNovaTheme.IsDark ? Color.White : DriveNovaTheme.Palette.PrimaryDeep;
            _lblSub.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
        }

        private void OnLangChanged(object? sender, EventArgs e) => ApplyLanguage();

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            _lblTitle.Text = lm.Get("Menu_Reservations");
            _lblSub.Text = lm.Get("Page_Reservations_Sub");
            _lblSub.Top = _lblTitle.Bottom + 4;
            if (_lblSub.Parent != null) _lblSub.Parent.Height = Math.Max(84, _lblSub.Bottom + 10);
            _btnNew.Text = lm.Get("Res_New");
            _btnNew.FitWidth(156);
            _btnCancelRes.Text = lm.Get("Res_Cancel");
            _btnCancelRes.FitWidth(156);
            _btnRefresh.Text = lm.Get("Btn_Refresh");
            _btnRefresh.FitWidth(108);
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
    }
}
