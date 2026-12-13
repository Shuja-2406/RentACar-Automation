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
        protected readonly SimpleButton BtnAdd;
        protected readonly SimpleButton BtnEdit;
        protected readonly SimpleButton BtnDelete;
        protected readonly SimpleButton BtnRefresh;
        protected readonly SimpleButton BtnExport;

        protected readonly GridControl Grid;
        protected readonly GridView MainGridView;

        protected abstract string TitleKey { get; }
        protected abstract string SubtitleKey { get; }

        protected BaseCrudControl()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(24, 18, 24, 18);
            DoubleBuffered = true;

            HeaderPanel = new Panel { Dock = DockStyle.Top, Height = 76 };
            TitleLabel = new LabelControl
            {
                Location = new Point(0, 2),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 760
            };
            TitleLabel.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 23f, FontStyle.Bold);
            TitleLabel.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;

            SubtitleLabel = new LabelControl
            {
                Location = new Point(2, 46),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 820
            };
            SubtitleLabel.Appearance.Font = new Font("Segoe UI", 9.5f);
            SubtitleLabel.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;
            HeaderPanel.Controls.AddRange(new Control[] { TitleLabel, SubtitleLabel });

            ToolbarPanel = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 6, 0, 6) };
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

            BtnAdd = MakeToolButton("svgimages/icon builder/actions_add.svg", isPrimary: true);
            BtnEdit = MakeToolButton("svgimages/icon builder/actions_edit.svg");
            BtnDelete = MakeToolButton("svgimages/icon builder/actions_delete.svg");
            BtnRefresh = MakeToolButton("svgimages/icon builder/actions_refresh.svg");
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

        protected SimpleButton MakeToolButton(string svgUri, bool isPrimary = false)
        {
            var btn = new SimpleButton
            {
                Size = new Size(106, 34),
                Margin = new Padding(0, 0, 8, 0)
            };
            var svg = DriveNovaTheme.GetSvg(svgUri);
            if (svg != null)
            {
                btn.ImageOptions.SvgImage = svg;
                btn.ImageOptions.SvgImageSize = new Size(16, 16);
            }
            if (isPrimary)
                DriveNovaTheme.StyleGoldPrimaryButton(btn);
            else
                DriveNovaTheme.StyleSecondaryButton(btn);

            btn.Resize += (_, _) => DriveNovaTheme.ApplyRoundedRegion(btn, 8);
            return btn;
        }

        private void OnLanguageChanged(object? sender, EventArgs e) => ApplyLanguage();
        private void OnThemeChanged(object? sender, EventArgs e) => ApplyCrudTheme();

        protected virtual void ApplyCrudTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            TitleLabel.Appearance.ForeColor = DriveNovaTheme.IsDark ? Color.White : DriveNovaTheme.Palette.PrimaryDeep;
            SubtitleLabel.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
            DriveNovaTheme.StyleGoldPrimaryButton(BtnAdd);
            DriveNovaTheme.StyleSecondaryButton(BtnEdit);
            DriveNovaTheme.StyleSecondaryButton(BtnDelete);
            DriveNovaTheme.StyleSecondaryButton(BtnRefresh);
            DriveNovaTheme.StyleSecondaryButton(BtnExport);
        }

        public virtual void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            TitleLabel.Text = lm.Get(TitleKey);
            SubtitleLabel.Text = lm.Get(SubtitleKey);
            BtnAdd.Text = lm.Get("Btn_Add");
            BtnEdit.Text = lm.Get("Btn_Edit");
            BtnDelete.Text = lm.Get("Btn_Delete");
            BtnRefresh.Text = lm.Get("Btn_Refresh");
            BtnExport.Text = lm.Get("Btn_Export");
            BtnExport.Width = 136;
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
