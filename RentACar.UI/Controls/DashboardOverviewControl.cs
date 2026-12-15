using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using RentACar.Business.Services;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class DashboardOverviewControl : XtraUserControl, ILocalizable
    {
        private readonly AppServices _services;
        private readonly string _userFullName;
        private readonly Action<string> _navigate;

        private readonly BufferedPanel _heroPanel;
        private readonly LabelControl _lblWelcome;
        private readonly LabelControl _lblHeroSub;
        private readonly DriveButton _btnBrowseFleet;
        private readonly DriveButton _btnNewRental;
        private float _shimmerX = -180f;
        private readonly Dictionary<(string File, int W, int H), Bitmap> _scaledSlideCache = new();

        private readonly TableLayoutPanel _kpiRow;
        private readonly KpiCard _cardTotal;
        private readonly KpiCard _cardAvailable;
        private readonly KpiCard _cardRented;
        private readonly KpiCard _cardRevenue;
        private readonly KpiCard _cardOverdue;

        // Flicker-free Animated Showroom Carousel + Animated Revenue Chart
        private readonly BufferedPanel _showroomCard;
        private readonly ChartControl _revenueChart;
        private readonly Series _revenueSeries;
        private readonly LabelControl _lblShowroomTitle;
        private readonly LabelControl _lblShowroomSub;
        private readonly LabelControl _lblCarName;
        private readonly LabelControl _lblCarMeta;
        private readonly LabelControl _lblCarPrice;
        private readonly DriveButton _btnPrevSlide;
        private readonly DriveButton _btnNextSlide;
        private readonly System.Windows.Forms.Timer _carouselTimer;
        private int _slideIndex;
        private int _prevSlideIndex;
        private float _fadeAlpha = 1f;

        private readonly (string ModelFile, string Name, string Meta, decimal TryPrice)[] _slides =
        {
            ("model_lambo_huracan.jpg", "LAMBORGHINI HURACÁN · TECNICA", "V10 Gasoline · Automatic · Rosso Mars · Istanbul", 18500m),
            ("model_lambo_urus.jpg", "LAMBORGHINI URUS · PERFORMANTE", "V8 Twin-Turbo · Automatic · Nero Noctis · Istanbul", 14500m),
            ("model_audi_q7.jpg", "AUDI Q7 · QUATTRO FLAGSHIP", "Diesel · Automatic · 7 Seats · Mythos Black", 6800m),
            ("model_x5.jpg", "BMW X5 · FLAGSHIP SUV", "3.0L Diesel · Automatic · 5 Seats · Istanbul Airport", 6200m),
            ("model_audi_a4.jpg", "AUDI A4 · S-LINE EXECUTIVE", "Hybrid · Automatic · Daytona Grey · Istanbul", 4900m),
            ("model_c200.jpg", "MERCEDES-BENZ C200 · LUXURY", "Hybrid · Automatic · Selenite Silver · Ankara", 4800m),
            ("model_vw_golf.jpg", "VOLKSWAGEN GOLF · SPORT", "Gasoline · Automatic · Royal Red · Istanbul", 1950m),
            ("model_suzuki_swift.jpg", "SUZUKI SWIFT · URBAN HYBRID", "Hybrid · Automatic · Pearl Red · Istanbul Airport", 1200m)
        };

        public DashboardOverviewControl(AppServices services, string userFullName, Action<string> navigate)
        {
            _services = services;
            _userFullName = userFullName;
            _navigate = navigate;

            Dock = DockStyle.Fill;
            Padding = new Padding(24, 14, 24, 20);
            DoubleBuffered = true;

            _heroPanel = new BufferedPanel
            {
                Dock = DockStyle.Top,
                Height = 216
            };
            _heroPanel.Paint += PaintHero;
            _heroPanel.Resize += (_, _) => DriveNovaTheme.ApplyRoundedRegion(_heroPanel, 16);

            _lblWelcome = new LabelControl
            {
                Location = new Point(30, 24),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 860
            };
            _lblWelcome.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 25f, FontStyle.Bold);
            _lblWelcome.Appearance.ForeColor = Color.White;
            _lblWelcome.Appearance.BackColor = Color.Transparent;
            _lblWelcome.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

            _lblHeroSub = new LabelControl
            {
                Location = new Point(32, 78),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 740
            };
            _lblHeroSub.Appearance.Font = new Font("Segoe UI", 10f);
            _lblHeroSub.Appearance.ForeColor = Color.FromArgb(215, 222, 236);
            _lblHeroSub.Appearance.BackColor = Color.Transparent;
            _lblHeroSub.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

            _btnBrowseFleet = new DriveButton { Location = new Point(32, 128), Size = new Size(192, 42), CornerRadius = 21, ButtonStyle = DriveButtonStyle.Primary };
            _btnBrowseFleet.Click += (_, _) => _navigate("fleet");

            _btnNewRental = new DriveButton { Location = new Point(236, 128), Size = new Size(182, 42), CornerRadius = 21, ButtonStyle = DriveButtonStyle.Ghost };
            _btnNewRental.Click += (_, _) => _navigate("new_rental");

            _heroPanel.Controls.AddRange(new Control[] { _lblWelcome, _lblHeroSub, _btnBrowseFleet, _btnNewRental });

            _kpiRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 148,
                ColumnCount = 5,
                RowCount = 1,
                Padding = new Padding(0, 16, 0, 0)
            };
            for (int i = 0; i < 5; i++)
                _kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            _kpiRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _cardTotal = new KpiCard(() => DriveNovaTheme.Palette.Primary);
            _cardAvailable = new KpiCard(() => DriveNovaTheme.StatusAvailable);
            _cardRented = new KpiCard(() => DriveNovaTheme.StatusRented);
            _cardRevenue = new KpiCard(() => DriveNovaTheme.Palette.PrimaryHover);
            _cardOverdue = new KpiCard(() => DriveNovaTheme.StatusOverdue);

            _kpiRow.Controls.Add(_cardTotal, 0, 0);
            _kpiRow.Controls.Add(_cardAvailable, 1, 0);
            _kpiRow.Controls.Add(_cardRented, 2, 0);
            _kpiRow.Controls.Add(_cardRevenue, 3, 0);
            _kpiRow.Controls.Add(_cardOverdue, 4, 0);

            // Bottom split: Left (56%) Animated Showroom Carousel, Right (44%) Animated 6-Month Revenue Chart
            var bottomGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 16, 0, 0)
            };
            bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
            bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            bottomGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _showroomCard = new BufferedPanel { Dock = DockStyle.Fill, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 14, 0) };
            _showroomCard.Paint += PaintShowroom;
            _showroomCard.Resize += (_, _) =>
            {
                DriveNovaTheme.ApplyRoundedRegion(_showroomCard, 16);
                LayoutShowroomTexts();
            };
            _showroomCard.Click += (_, _) => _navigate("fleet");

            _revenueChart = new ChartControl
            {
                Dock = DockStyle.Fill,
                AnimationStartMode = ChartAnimationMode.OnDataChanged,
                BorderOptions = { Visibility = DefaultBoolean.False },
                Legend = { Visibility = DefaultBoolean.False }
            };
            _revenueSeries = new Series("Revenue", ViewType.Bar);
            if (_revenueSeries.View is BarSeriesView bv)
            {
                bv.Color = DriveNovaTheme.Palette.Primary;
                bv.FillStyle.FillMode = DevExpress.XtraCharts.FillMode.Solid;
                bv.BarWidth = 0.55;
            }
            _revenueChart.Series.Add(_revenueSeries);
            _revenueChart.Titles.Add(new ChartTitle { Text = "6-Month Revenue (₺)", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) });

            var chartWrap = new BufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            chartWrap.Paint += (_, e) =>
            {
                using var b = new SolidBrush(DriveNovaTheme.SurfaceColor);
                e.Graphics.FillRectangle(b, chartWrap.ClientRectangle);
                using var p = new Pen(DriveNovaTheme.BorderColor, 1f);
                e.Graphics.DrawRectangle(p, 0, 0, chartWrap.Width - 1, chartWrap.Height - 1);
            };
            chartWrap.Controls.Add(_revenueChart);

            bottomGrid.Controls.Add(_showroomCard, 0, 0);
            bottomGrid.Controls.Add(chartWrap, 1, 0);

            _lblShowroomTitle = new LabelControl { Location = new Point(22, 18), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 300 };
            _lblShowroomTitle.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _lblShowroomTitle.Appearance.BackColor = Color.Transparent;

            _lblCarName = new LabelControl { Location = new Point(22, 44), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 300 };
            _lblCarName.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 20f, FontStyle.Bold);
            _lblCarName.Appearance.ForeColor = Color.White;
            _lblCarName.Appearance.BackColor = Color.Transparent;
            _lblCarName.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _lblCarMeta = new LabelControl { Location = new Point(24, 98), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 300 };
            _lblCarMeta.Appearance.Font = new Font("Segoe UI", 9f);
            _lblCarMeta.Appearance.ForeColor = Color.FromArgb(196, 204, 222);
            _lblCarMeta.Appearance.BackColor = Color.Transparent;
            _lblCarMeta.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _lblCarPrice = new LabelControl { Location = new Point(24, 146), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 280 };
            _lblCarPrice.Appearance.Font = new Font("Bahnschrift SemiBold", 20f, FontStyle.Bold);
            _lblCarPrice.Appearance.BackColor = Color.Transparent;

            _lblShowroomSub = new LabelControl { Location = new Point(24, 194), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 300 };
            _lblShowroomSub.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
            _lblShowroomSub.Appearance.ForeColor = Color.FromArgb(152, 162, 182);
            _lblShowroomSub.Appearance.BackColor = Color.Transparent;
            _lblShowroomSub.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _btnPrevSlide = new DriveButton { Location = new Point(24, 240), Size = new Size(40, 32), CornerRadius = 16, ButtonStyle = DriveButtonStyle.Ghost, Text = "◀" };
            _btnNextSlide = new DriveButton { Location = new Point(72, 240), Size = new Size(40, 32), CornerRadius = 16, ButtonStyle = DriveButtonStyle.Ghost, Text = "▶" };
            _btnPrevSlide.Click += (_, _) => AdvanceSlide(-1);
            _btnNextSlide.Click += (_, _) => AdvanceSlide(+1);

            _showroomCard.Controls.AddRange(new Control[]
            {
                _lblShowroomTitle, _lblCarName, _lblCarMeta, _lblCarPrice, _lblShowroomSub,
                _btnPrevSlide, _btnNextSlide
            });

            Controls.Add(bottomGrid);
            Controls.Add(_kpiRow);
            Controls.Add(_heroPanel);

            // 120Hz smooth crimson racing light sweep on hero banner
            MotionHelper.RunLoop(_heroPanel, dt =>
            {
                _shimmerX += 460f * dt;
                if (_shimmerX > _heroPanel.Width + 240) _shimmerX = -200f;
                if (_heroPanel.IsHandleCreated && Visible)
                    _heroPanel.Invalidate(new Rectangle(0, 0, _heroPanel.Width, 5));
                return true;
            });

            _carouselTimer = new System.Windows.Forms.Timer { Interval = 4200 };
            _carouselTimer.Tick += (_, _) =>
            {
                if (Visible && IsHandleCreated) AdvanceSlide(+1);
            };
            _carouselTimer.Start();

            LanguageManager.Instance.LanguageChanged += OnLangChanged;
            AppCurrency.Instance.CurrencyChanged += OnCurrencyChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            UpdateSlideTexts();
            ApplyTheme();
            ApplyLanguage();
            Load += async (_, _) => await RefreshAsync();
        }

        private void AdvanceSlide(int delta)
        {
            _prevSlideIndex = _slideIndex;
            _slideIndex = (_slideIndex + delta + _slides.Length) % _slides.Length;
            UpdateSlideTexts();
            _fadeAlpha = 0f;
            MotionHelper.Animate(_showroomCard, 420, p =>
            {
                _fadeAlpha = p;
                _showroomCard.Invalidate();
            });
        }

        private void LayoutShowroomTexts()
        {
            if (_lblShowroomTitle == null || _lblCarName == null || _lblCarMeta == null || _lblCarPrice == null || _lblShowroomSub == null)
                return;

            int leftW = Math.Max(220, (_showroomCard.Width / 2) - 28);
            _lblShowroomTitle.Width = leftW;
            _lblCarName.Width = leftW;
            _lblCarMeta.Width = leftW;
            _lblCarPrice.Width = leftW;
            _lblShowroomSub.Width = leftW;

            _lblShowroomTitle.Top = 18;
            _lblCarName.Top = _lblShowroomTitle.Bottom + 6;
            _lblCarMeta.Top = _lblCarName.Bottom + 6;
            _lblCarPrice.Top = _lblCarMeta.Bottom + 10;
            _lblShowroomSub.Top = _lblCarPrice.Bottom + 8;

            int btnY = Math.Min(_showroomCard.Height - 48, Math.Max(_lblShowroomSub.Bottom + 14, 224));
            if (_btnPrevSlide != null) _btnPrevSlide.Top = btnY;
            if (_btnNextSlide != null) _btnNextSlide.Top = btnY;
        }

        private void UpdateSlideTexts()
        {
            var s = _slides[_slideIndex];
            _lblCarName.Text = s.Name;
            _lblCarMeta.Text = s.Meta;
            _lblCarPrice.Text = AppCurrency.Instance.FormatPerDay(s.TryPrice, LanguageManager.Instance.Get("Fleet_PerDay"));
            LayoutShowroomTexts();
        }

        private void PaintHero(object? sender, PaintEventArgs e)
        {
            var rect = _heroPanel.ClientRectangle;
            if (rect.Width <= 0 || rect.Height <= 0) return;

            var pal = DriveNovaTheme.Palette;
            var img = DriveNovaTheme.LoadAssetImage("hero_dashboard_carbon.jpg");
            if (img != null)
            {
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float scale = Math.Max((float)rect.Width / img.Width, (float)rect.Height / img.Height);
                int w = (int)(img.Width * scale);
                int h = (int)(img.Height * scale);
                e.Graphics.DrawImage(img, (rect.Width - w) / 2, (rect.Height - h) / 2, w, h);

                using var scrim = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(235, 11, 12, 16),
                    Color.FromArgb(40, 11, 12, 16),
                    0f);
                e.Graphics.FillRectangle(scrim, rect);
            }
            else
            {
                DriveNovaTheme.PaintCarbonSurface(e.Graphics, rect);
            }

            using var sweep = new LinearGradientBrush(
                new RectangleF(_shimmerX, 0, 180, 4),
                Color.Transparent,
                pal.PrimaryHover,
                0f);
            sweep.SetBlendTriangularShape(0.5f);
            e.Graphics.FillRectangle(sweep, _shimmerX, 0, 180, 4);
        }

        private Bitmap? GetScaledSlide(string file, int maxW, int maxH)
        {
            var key = (file, maxW, maxH);
            if (_scaledSlideCache.TryGetValue(key, out var cached)) return cached;

            var src = DriveNovaTheme.LoadAssetImage(file);
            if (src == null) return null;

            float scale = Math.Min((float)maxW / src.Width, (float)maxH / src.Height);
            int w = Math.Max(1, (int)(src.Width * scale));
            int h = Math.Max(1, (int)(src.Height * scale));
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, 0, 0, w, h);
            }
            _scaledSlideCache[key] = bmp;
            return bmp;
        }

        private void PaintShowroom(object? sender, PaintEventArgs e)
        {
            var rect = _showroomCard.ClientRectangle;
            if (rect.Width <= 0 || rect.Height <= 0) return;

            var pal = DriveNovaTheme.Palette;
            DriveNovaTheme.PaintCarbonSurface(e.Graphics, rect, addCrimsonEdgeGlow: true);

            int imgBoxW = Math.Max(220, rect.Width / 2 - 14);
            int imgBoxH = Math.Max(150, rect.Height - 28);
            var imgRect = new Rectangle(rect.Width - imgBoxW - 14, (rect.Height - imgBoxH) / 2, imgBoxW, imgBoxH);

            // 120Hz Slide + Crossfade transition!
            if (_fadeAlpha < 0.995f)
            {
                var prevImg = GetScaledSlide(_slides[_prevSlideIndex].ModelFile, imgBoxW, imgBoxH);
                if (prevImg != null)
                {
                    int outOffset = (int)Math.Round(-26f * _fadeAlpha);
                    var outRect = new Rectangle(imgRect.X + outOffset, imgRect.Y, imgRect.Width, imgRect.Height);
                    DrawAlphaImage(e.Graphics, prevImg, outRect, 1f - _fadeAlpha);
                }
            }
            var curImg = GetScaledSlide(_slides[_slideIndex].ModelFile, imgBoxW, imgBoxH);
            if (curImg != null)
            {
                int inOffset = (int)Math.Round(34f * (1f - _fadeAlpha));
                var inRect = new Rectangle(imgRect.X + inOffset, imgRect.Y, imgRect.Width, imgRect.Height);
                DrawAlphaImage(e.Graphics, curImg, inRect, _fadeAlpha);
            }

            int dotX = 124;
            int dotY = 253;
            for (int i = 0; i < _slides.Length; i++)
            {
                bool active = i == _slideIndex;
                int w = active ? 24 : 8;
                using var b = new SolidBrush(active ? pal.PrimaryHover : Color.FromArgb(90, 255, 255, 255));
                e.Graphics.FillRectangle(b, dotX, dotY, w, 6);
                dotX += w + 7;
            }
        }

        private static void DrawAlphaImage(Graphics g, Bitmap img, Rectangle bounds, float alpha)
        {
            if (alpha <= 0.01f) return;
            var dst = new Rectangle(bounds.X + (bounds.Width - img.Width) / 2, bounds.Y + (bounds.Height - img.Height) / 2, img.Width, img.Height);

            if (alpha >= 0.99f)
            {
                g.DrawImageUnscaled(img, dst.X, dst.Y);
                return;
            }

            using var ia = new ImageAttributes();
            var cm = new ColorMatrix { Matrix33 = Math.Clamp(alpha, 0f, 1f) };
            ia.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            g.DrawImage(img, dst, 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
        }

        private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

        private void ApplyTheme()
        {
            BackColor = DriveNovaTheme.CanvasColor;
            _btnBrowseFleet.Invalidate();
            _btnNewRental.Invalidate();
            _btnPrevSlide.Invalidate();
            _btnNextSlide.Invalidate();

            _lblShowroomTitle.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;
            _lblCarPrice.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;

            _cardTotal.ApplyTheme();
            _cardAvailable.ApplyTheme();
            _cardRented.ApplyTheme();
            _cardRevenue.ApplyTheme();
            _cardOverdue.ApplyTheme();
            _heroPanel.Invalidate();
            _showroomCard.Invalidate();
        }

        private void OnLangChanged(object? sender, EventArgs e)
        {
            ApplyLanguage();
            UpdateSlideTexts();
            _ = RefreshAsync();
        }

        private void OnCurrencyChanged(object? sender, EventArgs e)
        {
            UpdateSlideTexts();
            _ = RefreshAsync();
        }

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            _lblWelcome.Text = lm.Get("Dash_Welcome", _userFullName);
            _lblHeroSub.Text = lm.Get("Page_Dashboard_Sub");
            _lblHeroSub.Top = _lblWelcome.Bottom + 6;
            _btnBrowseFleet.Top = Math.Max(126, _lblHeroSub.Bottom + 16);
            _btnNewRental.Top = _btnBrowseFleet.Top;
            _btnBrowseFleet.Text = lm.Get("Menu_Fleet");
            _btnBrowseFleet.FitWidth(182);
            _btnNewRental.Text = lm.Get("Menu_NewRental");
            _btnNewRental.FitWidth(172);
            _btnNewRental.Left = _btnBrowseFleet.Right + 14;
            _lblShowroomTitle.Text = lm.Get("Dash_ShowroomTitle");
            _lblShowroomSub.Text = lm.Get("Dash_ShowroomSub");
            LayoutShowroomTexts();
            _cardTotal.SetTitle(lm.Get("Dash_TotalFleet"));
            _cardAvailable.SetTitle(lm.Get("Dash_Available"));
            _cardRented.SetTitle(lm.Get("Dash_Rented"));
            _cardRevenue.SetTitle(lm.Get("Dash_MonthRevenue"));
            _cardOverdue.SetTitle(lm.Get("Dash_OverdueAlert"));
        }

        public async Task RefreshAsync()
        {
            try
            {
                var summary = await _services.CreateDashboardService().GetSummaryAsync();
                int total = Math.Max(1, summary.TotalVehicles);
                _cardTotal.AnimateInt(summary.TotalVehicles, 1f);
                _cardAvailable.AnimateInt(summary.AvailableVehicles, summary.AvailableVehicles / (float)total);
                _cardRented.AnimateInt(summary.RentedVehicles, summary.RentedVehicles / (float)total);
                _cardRevenue.AnimateCurrency(summary.MonthRevenue, 0.85f);
                _cardOverdue.AnimateInt(summary.OverdueRentalsCount, Math.Min(1f, summary.OverdueRentalsCount / 5f));

                _revenueSeries.Points.Clear();
                foreach (var pt in summary.MonthlyRevenue)
                    _revenueSeries.Points.Add(new SeriesPoint(pt.MonthLabel, (double)AppCurrency.Instance.ConvertFromTry(pt.Revenue)));
                if (_revenueSeries.View is BarSeriesView bv)
                    bv.Color = DriveNovaTheme.Palette.Primary;
                _revenueChart.Animate();
            }
            catch
            {
                // Keep UI responsive
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _carouselTimer.Dispose();
                foreach (var bmp in _scaledSlideCache.Values) bmp.Dispose();
                _scaledSlideCache.Clear();
                LanguageManager.Instance.LanguageChanged -= OnLangChanged;
                AppCurrency.Instance.CurrencyChanged -= OnCurrencyChanged;
                DriveNovaTheme.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }

        private sealed class KpiCard : BufferedPanel
        {
            private readonly Func<Color> _accentSelector;
            private readonly LabelControl _lblTitle;
            private readonly LabelControl _lblValue;
            private float _barProgress;

            public KpiCard(Func<Color> accentSelector)
            {
                _accentSelector = accentSelector;
                Dock = DockStyle.Fill;
                Margin = new Padding(0, 0, 12, 0);
                Padding = new Padding(16, 16, 16, 16);

                _lblTitle = new LabelControl
                {
                    Dock = DockStyle.Top,
                    AutoSizeMode = LabelAutoSizeMode.Vertical
                };
                _lblTitle.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                _lblTitle.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

                _lblValue = new LabelControl
                {
                    Text = "0",
                    Dock = DockStyle.Fill,
                    AutoSizeMode = LabelAutoSizeMode.None,
                    Padding = new Padding(0, 6, 0, 8)
                };
                _lblValue.Appearance.Font = new Font("Bahnschrift SemiBold", 20f, FontStyle.Bold);
                _lblValue.Appearance.TextOptions.VAlignment = VertAlignment.Center;
                _lblValue.Appearance.TextOptions.Trimming = Trimming.None;

                Controls.Add(_lblValue);
                Controls.Add(_lblTitle);
                Paint += OnPaintCard;
                Resize += (_, _) => DriveNovaTheme.ApplyRoundedRegion(this, 12);
                ApplyTheme();
            }

            public void ApplyTheme()
            {
                BackColor = DriveNovaTheme.SurfaceColor;
                _lblTitle.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
                _lblValue.Appearance.ForeColor = DriveNovaTheme.IsDark ? Color.White : _accentSelector();
                Invalidate();
            }

            private void OnPaintCard(object? sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var acc = _accentSelector();
                using var borderPen = new Pen(DriveNovaTheme.BorderColor, 1f);
                e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

                int trackY = Height - 8;
                using var trackBrush = new SolidBrush(Color.FromArgb(35, acc));
                e.Graphics.FillRectangle(trackBrush, 16, trackY, Width - 32, 4);
                int fillW = (int)((Width - 32) * Math.Clamp(_barProgress, 0.05f, 1f));
                using var fillBrush = new SolidBrush(acc);
                e.Graphics.FillRectangle(fillBrush, 16, trackY, fillW, 4);
            }

            public void SetTitle(string title) => _lblTitle.Text = title;

            public void AnimateInt(int target, float ratio)
            {
                MotionHelper.Animate(this, 520, p =>
                {
                    _lblValue.Text = ((int)Math.Round(target * p)).ToString("N0", LanguageManager.Instance.CurrentCulture);
                    _barProgress = ratio * p;
                    Invalidate();
                });
            }

            public void AnimateCurrency(decimal target, float ratio)
            {
                string finalTxt = AppCurrency.Instance.Format(target);
                float fontSize = finalTxt.Length >= 9 ? 16.5f : 19.5f;
                if (Math.Abs(_lblValue.Appearance.Font.Size - fontSize) > 0.2f)
                    _lblValue.Appearance.Font = new Font("Bahnschrift SemiBold", fontSize, FontStyle.Bold);

                MotionHelper.Animate(this, 600, p =>
                {
                    decimal val = target * (decimal)p;
                    _lblValue.Text = AppCurrency.Instance.Format(val);
                    _barProgress = ratio * p;
                    Invalidate();
                });
            }
        }
    }
}
