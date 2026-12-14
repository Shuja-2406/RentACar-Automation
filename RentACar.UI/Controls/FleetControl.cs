using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Tile;
using RentACar.AI.Services;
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
        private readonly IAiService _ai;
        private readonly TileView _tileView;

        private readonly Panel _filterBar;
        private readonly FlowLayoutPanel _categoryChips;
        private readonly FlowLayoutPanel _brandChips;
        private readonly FlowLayoutPanel _rightFilters;
        private readonly TextEdit _txtSearch;
        private readonly DriveButton _btnAiSearch;
        private decimal? _aiMaxPrice;
        private string? _aiCity;
        private readonly DriveChip _chkAutoOnly;
        private readonly DriveChip _chkAvailOnly;
        private readonly DriveChip _btnViewCards;
        private readonly DriveChip _btnViewTable;
        private readonly LabelControl _lblCount;

        private List<Vehicle> _allVehicles = new();
        private string _selectedCategory = "ALL";
        private string _selectedBrand = "ALL";
        private bool _isCardMode = true;

        public event EventHandler<Vehicle>? RentVehicleRequested;

        protected override string TitleKey => "Menu_Fleet";
        protected override string SubtitleKey => "Page_Fleet_Sub";

        public FleetControl(AppServices services, IAiService ai)
        {
            _services = services;
            _ai = ai;

            // Animated Cards / Table pill toggle in right toolbar
            _btnViewTable = new DriveChip
            {
                GroupIndex = 10,
                Height = 36,
                SvgIcon = DriveNovaTheme.GetSvg("svgimages/dashboards/autofittogrid.svg"),
                Margin = new Padding(6, 1, 0, 0)
            };
            _btnViewCards = new DriveChip
            {
                GroupIndex = 10,
                Height = 36,
                Checked = true,
                SvgIcon = DriveNovaTheme.GetSvg("svgimages/dashboards/cards.svg"),
                Margin = new Padding(6, 1, 0, 0)
            };
            _btnViewCards.CheckedChanged += (_, _) => { if (_btnViewCards.Checked) SwitchView(cards: true); };
            _btnViewTable.CheckedChanged += (_, _) => { if (_btnViewTable.Checked) SwitchView(cards: false); };

            _lblCount = new LabelControl { Margin = new Padding(0, 10, 14, 0) };
            _lblCount.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            RightActionsPanel.Controls.Add(_btnViewTable);
            RightActionsPanel.Controls.Add(_btnViewCards);
            RightActionsPanel.Controls.Add(_lblCount);

            // Clean 3-row Filter Bar (zero overlap at any DPI, supports all 9 brands cleanly)
            _filterBar = new Panel { Dock = DockStyle.Top, Height = 132, Padding = new Padding(0, 4, 0, 6) };

            var row1 = new Panel { Dock = DockStyle.Top, Height = 40 };
            _categoryChips = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                Padding = new Padding(0, 3, 0, 0)
            };

            _rightFilters = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 3, 0, 0)
            };

            _chkAvailOnly = new DriveChip { Height = 32, Margin = new Padding(8, 0, 0, 0) };
            _chkAutoOnly = new DriveChip { Height = 32, Margin = new Padding(8, 0, 0, 0) };
            _chkAvailOnly.CheckedChanged += (_, _) => ApplyFilter();
            _chkAutoOnly.CheckedChanged += (_, _) => ApplyFilter();

            _rightFilters.Controls.Add(_chkAvailOnly);
            _rightFilters.Controls.Add(_chkAutoOnly);
            row1.Controls.Add(_categoryChips);
            row1.Controls.Add(_rightFilters);

            _brandChips = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 38,
                WrapContents = false,
                AutoScroll = false,
                Padding = new Padding(0, 3, 0, 0)
            };

            var row3 = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 4, 0, 4) };
            _btnAiSearch = new DriveButton { Dock = DockStyle.Right, Size = new Size(140, 36), CornerRadius = 18, ButtonStyle = DriveButtonStyle.Primary, Text = "✨ AI Search" };
            _btnAiSearch.Click += async (_, _) => await RunAiSearchAsync();

            var searchPad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 12, 0) };
            _txtSearch = new TextEdit { Dock = DockStyle.Fill };
            _txtSearch.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);
            _txtSearch.EditValueChanged += (_, _) => { _aiMaxPrice = null; _aiCity = null; ApplyFilter(); };
            searchPad.Controls.Add(_txtSearch);
            row3.Controls.Add(searchPad);
            row3.Controls.Add(_btnAiSearch);

            _filterBar.Controls.Add(row3);
            _filterBar.Controls.Add(_brandChips);
            _filterBar.Controls.Add(row1);

            Controls.Add(_filterBar);
            Controls.SetChildIndex(Grid, 0);
            Controls.SetChildIndex(_filterBar, 1);
            Controls.SetChildIndex(ToolbarPanel, 2);
            Controls.SetChildIndex(HeaderPanel, 3);

            MainGridView.OptionsFind.AlwaysVisible = false;
            BuildTableColumns();
            AppCurrency.Instance.AttachGridCurrency(MainGridView, "DailyPrice");
            AppCurrency.Instance.CurrencyChanged += OnCurrencyChanged;

            // Showroom HTML/CSS TileView — strictly 3 large, clear cars per row
            _tileView = new TileView(Grid);
            _tileView.OptionsTiles.LayoutMode = TileViewLayoutMode.Default;
            _tileView.OptionsTiles.Orientation = Orientation.Vertical;
            _tileView.OptionsTiles.ColumnCount = 3;
            _tileView.OptionsTiles.ItemSize = new Size(374, 415);
            _tileView.OptionsTiles.IndentBetweenItems = 18;
            _tileView.OptionsTiles.Padding = new Padding(4);
            _tileView.OptionsTiles.AllowItemHover = true;
            _tileView.OptionsHtmlTemplate.ItemAutoHeight = true;
            _tileView.OptionsBehavior.AutoPopulateColumns = true;
            _tileView.HtmlElementMouseClick += OnTileHtmlClick;
            _tileView.ItemDoubleClick += async (_, _) => await RunSafeAsync(OnEditAsync);

            Grid.ViewCollection.Add(_tileView);
            Grid.MainView = _tileView;
            Grid.Resize += (_, _) => UpdateTileCardWidth();

            BuildCategoryChips();
            ApplyLanguage();
            Load += async (_, _) =>
            {
                UpdateTileCardWidth();
                await LoadDataAsync();
            };
        }

        private void UpdateTileCardWidth()
        {
            if (_tileView == null || Grid.ClientSize.Width < 300) return;
            int avail = Grid.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 20;
            int cardW = Math.Max(362, (avail - 36) / 3); // 3 cards + 2 x 18px indents
            if (Math.Abs(_tileView.OptionsTiles.ItemSize.Width - cardW) >= 4)
                _tileView.OptionsTiles.ItemSize = new Size(cardW, 415);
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
                var chip = new DriveChip
                {
                    GroupIndex = 1,
                    Tag = cat,
                    Checked = cat == _selectedCategory,
                    Height = 32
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
                var chip = new DriveChip
                {
                    GroupIndex = 2,
                    Tag = brand,
                    Checked = brand == _selectedBrand,
                    Height = 30,
                    Margin = new Padding(0, 0, 6, 0),
                    Text = brand == "ALL" ? LanguageManager.Instance.Get("Fleet_All") : brand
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

        protected override void ApplyCrudTheme()
        {
            base.ApplyCrudTheme();
            if (_tileView != null)
                UpdateTileTemplate();
            if (_lblCount != null)
                _lblCount.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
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
            _btnAiSearch.Text = lm.IsTurkish ? "✨ AI Ara" : "✨ AI Search";
            _btnAiSearch.FitWidth(134);
            _txtSearch.Properties.NullValuePrompt = lm.Get("Search_Placeholder");
            _txtSearch.Properties.NullValuePromptShowForEmptyValue = true;

            foreach (DriveChip chip in _categoryChips.Controls)
            {
                if (chip.Tag is string tag)
                    chip.Text = tag == "ALL" ? lm.Get("Fleet_All") : UiMessages.TranslateCategory(tag);
            }
            foreach (DriveChip chip in _brandChips.Controls)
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
                if (_aiMaxPrice.HasValue && v.DailyPrice > _aiMaxPrice.Value)
                    return false;
                if (!string.IsNullOrEmpty(_aiCity) && !v.Branch.City.Contains(_aiCity, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (!string.IsNullOrEmpty(q) && !_aiMaxPrice.HasValue && string.IsNullOrEmpty(_aiCity))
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
        }

        private async Task RunAiSearchAsync()
        {
            string query = _txtSearch.Text.Trim();
            if (string.IsNullOrEmpty(query)) return;
            _btnAiSearch.Enabled = false;
            try
            {
                var f = await _ai.ParseFleetSearchAsync(query);
                _selectedCategory = f.Category ?? "ALL";
                foreach (DriveChip chip in _categoryChips.Controls)
                    if (chip.Tag is string tag) chip.Checked = string.Equals(tag, _selectedCategory, StringComparison.OrdinalIgnoreCase);

                _chkAutoOnly.Checked = string.Equals(f.Transmission, "Automatic", StringComparison.OrdinalIgnoreCase);
                _aiMaxPrice = f.MaxDailyPrice;
                _aiCity = f.City;
                ApplyFilter();
            }
            catch (Exception ex)
            {
                UiMessages.ShowError(ex);
            }
            finally
            {
                _btnAiSearch.Enabled = true;
            }
        }

        private static VehicleCardItem ToCardItem(Vehicle v, LanguageManager lm)
        {
            var (badgeBg, badgeFg) = v.Status switch
            {
                VehicleStatus.Available => ("#103527", "#34D399"),
                VehicleStatus.Rented => ("#13294B", "#60A5FA"),
                VehicleStatus.Reserved => ("#3B2B0A", "#FBBF24"),
                VehicleStatus.Maintenance => ("#3D1F0D", "#FB923C"),
                _ => ("#272A36", "#CBD5E1")
            };

            return new VehicleCardItem
            {
                Id = v.Id,
                Plate = v.Plate,
                BrandName = v.CarModel.Brand.Name,
                ModelName = v.CarModel.Name,
                FullTitle = $"{v.CarModel.Brand.Name} {v.CarModel.Name}",
                Subtitle = $"{v.Year} {UiMessages.TranslateCategory(v.Category.Name)} · {v.Plate}",
                CategoryLabel = UiMessages.TranslateCategory(v.Category.Name),
                BranchName = v.Branch.Name,
                Year = v.Year,
                FuelText = v.FuelType.Translate(),
                TransmissionText = v.Transmission.Translate(),
                Mileage = v.Mileage,
                DailyPrice = v.DailyPrice,
                DailyPriceText = AppCurrency.Instance.Format(v.DailyPrice),
                PerDayText = lm.Get("Fleet_PerDay"),
                PriceLine = AppCurrency.Instance.FormatPerDay(v.DailyPrice, lm.Get("Fleet_PerDay")),
                SpecsLine = $"{lm.Get("Fleet_Seats", v.Seats)} · {lm.Get("Fleet_Bags", v.LuggageCount)} · {v.Transmission.Translate()} · {v.FuelType.Translate()}",
                StatusText = v.Status.Translate(),
                BadgeBgHex = badgeBg,
                BadgeFgHex = badgeFg,
                RentBtnText = lm.Get("Btn_Rent"),
                CardImage = VehicleImageResolver.ResolveCardThumbnail(v, 330, 220),
                Entity = v
            };
        }

        private void UpdateTileTemplate()
        {
            var pal = DriveNovaTheme.Palette;
            string cardBg = DriveNovaTheme.ToHex(DriveNovaTheme.SurfaceColor);
            string border = DriveNovaTheme.ToHex(DriveNovaTheme.BorderColor);
            string titleColor = DriveNovaTheme.ToHex(DriveNovaTheme.TextColor);
            string mutedColor = DriveNovaTheme.ToHex(DriveNovaTheme.MutedTextColor);
            string accent = DriveNovaTheme.ToHex(pal.Accent);
            string accentHover = DriveNovaTheme.ToHex(pal.AccentHover);
            string accentText = DriveNovaTheme.ToHex(pal.AccentText);
            string priceColor = DriveNovaTheme.IsDark ? "#FFFFFF" : DriveNovaTheme.ToHex(pal.Primary);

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
  <div class=""specs"">${SpecsLine}</div>
  <div class=""branch"">${BranchName}</div>
  <div class=""footer"">
    <div class=""price"">${PriceLine}</div>
    <div id=""btnRent"" class=""btn-rent"">${RentBtnText}</div>
  </div>
</div>";

            _tileView.TileHtmlTemplate.Styles = $@"
.card {{
  background-color: {cardBg};
  border: 1px solid {border};
  border-radius: 14px;
  padding: 12px 14px;
  display: flex;
  flex-direction: column;
  font-family: 'Segoe UI';
}}
.card:hover {{
  border-color: {accentHover};
}}
.header {{
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
}}
.title {{
  font-size: 14px;
  font-weight: bold;
  color: {titleColor};
}}
.sub {{
  font-size: 10.5px;
  color: {mutedColor};
  margin-top: 2px;
}}
.badge {{
  padding: 3px 9px;
  border-radius: 10px;
  font-size: 10px;
  font-weight: bold;
}}
.img-wrap {{
  display: flex;
  justify-content: center;
  align-items: center;
  background-color: #101218;
  border-radius: 10px;
  margin: 8px 0px;
  padding: 0px;
}}
.car-img {{
  width: 330px;
  height: 220px;
  border-radius: 10px;
}}
.specs {{
  font-size: 10.5px;
  color: {mutedColor};
}}
.branch {{
  font-size: 10.5px;
  color: {mutedColor};
  margin-top: 2px;
}}
.footer {{
  display: flex;
  justify-content: space-between;
  align-items: center;
  border-top: 1px solid {border};
  padding-top: 9px;
  margin-top: 8px;
}}
.price {{
  font-size: 16px;
  font-weight: bold;
  color: {priceColor};
}}
.btn-rent {{
  background-color: {accent};
  color: {accentText};
  font-size: 10.5px;
  font-weight: bold;
  padding: 6px 14px;
  border-radius: 14px;
}}
.btn-rent:hover {{
  background-color: {accentHover};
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

        private void OnCurrencyChanged(object? sender, EventArgs e) => ApplyFilter();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                AppCurrency.Instance.CurrencyChanged -= OnCurrencyChanged;
            base.Dispose(disposing);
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
            public string PriceLine { get; set; } = string.Empty;
            public string SpecsLine { get; set; } = string.Empty;
            public string StatusText { get; set; } = string.Empty;
            public string BadgeBgHex { get; set; } = "#103527";
            public string BadgeFgHex { get; set; } = "#34D399";
            public string RentBtnText { get; set; } = "RENT NOW";
            public Image? CardImage { get; set; }
            public Vehicle Entity { get; set; } = null!;
        }
    }
}
