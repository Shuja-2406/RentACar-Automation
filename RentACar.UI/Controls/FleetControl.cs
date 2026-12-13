using System.IO;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Tile;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;
using RentACar.UI.Forms;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class FleetControl : BaseCrudControl
    {
        private readonly AppServices _services;
        private readonly TileView _tileView;

        private readonly Panel _filterBar;
        private readonly FlowLayoutPanel _categoryChips;
        private readonly FlowLayoutPanel _brandChips;
        private readonly TextEdit _txtSearch;
        private readonly CheckButton _chkAutoOnly;
        private readonly CheckButton _chkAvailOnly;
        private readonly CheckButton _btnViewCards;
        private readonly CheckButton _btnViewTable;
        private readonly LabelControl _lblCount;

        private List<Vehicle> _allVehicles = new();
        private string _selectedCategory = "ALL";
        private string _selectedBrand = "ALL";
        private bool _isCardMode = true;

        public event EventHandler<Vehicle>? RentVehicleRequested;

        protected override string TitleKey => "Menu_Fleet";
        protected override string SubtitleKey => "Page_Fleet_Sub";

        public FleetControl(AppServices services)
        {
            _services = services;

            // Cards / Table segmented toggle in right toolbar
            _btnViewTable = MakeViewToggle("svgimages/dashboards/grid.svg", 10);
            _btnViewCards = MakeViewToggle("svgimages/dashboards/cards.svg", 10);
            _btnViewCards.Checked = true;
            _btnViewCards.CheckedChanged += (_, _) => { if (_btnViewCards.Checked) SwitchView(cards: true); };
            _btnViewTable.CheckedChanged += (_, _) => { if (_btnViewTable.Checked) SwitchView(cards: false); };

            _lblCount = new LabelControl { Margin = new Padding(0, 9, 14, 0) };
            _lblCount.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            RightActionsPanel.Controls.Add(_btnViewTable);
            RightActionsPanel.Controls.Add(_btnViewCards);
            RightActionsPanel.Controls.Add(_lblCount);

            // Filter Bar (Obilet-style category pills + Rentalcars-style brand tiles + search)
            _filterBar = new Panel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(0, 2, 0, 6) };

            var topFilterRow = new Panel { Dock = DockStyle.Top, Height = 40 };
            _categoryChips = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false
            };

            _txtSearch = new TextEdit { Dock = DockStyle.Right, Width = 250 };
            _txtSearch.Properties.Appearance.Font = new Font("Segoe UI", 9.5f);
            _txtSearch.EditValueChanged += (_, _) => ApplyFilter();

            _chkAvailOnly = new CheckButton { Dock = DockStyle.Right, Width = 128, Margin = new Padding(6, 0, 6, 0) };
            _chkAutoOnly = new CheckButton { Dock = DockStyle.Right, Width = 132, Margin = new Padding(6, 0, 6, 0) };
            _chkAvailOnly.CheckedChanged += (_, _) => ApplyFilter();
            _chkAutoOnly.CheckedChanged += (_, _) => ApplyFilter();

            topFilterRow.Controls.Add(_categoryChips);
            topFilterRow.Controls.Add(_chkAutoOnly);
            topFilterRow.Controls.Add(_chkAvailOnly);
            topFilterRow.Controls.Add(_txtSearch);

            _brandChips = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 38,
                WrapContents = false
            };

            _filterBar.Controls.Add(topFilterRow);
            _filterBar.Controls.Add(_brandChips);

            Controls.Add(_filterBar);
            Controls.SetChildIndex(Grid, 0);
            Controls.SetChildIndex(_filterBar, 1);
            Controls.SetChildIndex(ToolbarPanel, 2);
            Controls.SetChildIndex(HeaderPanel, 3);

            // Hide GridView find panel because we have our sleek top search bar
            MainGridView.OptionsFind.AlwaysVisible = false;
            BuildTableColumns();

            // Carwiz-inspired HTML/CSS TileView
            _tileView = new TileView(Grid);
            _tileView.OptionsTiles.LayoutMode = TileViewLayoutMode.Default;
            _tileView.OptionsTiles.Orientation = Orientation.Vertical;
            _tileView.OptionsTiles.ItemSize = new Size(358, 348);
            _tileView.OptionsTiles.IndentBetweenItems = 18;
            _tileView.OptionsTiles.Padding = new Padding(4);
            _tileView.OptionsTiles.AllowItemHover = true;
            _tileView.OptionsBehavior.AutoPopulateColumns = true;
            _tileView.HtmlElementMouseClick += OnTileHtmlClick;
            _tileView.ItemDoubleClick += async (_, _) => await RunSafeAsync(OnEditAsync);

            Grid.ViewCollection.Add(_tileView);
            Grid.MainView = _tileView;

            BuildCategoryChips();
            ApplyLanguage();
            Load += async (_, _) => await LoadDataAsync();
        }

        private CheckButton MakeViewToggle(string svgUri, int groupIndex)
        {
            var btn = new CheckButton
            {
                Size = new Size(92, 34),
                GroupIndex = groupIndex,
                Margin = new Padding(6, 0, 0, 0)
            };
            var svg = DriveNovaTheme.GetSvg(svgUri);
            if (svg != null)
            {
                btn.ImageOptions.SvgImage = svg;
                btn.ImageOptions.SvgImageSize = new Size(16, 16);
            }
            return btn;
        }

        private void SwitchView(bool cards)
        {
            _isCardMode = cards;
            Grid.MainView = cards ? _tileView : MainGridView;
        }

        private void BuildCategoryChips()
        {
            _categoryChips.Controls.Clear();
            string[] cats = { "ALL", "Economy", "Compact", "SUV", "Luxury", "Van" };
            foreach (var cat in cats)
            {
                var chip = new CheckButton
                {
                    AutoSize = true,
                    MinimumSize = new Size(76, 32),
                    GroupIndex = 1,
                    Tag = cat,
                    Checked = cat == _selectedCategory,
                    Margin = new Padding(0, 0, 6, 0)
                };
                chip.CheckedChanged += (_, _) =>
                {
                    if (chip.Checked)
                    {
                        _selectedCategory = cat;
                        ApplyFilter();
                    }
                };
                _categoryChips.Controls.Add(chip);
            }
        }

        private void BuildBrandChips(IEnumerable<string> brands)
        {
            _brandChips.Controls.Clear();
            var list = new List<string> { "ALL" };
            list.AddRange(brands.Distinct().OrderBy(b => b));

            foreach (var brand in list)
            {
                var chip = new CheckButton
                {
                    AutoSize = true,
                    MinimumSize = new Size(70, 30),
                    GroupIndex = 2,
                    Tag = brand,
                    Checked = brand == _selectedBrand,
                    Text = brand == "ALL" ? LanguageManager.Instance.Get("Fleet_All") : brand,
                    Margin = new Padding(0, 2, 6, 0)
                };
                chip.CheckedChanged += (_, _) =>
                {
                    if (chip.Checked)
                    {
                        _selectedBrand = brand;
                        ApplyFilter();
                    }
                };
                _brandChips.Controls.Add(chip);
            }
        }

        private void BuildTableColumns()
        {
            MainGridView.OptionsBehavior.AutoPopulateColumns = false;
            MainGridView.Columns.Clear();
            AddCol("Plate", "Col_Plate", 95);
            AddCol("BrandName", "Col_Brand", 110);
            AddCol("ModelName", "Col_Model", 110);
            AddCol("CategoryLabel", "Col_Category", 95);
            AddCol("BranchName", "Col_Branch", 130);
            AddCol("Year", "Col_Year", 65);
            AddCol("FuelText", "Col_Fuel", 90);
            AddCol("TransmissionText", "Col_Transmission", 95);
            AddCol("Mileage", "Col_Mileage", 95, "N0");
            AddCol("DailyPrice", "Col_DailyPrice", 105, "C0");
            AddCol("StatusText", "Col_Status", 105);
        }

        private void AddCol(string field, string resKey, int width, string? format = null)
        {
            var col = new GridColumn
            {
                FieldName = field,
                Tag = resKey,
                Caption = LanguageManager.Instance.Get(resKey),
                Width = width,
                Visible = true
            };
            if (!string.IsNullOrEmpty(format))
            {
                col.DisplayFormat.FormatType = FormatType.Numeric;
                col.DisplayFormat.FormatString = format;
            }
            MainGridView.Columns.Add(col);
        }

        private void RestyleAllChips()
        {
            foreach (CheckButton c in _categoryChips.Controls) DriveNovaTheme.StylePillChip(c);
            foreach (CheckButton c in _brandChips.Controls) DriveNovaTheme.StylePillChip(c);
            if (_chkAutoOnly != null) DriveNovaTheme.StylePillChip(_chkAutoOnly);
            if (_chkAvailOnly != null) DriveNovaTheme.StylePillChip(_chkAvailOnly);
            if (_btnViewCards != null) DriveNovaTheme.StylePillChip(_btnViewCards);
            if (_btnViewTable != null) DriveNovaTheme.StylePillChip(_btnViewTable);
        }

        protected override void ApplyCrudTheme()
        {
            base.ApplyCrudTheme();
            if (_tileView != null)
                UpdateTileTemplate();
            if (_lblCount != null)
                _lblCount.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
            if (_categoryChips != null)
                RestyleAllChips();
        }

        public override void ApplyLanguage()
        {
            base.ApplyLanguage();
            var lm = LanguageManager.Instance;
            if (_btnViewCards == null) return;

            _btnViewCards.Text = lm.Get("Fleet_ViewCards");
            _btnViewTable.Text = lm.Get("Fleet_ViewTable");
            _chkAutoOnly.Text = lm.Get("Fleet_Automatic");
            _chkAvailOnly.Text = lm.Get("Fleet_AvailableOnly");
            _txtSearch.Properties.NullValuePrompt = lm.Get("Search_Placeholder");
            _txtSearch.Properties.NullValuePromptShowForEmptyValue = true;

            foreach (CheckButton chip in _categoryChips.Controls)
            {
                if (chip.Tag is string tag)
                    chip.Text = tag == "ALL" ? lm.Get("Fleet_All") : UiMessages.TranslateCategory(tag);
            }
            foreach (CheckButton chip in _brandChips.Controls)
            {
                if (chip.Tag is string tag && tag == "ALL")
                    chip.Text = lm.Get("Fleet_All");
            }
            foreach (GridColumn col in MainGridView.Columns)
            {
                if (col.Tag is string rk) col.Caption = lm.Get(rk);
            }

            UpdateTileTemplate();
            ApplyFilter();
        }

        protected override async Task LoadCoreAsync()
        {
            _allVehicles = await _services.CreateVehicleService().GetAllAsync();
            BuildBrandChips(_allVehicles.Select(v => v.CarModel.Brand.Name));
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var q = _txtSearch.Text.Trim().ToLowerInvariant();
            var filtered = _allVehicles.Where(v =>
            {
                if (_selectedCategory != "ALL" && !string.Equals(v.Category.Name, _selectedCategory, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (_selectedBrand != "ALL" && !string.Equals(v.CarModel.Brand.Name, _selectedBrand, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (_chkAutoOnly.Checked && v.Transmission != TransmissionType.Automatic)
                    return false;
                if (_chkAvailOnly.Checked && v.Status != VehicleStatus.Available)
                    return false;
                if (!string.IsNullOrEmpty(q))
                {
                    bool hit = v.Plate.ToLowerInvariant().Contains(q) ||
                               v.CarModel.Brand.Name.ToLowerInvariant().Contains(q) ||
                               v.CarModel.Name.ToLowerInvariant().Contains(q) ||
                               v.Branch.Name.ToLowerInvariant().Contains(q);
                    if (!hit) return false;
                }
                return true;
            }).ToList();

            var lm = LanguageManager.Instance;
            var items = filtered.Select(v => ToCardItem(v, lm)).ToList();
            Grid.DataSource = items;
            _lblCount.Text = lm.Get("Fleet_Count", items.Count);
            RestyleAllChips();
        }

        private static VehicleCardItem ToCardItem(Vehicle v, LanguageManager lm)
        {
            var (badgeBg, badgeFg) = v.Status switch
            {
                VehicleStatus.Available => ("#E6F7EE", "#008A43"),
                VehicleStatus.Rented => ("#E6F0FC", "#0059B8"),
                VehicleStatus.Reserved => ("#FFF7E0", "#B27A00"),
                VehicleStatus.Maintenance => ("#FFF0E5", "#C2510A"),
                _ => ("#F0F0F5", "#444444")
            };

            return new VehicleCardItem
            {
                Id = v.Id,
                Plate = v.Plate,
                BrandName = v.CarModel.Brand.Name,
                ModelName = v.CarModel.Name,
                FullTitle = $"{v.CarModel.Brand.Name} {v.CarModel.Name}",
                Subtitle = $"{lm.Get("Fleet_OrSimilar")} · {v.Year} {UiMessages.TranslateCategory(v.Category.Name)} · {v.Plate}",
                CategoryLabel = UiMessages.TranslateCategory(v.Category.Name),
                BranchName = v.Branch.Name,
                Year = v.Year,
                FuelText = v.FuelType.Translate(),
                TransmissionText = v.Transmission.Translate(),
                Mileage = v.Mileage,
                DailyPrice = v.DailyPrice,
                DailyPriceText = $"₺{v.DailyPrice:N0}",
                PerDayText = lm.Get("Fleet_PerDay"),
                SeatsText = lm.Get("Fleet_Seats", v.Seats),
                BagsText = lm.Get("Fleet_Bags", v.LuggageCount),
                StatusText = v.Status.Translate(),
                BadgeBgHex = badgeBg,
                BadgeFgHex = badgeFg,
                RentBtnText = lm.Get("Btn_Rent"),
                CardImage = ResolveVehicleImage(v),
                Entity = v
            };
        }

        private static Image? ResolveVehicleImage(Vehicle v)
        {
            if (v.Image != null && v.Image.Length > 0)
            {
                using var ms = new MemoryStream(v.Image);
                return new Bitmap(Image.FromStream(ms));
            }

            string modelKey = (v.CarModel?.Name ?? string.Empty).Trim().ToLowerInvariant();
            string modelAsset = modelKey switch
            {
                "clio" => "model_clio.jpg",
                "megane" => "model_megane.jpg",
                "egea" => "model_egea.jpg",
                "500" => "model_500.jpg",
                "corolla" => "model_corolla.jpg",
                "c-hr" => "model_chr.jpg",
                "2008" => "model_2008.jpg",
                "3008" => "model_3008.jpg",
                "320i" => "model_320i.jpg",
                "x5" => "model_x5.jpg",
                "c200" => "model_c200.jpg",
                "vito" => "model_vito.jpg",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(modelAsset))
            {
                var exact = DriveNovaTheme.LoadAssetImage(modelAsset);
                if (exact != null) return exact;
            }

            string fallback = (v.Category?.Name ?? string.Empty).ToLowerInvariant() switch
            {
                "economy" => "model_clio.jpg",
                "compact" => "model_corolla.jpg",
                "suv" => "model_2008.jpg",
                "luxury" => "model_320i.jpg",
                "van" => "model_vito.jpg",
                _ => "model_megane.jpg"
            };
            return DriveNovaTheme.LoadAssetImage(fallback);
        }

        private void UpdateTileTemplate()
        {
            var pal = DriveNovaTheme.Palette;
            string cardBg = DriveNovaTheme.ToHex(DriveNovaTheme.SurfaceColor);
            string border = DriveNovaTheme.ToHex(DriveNovaTheme.BorderColor);
            string titleColor = DriveNovaTheme.ToHex(DriveNovaTheme.TextColor);
            string mutedColor = DriveNovaTheme.ToHex(DriveNovaTheme.MutedTextColor);
            string accent = DriveNovaTheme.ToHex(pal.Accent);
            string accentText = DriveNovaTheme.ToHex(pal.AccentText);
            string priceColor = DriveNovaTheme.IsDark ? accent : DriveNovaTheme.ToHex(pal.Primary);

            _tileView.TileHtmlTemplate.Template = @"
<div class=""card"">
  <div class=""header"">
    <div class=""title-wrap"">
      <div class=""title"">${FullTitle}</div>
      <div class=""sub"">${Subtitle}</div>
    </div>
    <div class=""badge"" style=""background-color:${BadgeBgHex};color:${BadgeFgHex};"">${StatusText}</div>
  </div>
  <div class=""img-wrap"">
    <img src=""${CardImage}"" class=""car-img"" />
  </div>
  <div class=""specs"">
    <span class=""spec"">${SeatsText}</span>
    <span class=""spec"">· ${BagsText}</span>
    <span class=""spec"">· ${TransmissionText}</span>
    <span class=""spec"">· ${FuelText}</span>
  </div>
  <div class=""branch"">📍 ${BranchName}</div>
  <div class=""footer"">
    <div class=""price-wrap"">
      <span class=""price"">${DailyPriceText}</span><span class=""per"">${PerDayText}</span>
    </div>
    <div id=""btnRent"" class=""btn-rent"">${RentBtnText}</div>
  </div>
</div>";

            _tileView.TileHtmlTemplate.Styles = $@"
.card {{
  background-color: {cardBg};
  border: 1px solid {border};
  border-radius: 14px;
  padding: 14px 16px;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  font-family: 'Segoe UI';
}}
.card:hover {{
  border-color: {accent};
}}
.header {{
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
}}
.title {{
  font-size: 16px;
  font-weight: bold;
  color: {titleColor};
}}
.sub {{
  font-size: 11px;
  color: {mutedColor};
  margin-top: 2px;
}}
.badge {{
  padding: 3px 10px;
  border-radius: 10px;
  font-size: 10px;
  font-weight: bold;
}}
.img-wrap {{
  display: flex;
  justify-content: center;
  align-items: center;
  background-color: #12141A;
  border-radius: 10px;
  margin: 10px 0px;
  padding: 2px;
  height: 162px;
}}
.car-img {{
  width: 316px;
  height: 156px;
  border-radius: 8px;
}}
.specs {{
  font-size: 11px;
  color: {mutedColor};
}}
.spec {{
  margin-right: 4px;
}}
.branch {{
  font-size: 11px;
  color: {mutedColor};
  margin-top: 3px;
}}
.footer {{
  display: flex;
  justify-content: space-between;
  align-items: center;
  border-top: 1px solid {border};
  padding-top: 10px;
  margin-top: 8px;
}}
.price {{
  font-size: 20px;
  font-weight: bold;
  color: {priceColor};
}}
.per {{
  font-size: 11px;
  color: {mutedColor};
  margin-left: 2px;
}}
.btn-rent {{
  background-color: {accent};
  color: {accentText};
  font-size: 11px;
  font-weight: bold;
  padding: 8px 16px;
  border-radius: 16px;
}}";
        }

        private void OnTileHtmlClick(object? sender, TileViewHtmlElementMouseEventArgs e)
        {
            if (e.ElementId == "btnRent" && e.Row is VehicleCardItem item)
            {
                e.CancelBubble = true;
                RentVehicleRequested?.Invoke(this, item.Entity);
                if (RentVehicleRequested == null)
                    UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_RentSelected", $"{item.FullTitle} ({item.Plate})"));
            }
        }

        private Vehicle? GetSelectedVehicle()
        {
            object? row = _isCardMode
                ? _tileView.GetFocusedRow()
                : MainGridView.GetFocusedRow();
            return (row as VehicleCardItem)?.Entity;
        }

        protected override async Task OnAddAsync()
        {
            using var dlg = new VehicleEditorForm(_services.CreateVehicleService());
            if (dlg.ShowDialog(this) == DialogResult.OK)
                await LoadDataAsync();
        }

        protected override async Task OnEditAsync()
        {
            var selected = GetSelectedVehicle();
            if (selected == null)
            {
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                return;
            }
            using var dlg = new VehicleEditorForm(_services.CreateVehicleService(), selected);
            if (dlg.ShowDialog(this) == DialogResult.OK)
                await LoadDataAsync();
        }

        protected override async Task OnDeleteAsync()
        {
            var selected = GetSelectedVehicle();
            if (selected == null)
            {
                UiMessages.ShowInfo(LanguageManager.Instance.Get("Msg_SelectRow"));
                return;
            }
            if (!UiMessages.ConfirmDelete($"{selected.CarModel.Brand.Name} {selected.CarModel.Name} ({selected.Plate})"))
                return;

            await _services.CreateVehicleService().DeleteAsync(selected.Id);
            await LoadDataAsync();
        }

        public sealed class VehicleCardItem
        {
            public int Id { get; set; }
            public string Plate { get; set; } = string.Empty;
            public string BrandName { get; set; } = string.Empty;
            public string ModelName { get; set; } = string.Empty;
            public string FullTitle { get; set; } = string.Empty;
            public string Subtitle { get; set; } = string.Empty;
            public string CategoryLabel { get; set; } = string.Empty;
            public string BranchName { get; set; } = string.Empty;
            public int Year { get; set; }
            public string FuelText { get; set; } = string.Empty;
            public string TransmissionText { get; set; } = string.Empty;
            public int Mileage { get; set; }
            public decimal DailyPrice { get; set; }
            public string DailyPriceText { get; set; } = string.Empty;
            public string PerDayText { get; set; } = string.Empty;
            public string SeatsText { get; set; } = string.Empty;
            public string BagsText { get; set; } = string.Empty;
            public string StatusText { get; set; } = string.Empty;
            public string BadgeBgHex { get; set; } = "#E6F7EE";
            public string BadgeFgHex { get; set; } = "#008A43";
            public string RentBtnText { get; set; } = "RENT NOW";
            public Image? CardImage { get; set; }
            public Vehicle Entity { get; set; } = null!;
        }
    }
}
