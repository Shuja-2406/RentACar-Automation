using System.IO;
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

        private readonly Panel _header;
        private readonly LabelControl _lblTitle;
        private readonly LabelControl _lblSub;
        private readonly DriveButton _btnApiKey;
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

            _header = new Panel { Dock = DockStyle.Top, Height = 86 };
            _lblTitle = new LabelControl { Location = new Point(0, 0), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 680 };
            _lblTitle.Appearance.Font = new Font("Bahnschrift SemiBold Condensed", 22f, FontStyle.Bold);
            _lblTitle.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
            _lblSub = new LabelControl { Location = new Point(2, 46), AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 760 };
            _lblSub.Appearance.Font = new Font("Segoe UI", 9.5f);
            _btnApiKey = new DriveButton
            {
                Size = new Size(164, 36),
                Location = new Point(_header.Width - 164, 16),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                CornerRadius = 10,
                ButtonStyle = DriveButtonStyle.Secondary,
                Text = "🔑 Gemini API Key"
            };
            _btnApiKey.Click += (_, _) => OpenApiKeyDialog();
            _header.Controls.AddRange(new Control[] { _lblTitle, _lblSub, _btnApiKey });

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

            var inputBar = new Panel { Dock = DockStyle.Bottom, Height = 68, Padding = new Padding(0, 10, 0, 10) };
            _btnSend = new DriveButton { Dock = DockStyle.Right, Width = 144, Height = 46, CornerRadius = 23, ButtonStyle = DriveButtonStyle.Primary };
            _btnSend.Click += async (_, _) => await SendAsync();

            var inputPad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 1, 12, 1) };
            _txtPrompt = new TextEdit { Dock = DockStyle.Fill, Height = 46 };
            _txtPrompt.Properties.AutoHeight = false;
            _txtPrompt.Properties.Appearance.Font = new Font("Segoe UI", 11.5f);
            _txtPrompt.Properties.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            _txtPrompt.Properties.Padding = new Padding(8, 4, 8, 4);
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
            Controls.Add(_header);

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
            int bubbleW = Math.Max(420, _chatFeed.ClientSize.Width - 116);
            var panel = new BufferedPanel
            {
                Width = bubbleW,
                AutoSize = true,
                Padding = new Padding(16, 12, 16, 12),
                Margin = new Padding(isUser ? 72 : 0, 6, isUser ? 0 : 72, 6)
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

        private void OpenApiKeyDialog()
        {
            bool tr = LanguageManager.Instance.IsTurkish;
            using var dlg = new XtraForm
            {
                Text = tr ? "Google Gemini API Anahtarı" : "Google Gemini API Key",
                Size = new Size(520, 260),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = DriveNovaTheme.SurfaceColor
            };

            var lblInfo = new LabelControl
            {
                Location = new Point(24, 18),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 456,
                Text = tr
                    ? "Ücretsiz Gemini API anahtarınızı https://aistudio.google.com/apikey adresinden alıp aşağıya yapıştırın. Anahtar yalnızca bu bilgisayarda appsettings.json içine kaydedilir."
                    : "Get your free Gemini API key at https://aistudio.google.com/apikey and paste it below. The key is saved locally in appsettings.json (git-ignored)."
            };
            lblInfo.Appearance.Font = new Font("Segoe UI", 9f);
            lblInfo.Appearance.ForeColor = DriveNovaTheme.MutedTextColor;
            lblInfo.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            var txtKey = new TextEdit { Location = new Point(24, 92), Size = new Size(456, 36) };
            txtKey.Properties.NullValuePrompt = "AIzaSy...";
            txtKey.Properties.NullValuePromptShowForEmptyValue = true;
            txtKey.Properties.Appearance.Font = new Font("Segoe UI", 10f);

            var btnSave = new DriveButton
            {
                Location = new Point(304, 152),
                Size = new Size(176, 40),
                CornerRadius = 20,
                ButtonStyle = DriveButtonStyle.Primary,
                Text = tr ? "Kaydet ve Etkinleştir" : "Save & Activate"
            };
            btnSave.Click += (_, _) =>
            {
                string key = txtKey.Text.Trim();
                if (string.IsNullOrEmpty(key)) return;
                try
                {
                    SaveKeyToAppSettings(key);
                    if (_ai is CompositeAiService comp)
                        comp.UpdateGeminiApiKey(key);
                    AddBubble(false,
                        tr ? "Google Gemini API anahtarı etkinleştirildi! Artık tüm yapay zeka yanıtları Google Gemini üzerinden çalışacak."
                           : "Google Gemini API key activated! All AI responses will now use Google Gemini.",
                        _ai.ProviderName, Array.Empty<Vehicle>());
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                }
                catch (Exception ex) { UiMessages.ShowError(ex); }
            };

            dlg.Controls.AddRange(new Control[] { lblInfo, txtKey, btnSave });
            dlg.ShowDialog(this);
        }

        private static void SaveKeyToAppSettings(string apiKey)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            System.Text.Json.Nodes.JsonObject root;
            if (File.Exists(path))
            {
                root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))?.AsObject()
                       ?? new System.Text.Json.Nodes.JsonObject();
            }
            else
            {
                root = new System.Text.Json.Nodes.JsonObject();
            }

            var aiNode = root["AI"]?.AsObject() ?? new System.Text.Json.Nodes.JsonObject();
            aiNode["GeminiApiKey"] = apiKey;
            if (aiNode["GeminiModel"] == null) aiNode["GeminiModel"] = "gemini-2.5-flash";
            root["AI"] = aiNode;

            File.WriteAllText(path, root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }

        public void ApplyLanguage()
        {
            var lm = LanguageManager.Instance;
            _lblTitle.Text = lm.Get("Menu_AiAssistant");
            _lblSub.Text = lm.Get("Page_Ai_Sub");
            _lblSub.Top = _lblTitle.Bottom + 4;
            _header.Height = Math.Max(86, _lblSub.Bottom + 10);
            _btnApiKey.Text = lm.IsTurkish ? "🔑 Gemini API Anahtarı" : "🔑 Gemini API Key";
            _btnApiKey.FitWidth(156);
            _btnApiKey.Left = _header.ClientSize.Width - _btnApiKey.Width;
            _btnSend.Text = lm.Get("Ai_Send");
            _btnSend.FitWidth(124);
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
