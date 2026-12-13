using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Columns;
using RentACar.Business.Services;
using RentACar.Entities.Models;
using RentACar.UI.Forms;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class UsersControl : BaseCrudControl
    {
        private readonly AppServices _services;
        private readonly int _currentUserId;
        private readonly SimpleButton _btnToggleActive;

        protected override string TitleKey => "Menu_Users";
        protected override string SubtitleKey => "Page_Users_Sub";

        public UsersControl(AppServices services, int currentUserId)
        {
            _services = services;
            _currentUserId = currentUserId;

            BtnEdit.Visible = false;
            BtnDelete.Visible = false;

            _btnToggleActive = MakeToolButton("svgimages/icon builder/actions_check.svg");
            _btnToggleActive.Width = 178;
            _btnToggleActive.Click += async (_, _) => await RunSafeAsync(ToggleActiveAsync);
            RightActionsPanel.Controls.Add(_btnToggleActive);

            MainGridView.OptionsBehavior.AutoPopulateColumns = false;
            BuildColumns();
            ApplyLanguage();
            Load += async (_, _) => await LoadDataAsync();
        }

        private void BuildColumns()
        {
            MainGridView.Columns.Clear();
            AddCol("Username", "Col_Username", 150);
            AddCol("FullName", "Col_FullName", 220);
            AddCol("RoleText", "Col_Role", 140);
            AddCol("IsActive", "Col_Active", 90);
            var dtCol = AddCol("CreatedAt", "Col_Created", 140);
            dtCol.DisplayFormat.FormatType = FormatType.DateTime;
            dtCol.DisplayFormat.FormatString = "d";
        }

        private GridColumn AddCol(string field, string resKey, int width)
        {
            var col = new GridColumn
            {
                FieldName = field,
                Tag = resKey,
                Caption = LanguageManager.Instance.Get(resKey),
                Width = width,
                Visible = true
            };
            MainGridView.Columns.Add(col);
            return col;
        }

        protected override void ApplyCrudTheme()
        {
            base.ApplyCrudTheme();
            if (_btnToggleActive != null)
                DriveNovaTheme.StyleSecondaryButton(_btnToggleActive);
        }

        public override void ApplyLanguage()
        {
            base.ApplyLanguage();
            var lm = LanguageManager.Instance;
            if (_btnToggleActive == null) return;
            _btnToggleActive.Text = lm.Get("Btn_ToggleActive");
            foreach (GridColumn col in MainGridView.Columns)
                if (col.Tag is string rk) col.Caption = lm.Get(rk);
        }

        protected override async Task LoadCoreAsync()
        {
            var users = await _services.CreateAuthService().GetAllUsersAsync();
            Grid.DataSource = users.Select(u => new UserRow
            {
                Id = u.Id,
                Username = u.Username,
                FullName = u.FullName,
                RoleText = u.Role.Translate(),
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt.ToLocalTime(),
                Entity = u
            }).ToList();
        }

        protected override async Task OnAddAsync()
        {
            using var dlg = new UserEditorForm(_services.CreateAuthService());
            if (dlg.ShowDialog(this) == DialogResult.OK)
                await LoadDataAsync();
        }

        private async Task ToggleActiveAsync()
        {
            if (MainGridView.GetFocusedRow() is not UserRow row)
            {
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                return;
            }
            if (row.Id == _currentUserId)
            {
                UiMessages.ShowError(LanguageManager.Instance.Get("Err_CannotDeactivateSelf"));
                return;
            }
            await _services.CreateAuthService().ToggleUserActiveAsync(row.Id);
            await LoadDataAsync();
        }

        public sealed class UserRow
        {
            public int Id { get; set; }
            public string Username { get; set; } = string.Empty;
            public string FullName { get; set; } = string.Empty;
            public string RoleText { get; set; } = string.Empty;
            public bool IsActive { get; set; }
            public DateTime CreatedAt { get; set; }
            public User Entity { get; set; } = null!;
        }
    }
}
