using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using RentACar.Business.Services;
using RentACar.Entities.Common;
using RentACar.Entities.Models;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class LookupsControl : XtraUserControl, ILocalizable
    {
        private readonly AppServices _services;
        private readonly Panel _header;
        private readonly LabelControl _lblTitle;
        private readonly LabelControl _lblSub;
        private readonly LabelControl _lblHint;
        private readonly XtraTabControl _tabs;

        private readonly List<(XtraTabPage Page, string Key, Func<Task> Reload, Action LocalizeColumns)> _tabBindings = new();

        public LookupsControl(AppServices services)
        {
            _services = services;
            Dock = DockStyle.Fill;
            Padding = new Padding(24, 18, 24, 18);

            _header = new Panel { Dock = DockStyle.Top, Height = 104 };
            _lblTitle = new LabelControl { Location = new Point(0, 0), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 800 };
            _lblTitle.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            _lblTitle.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;

            _lblSub = new LabelControl { Location = new Point(2, 46), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 860 };
            _lblSub.Appearance.Font = new Font("Segoe UI", 9.5f);

            _lblHint = new LabelControl { Location = new Point(2, 72), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 920 };
            _lblHint.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
            _header.Controls.AddRange(new Control[] { _lblTitle, _lblSub, _lblHint });

            _tabs = new XtraTabControl { Dock = DockStyle.Fill };

            BuildTab<Brand>("Tab_Brands", gv =>
            {
                AddCol(gv, "Name", "Col_Name", 260);
            });
            BuildModelTab();
            BuildTab<Category>("Tab_Categories", gv =>
            {
                AddCol(gv, "Name", "Col_Name", 160);
                AddCol(gv, "BaseDailyRate", "Col_BaseRate", 140);
                AddCol(gv, "DepositAmount", "Col_Deposit", 140);
                AddCol(gv, "MinDriverAge", "Col_MinAge", 120);
                AddCol(gv, "MinLicenseYears", "Col_MinLicense", 130);
                AppCurrency.Instance.AttachGridCurrency(gv, "BaseDailyRate", "DepositAmount");
            });
            BuildTab<Branch>("Tab_Branches", gv =>
            {
                AddCol(gv, "Name", "Col_Name", 180);
                AddCol(gv, "City", "Col_City", 120);
                AddCol(gv, "Address", "Col_Address", 260);
                AddCol(gv, "Phone", "Col_Phone", 150);
            });
            BuildTab<ExtraService>("Tab_Extras", gv =>
            {
                AddCol(gv, "Name", "Col_Name", 240);
                AddCol(gv, "PricePerDay", "Col_PricePerDay", 160);
                AppCurrency.Instance.AttachGridCurrency(gv, "PricePerDay");
            });

            Controls.Add(_tabs);
            Controls.Add(_header);

            LanguageManager.Instance.LanguageChanged += OnLangChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            ApplyTheme();
            ApplyLanguage();
            Load += async (_, _) => await ReloadAllAsync();
        }

        private void BuildTab<T>(string tabKey, Action<GridView> configureCols) where T : BaseEntity, new()
        {
            var page = new XtraTabPage();
            var grid = new GridControl { Dock = DockStyle.Fill, UseEmbeddedNavigator = true };
            var gv = new GridView(grid)
            {
                OptionsView = { ShowGroupPanel = false, NewItemRowPosition = NewItemRowPosition.Top },
                OptionsBehavior = { AutoPopulateColumns = false }
            };
            configureCols(gv);
            grid.MainView = gv;
            page.Controls.Add(grid);
            _tabs.TabPages.Add(page);

            gv.RowUpdated += async (_, e) =>
            {
                if (e.Row is T entity)
                {
                    try
                    {
                        var saved = await _services.CreateLookupService().SaveAsync(entity);
                        entity.Id = saved.Id;
                    }
                    catch (Exception ex)
                    {
                        UiMessages.ShowError(ex);
                        await ReloadTabAsync();
                    }
                }
            };

            gv.KeyDown += async (_, e) =>
            {
                if (e.KeyCode == Keys.Delete && gv.GetFocusedRow() is T entity && entity.Id > 0)
                {
                    if (!UiMessages.ConfirmDelete($"#{entity.Id}")) return;
                    try
                    {
                        await _services.CreateLookupService().DeleteAsync<T>(entity.Id);
                        await ReloadTabAsync();
                    }
                    catch (Exception ex)
                    {
                        UiMessages.ShowError(ex);
                    }
                }
            };

            async Task ReloadTabAsync()
            {
                var items = await _services.CreateLookupService().GetAllAsync<T>();
                grid.DataSource = new BindingList<T>(items);
            }

            _tabBindings.Add((page, tabKey, ReloadTabAsync, () => LocalizeCols(gv)));
        }

        private void BuildModelTab()
        {
            var page = new XtraTabPage();
            var grid = new GridControl { Dock = DockStyle.Fill, UseEmbeddedNavigator = true };
            var gv = new GridView(grid)
            {
                OptionsView = { ShowGroupPanel = false, NewItemRowPosition = NewItemRowPosition.Top },
                OptionsBehavior = { AutoPopulateColumns = false }
            };

            var brandEditor = new RepositoryItemLookUpEdit
            {
                DisplayMember = "Name",
                ValueMember = "Id",
                NullText = string.Empty
            };
            brandEditor.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("Name"));
            grid.RepositoryItems.Add(brandEditor);

            var colBrand = AddCol(gv, "BrandId", "Col_Brand", 180);
            colBrand.ColumnEdit = brandEditor;
            AddCol(gv, "Name", "Col_Model", 240);

            grid.MainView = gv;
            page.Controls.Add(grid);
            _tabs.TabPages.Add(page);

            gv.RowUpdated += async (_, e) =>
            {
                if (e.Row is CarModel m)
                {
                    try
                    {
                        m.Brand = null!;
                        var saved = await _services.CreateLookupService().SaveAsync(m);
                        m.Id = saved.Id;
                    }
                    catch (Exception ex)
                    {
                        UiMessages.ShowError(ex);
                        await ReloadModelsAsync();
                    }
                }
            };

            gv.KeyDown += async (_, e) =>
            {
                if (e.KeyCode == Keys.Delete && gv.GetFocusedRow() is CarModel m && m.Id > 0)
                {
                    if (!UiMessages.ConfirmDelete(m.Name)) return;
                    try
                    {
                        await _services.CreateLookupService().DeleteAsync<CarModel>(m.Id);
                        await ReloadModelsAsync();
                    }
                    catch (Exception ex)
                    {
                        UiMessages.ShowError(ex);
                    }
                }
            };

            async Task ReloadModelsAsync()
            {
                var svc = _services.CreateLookupService();
                brandEditor.DataSource = await svc.GetAllAsync<Brand>();
                grid.DataSource = new BindingList<CarModel>(await svc.GetAllAsync<CarModel>());
            }

            _tabBindings.Add((page, "Tab_Models", ReloadModelsAsync, () => LocalizeCols(gv)));
        }

        private static GridColumn AddCol(GridView gv, string field, string resKey, int width)
        {
            var col = new GridColumn
            {
                FieldName = field,
                Tag = resKey,
                Caption = LanguageManager.Instance.Get(resKey),
                Width = width,
                Visible = true
            };
            gv.Columns.Add(col);
            return col;
        }

        private static void LocalizeCols(GridView gv)
        {
            foreach (GridColumn col in gv.Columns)
                if (col.Tag is string rk) col.Caption = LanguageManager.Instance.Get(rk);
        }

        private async Task ReloadAllAsync()
        {
            try
            {
                foreach (var b in _tabBindings)
                    await b.Reload();
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
        }

        private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

        private void ApplyTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            _lblTitle.Appearance.ForeColor = DriveNovaTheme.IsDark ? Color.White : DriveNovaTheme.Palette.PrimaryDeep;
            _lblSub.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
            _lblHint.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
        }

        private void OnLangChanged(object? sender, EventArgs e) => ApplyLanguage();

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            _lblTitle.Text = lm.Get("Menu_Lookups");
            _lblSub.Text = lm.Get("Page_Lookups_Sub");
            _lblSub.Top = _lblTitle.Bottom + 4;
            _lblHint.Text = lm.Get("Lookup_Hint");
            _lblHint.Top = _lblSub.Bottom + 4;
            _header.Height = Math.Max(104, _lblHint.Bottom + 10);
            foreach (var b in _tabBindings)
            {
                b.Page.Text = lm.Get(b.Key);
                b.LocalizeColumns();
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
    }
}
