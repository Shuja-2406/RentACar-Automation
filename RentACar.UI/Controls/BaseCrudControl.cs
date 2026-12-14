using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraSplashScreen;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public abstract class BaseCrudControl : XtraUserControl, ILocalizable
    {
        protected readonly Panel HeaderPanel;
        protected readonly LabelControl TitleLabel;
        protected readonly LabelControl SubtitleLabel;

        protected readonly Panel ToolbarPanel;
        protected readonly FlowLayoutPanel LeftActionsPanel;
        protected readonly FlowLayoutPanel RightActionsPanel;
        protected readonly DriveButton BtnAdd;
        protected readonly DriveButton BtnEdit;
        protected readonly DriveButton BtnDelete;
        protected readonly DriveButton BtnRefresh;
        protected readonly DriveButton BtnExport;

        protected readonly GridControl Grid;
        protected readonly GridView MainGridView;

        protected abstract string TitleKey { get; }
        protected abstract string SubtitleKey { get; }

        protected BaseCrudControl()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(24, 18, 24, 18);
            DoubleBuffered = true;

            HeaderPanel = new Panel { Dock = DockStyle.Top, Height = 86 };
            TitleLabel = new LabelControl
            {
                Location = new Point(0, 0),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 820
            };
            TitleLabel.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            TitleLabel.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;

            SubtitleLabel = new LabelControl
            {
                Location = new Point(2, 50),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 860
            };
            SubtitleLabel.Appearance.Font = new Font("Segoe UI", 9.5f);
            SubtitleLabel.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;
            HeaderPanel.Controls.AddRange(new Control[] { TitleLabel, SubtitleLabel });

            ToolbarPanel = new Panel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(0, 8, 0, 8) };
            LeftActionsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight
            };
            RightActionsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft
            };

            BtnAdd = MakeToolButton("svgimages/dashboards/addcalculatedfield.svg", isPrimary: true);
            BtnEdit = MakeToolButton("svgimages/dashboards/changechartseriestype.svg");
            BtnDelete = MakeToolButton("svgimages/scheduling/delete.svg");
            BtnRefresh = MakeToolButton("svgimages/dashboards/automaticupdates.svg");
            BtnExport = MakeToolButton("svgimages/export/exporttoxlsx.svg");

            BtnAdd.Click += async (_, _) => await RunSafeAsync(OnAddAsync);
            BtnEdit.Click += async (_, _) => await RunSafeAsync(OnEditAsync);
            BtnDelete.Click += async (_, _) => await RunSafeAsync(OnDeleteAsync);
            BtnRefresh.Click += async (_, _) => await LoadDataAsync();
            BtnExport.Click += (_, _) => ExportGrid();

            LeftActionsPanel.Controls.AddRange(new Control[] { BtnAdd, BtnEdit, BtnDelete, BtnRefresh, BtnExport });
            ToolbarPanel.Controls.Add(LeftActionsPanel);
            ToolbarPanel.Controls.Add(RightActionsPanel);

            Grid = new GridControl { Dock = DockStyle.Fill };
            MainGridView = new GridView(Grid)
            {
                OptionsBehavior = { Editable = false },
                OptionsView =
                {
                    ShowGroupPanel = false,
                    EnableAppearanceEvenRow = true,
                    RowAutoHeight = true
                },
                OptionsFind = { AlwaysVisible = true }
            };
            MainGridView.DoubleClick += async (_, _) => await RunSafeAsync(OnEditAsync);
            Grid.MainView = MainGridView;

            Controls.Add(Grid);
            Controls.Add(ToolbarPanel);
            Controls.Add(HeaderPanel);

            LanguageManager.Instance.LanguageChanged += OnLanguageChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            ApplyCrudTheme();
        }

        protected DriveButton MakeToolButton(string svgUri, bool isPrimary = false)
        {
            return new DriveButton
            {
                Size = new Size(112, 36),
                CornerRadius = 10,
                ButtonStyle = isPrimary ? DriveButtonStyle.Primary : DriveButtonStyle.Secondary,
                SvgIcon = DriveNovaTheme.GetSvg(svgUri),
                Margin = new Padding(0, 1, 8, 0)
            };
        }

        private void OnLanguageChanged(object? sender, EventArgs e) => ApplyLanguage();
        private void OnThemeChanged(object? sender, EventArgs e) => ApplyCrudTheme();

        protected virtual void ApplyCrudTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            TitleLabel.Appearance.ForeColor = DriveNovaTheme.IsDark ? Color.White : DriveNovaTheme.Palette.PrimaryDeep;
            SubtitleLabel.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
            BtnAdd.Invalidate();
            BtnEdit.Invalidate();
            BtnDelete.Invalidate();
            BtnRefresh.Invalidate();
            BtnExport.Invalidate();
        }

        public virtual void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            TitleLabel.Text = lm.Get(TitleKey);
            SubtitleLabel.Text = lm.Get(SubtitleKey);
            SubtitleLabel.Top = TitleLabel.Bottom + 4;
            HeaderPanel.Height = Math.Max(84, SubtitleLabel.Bottom + 10);
            BtnAdd.Text = lm.Get("Btn_Add");
            BtnAdd.FitWidth(98);
            BtnEdit.Text = lm.Get("Btn_Edit");
            BtnEdit.FitWidth(98);
            BtnDelete.Text = lm.Get("Btn_Delete");
            BtnDelete.FitWidth(100);
            BtnRefresh.Text = lm.Get("Btn_Refresh");
            BtnRefresh.FitWidth(108);
            BtnExport.Text = lm.Get("Btn_Export");
            BtnExport.FitWidth(156);
        }

        public async Task LoadDataAsync()
        {
            IOverlaySplashScreenHandle? overlay = null;
            try
            {
                if (IsHandleCreated && Visible)
                    overlay = SplashScreenManager.ShowOverlayForm(Grid);
                await LoadCoreAsync();
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
            finally
            {
                if (overlay != null)
                    SplashScreenManager.CloseOverlayForm(overlay);
            }
        }

        protected async Task RunSafeAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
        }

        protected abstract Task LoadCoreAsync();
        protected virtual Task OnAddAsync() => Task.CompletedTask;
        protected virtual Task OnEditAsync() => Task.CompletedTask;
        protected virtual Task OnDeleteAsync() => Task.CompletedTask;

        private void ExportGrid()
        {
            using var dlg = new SaveFileDialog
            {
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                FileName = $"{TitleKey.Replace("Menu_", "")}_{DateTime.Now:yyyyMMdd}.xlsx"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                Grid.ExportToXlsx(dlg.FileName);
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_Exported", dlg.FileName));
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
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
