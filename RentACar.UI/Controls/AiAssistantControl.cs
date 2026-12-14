using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using RentACar.AI.Services;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    public class AiAssistantControl : XtraUserControl, ILocalizable
    {
        private readonly AppServices _services;
        private readonly IAiService _ai;

        private readonly LabelControl _lblTitle;
        private readonly LabelControl _lblSub;
        private readonly FlowLayoutPanel _quickPrompts;
        private readonly FlowLayoutPanel _chatFeed;
        private readonly TextEdit _txtPrompt;
        private readonly DriveButton _btnSend;

        public event EventHandler<Vehicle>? RentVehicleRequested;

        public AiAssistantControl(AppServices services, IAiService ai)
        {
            _services = services;
            _ai = ai;

            Dock = DockStyle.Fill;
            Padding = new Padding(24, 16, 24, 18);

            var header = new Panel { Dock = DockStyle.Top, Height = 74 };
            _lblTitle = new LabelControl { Location = new Point(0, 0), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 700 };
            _lblTitle.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            _lblSub = new LabelControl { Location = new Point(2, 44), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 800 };
            _lblSub.Appearance.Font = new Font("Segoe UI", 9.5f);
            header.Controls.AddRange(new Control[] { _lblTitle, _lblSub });

            _quickPrompts = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            _chatFeed = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(4, 8, 12, 8)
            };

            var inputBar = new Panel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(0, 8, 0, 8) };
            _btnSend = new DriveButton { Dock = DockStyle.Right, Width = 140, CornerRadius = 19, ButtonStyle = DriveButtonStyle.Primary };
            _btnSend.Click += async (_, _) => await SendAsync();

            var inputPad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 12, 0) };
            _txtPrompt = new TextEdit { Dock = DockStyle.Fill };
            _txtPrompt.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);
            _txtPrompt.KeyDown += async (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await SendAsync();
                }
            };
            inputPad.Controls.Add(_txtPrompt);
            inputBar.Controls.Add(inputPad);
            inputBar.Controls.Add(_btnSend);

            Controls.Add(_chatFeed);
            Controls.Add(_quickPrompts);
            Controls.Add(inputBar);
            Controls.Add(header);

            LanguageManager.Instance.LanguageChanged += OnLangChanged;
            DriveNovaTheme.ThemeChanged += OnThemeChanged;
            ApplyTheme();
            ApplyLanguage();
            AddWelcomeMessage();
        }

        private void BuildQuickPrompts()
        {
            _quickPrompts.Controls.Clear();
            bool tr = LanguageManager.Instance.IsTurkish;
            string[] prompts = tr
                ? new[]
                {
                    "5 kişilik aile, Antalya, otomatik, 3500 TL altı",
                    "İstanbul'da lüks BMW veya Mercedes",
                    "En ekonomik müsait araçlar"
                }
                : new[]
                {
                    "Family of 5, Antalya, automatic, under 3500 TL",
                    "Luxury BMW or Mercedes in Istanbul",
                    "Most affordable economy cars available"
                };

            foreach (var p in prompts)
            {
                var text = p;
                var chip = new DriveChip { Text = text, Height = 30 };
                chip.Click += async (_, _) =>
                {
                    _txtPrompt.Text = text;
                    await SendAsync();
                };
                _quickPrompts.Controls.Add(chip);
            }
        }

        private void AddWelcomeMessage()
        {
            AddBubble(false, LanguageManager.Instance.Get("Ai_Welcome"), _ai.ProviderName, Array.Empty<Vehicle>());
        }

        private async Task SendAsync()
        {
            string q = _txtPrompt.Text.Trim();
            if (string.IsNullOrEmpty(q)) return;

            _txtPrompt.Text = string.Empty;
            _btnSend.Enabled = false;
            AddBubble(true, q, null, Array.Empty<Vehicle>());

            try
            {
                var fleet = (await _services.CreateVehicleService().GetAllAsync())
                    .Where(v => v.Status == VehicleStatus.Available)
                    .ToList();

                var resp = await _ai.AskAssistantAsync(q, fleet, LanguageManager.Instance.IsTurkish);
                var recCars = fleet.Where(v => resp.RecommendedVehicleIds.Contains(v.Id)).ToList();
                AddBubble(false, resp.ReplyText, resp.ProviderUsed, recCars);
            }
            catch (Exception ex)
            {
                AddBubble(false, LanguageManager.Instance.FormatException(ex), "Error", Array.Empty<Vehicle>());
            }
            finally
            {
                _btnSend.Enabled = true;
            }
        }

        private void AddBubble(bool isUser, string text, string? provider, IReadOnlyList<Vehicle> cars)
        {
            int bubbleW = Math.Max(480, _chatFeed.ClientSize.Width - 60);
            var panel = new BufferedPanel
            {
                Width = bubbleW,
                AutoSize = true,
                Padding = new Padding(16, 12, 16, 12),
                Margin = new Padding(isUser ? 80 : 0, 6, isUser ? 0 : 80, 6)
            };
            panel.Paint += (_, e) =>
            {
                var bg = isUser ? DriveNovaTheme.Palette.Primary : DriveNovaTheme.SurfaceColor;
                using var path = DriveNovaTheme.CreateRoundedRect(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), 14);
                using var b = new SolidBrush(bg);
                e.Graphics.FillPath(b, path);
                if (!isUser)
                {
                    using var p = new Pen(DriveNovaTheme.BorderColor, 1f);
                    e.Graphics.DrawPath(p, path);
                }
            };

            var stack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.Transparent
            };

            if (!isUser && !string.IsNullOrEmpty(provider))
            {
                var lblProv = new LabelControl { Text = $"✨ {provider}", AutoSizeMode = LabelAutoSizeMode.Vertical, Width = bubbleW - 36 };
                lblProv.Appearance.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
                lblProv.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;
                lblProv.Appearance.BackColor = Color.Transparent;
                stack.Controls.Add(lblProv);
            }

            var lblMsg = new LabelControl
            {
                Text = text,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = bubbleW - 36,
                Margin = new Padding(0, 4, 0, 4)
            };
            lblMsg.Appearance.Font = new Font("Segoe UI", 10f);
            lblMsg.Appearance.ForeColor = isUser ? Color.White : DriveNovaTheme.TextColor;
            lblMsg.Appearance.BackColor = Color.Transparent;
            lblMsg.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            lblMsg.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
            stack.Controls.Add(lblMsg);

            if (cars.Count > 0)
            {
                var carRow = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = Color.Transparent, Margin = new Padding(0, 8, 0, 0) };
                foreach (var car in cars)
                    carRow.Controls.Add(CreateMiniCarCard(car));
                stack.Controls.Add(carRow);
            }

            panel.Controls.Add(stack);
            _chatFeed.Controls.Add(panel);
            _chatFeed.ScrollControlIntoView(panel);
        }

        private Control CreateMiniCarCard(Vehicle car)
        {
            var card = new BufferedPanel
            {
                Size = new Size(252, 206),
                Margin = new Padding(0, 0, 12, 8),
                Padding = new Padding(10)
            };
            card.Paint += (_, e) =>
            {
                using var path = DriveNovaTheme.CreateRoundedRect(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 10);
                using var b = new SolidBrush(Color.FromArgb(16, 18, 25));
                e.Graphics.FillPath(b, path);
                using var p = new Pen(DriveNovaTheme.BorderColor, 1f);
                e.Graphics.DrawPath(p, path);
            };

            var pic = new PictureEdit { Location = new Point(10, 8), Size = new Size(232, 100), Image = VehicleImageResolver.Resolve(car) };
            pic.Properties.SizeMode = PictureSizeMode.Zoom;
            pic.Properties.ShowMenu = false;
            pic.Properties.Appearance.BackColor = Color.FromArgb(16, 18, 25);
            pic.Properties.Appearance.Options.UseBackColor = true;

            var lblName = new LabelControl
            {
                Text = $"{car.CarModel.Brand.Name} {car.CarModel.Name}",
                Location = new Point(10, 114),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 232
            };
            lblName.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblName.Appearance.ForeColor = Color.White;
            lblName.Appearance.BackColor = Color.Transparent;
            lblName.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

            var lblPrice = new LabelControl
            {
                Text = AppCurrency.Instance.FormatPerDay(car.DailyPrice, LanguageManager.Instance.Get("Fleet_PerDay")),
                Location = new Point(10, 136),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 232
            };
            lblPrice.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            lblPrice.Appearance.ForeColor = DriveNovaTheme.Palette.PrimaryHover;
            lblPrice.Appearance.BackColor = Color.Transparent;

            var btn = new DriveButton
            {
                Location = new Point(10, 162),
                Size = new Size(232, 34),
                CornerRadius = 17,
                ButtonStyle = DriveButtonStyle.Primary,
                Text = LanguageManager.Instance.Get("Btn_Rent")
            };
            btn.Click += (_, _) => RentVehicleRequested?.Invoke(this, car);

            card.Controls.AddRange(new Control[] { pic, lblName, lblPrice, btn });
            return card;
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
            _lblTitle.Text = lm.Get("Menu_AiAssistant");
            _lblSub.Text = lm.Get("Page_Ai_Sub");
            _btnSend.Text = lm.Get("Ai_Send");
            _txtPrompt.Properties.NullValuePrompt = lm.Get("Ai_Placeholder");
            _txtPrompt.Properties.NullValuePromptShowForEmptyValue = true;
            BuildQuickPrompts();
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
