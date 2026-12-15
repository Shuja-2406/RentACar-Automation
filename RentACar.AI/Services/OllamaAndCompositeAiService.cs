using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;

namespace RentACar.AI.Services
{
    public sealed class OllamaAiService : IAiService
    {
        private readonly HttpClient _http;
        private readonly string _baseUrl;
        private readonly string _model;

        public string ProviderName => $"Ollama Local ({_model})";

        public OllamaAiService(string baseUrl = "http://localhost:11434", string model = "llama3.2", HttpClient? http = null)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _model = string.IsNullOrWhiteSpace(model) ? "llama3.2" : model;
            _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        }

        public async Task<AiAssistantResponse> AskAssistantAsync(
            string userMessage, IReadOnlyList<Vehicle> availableFleet, bool isTurkish, CancellationToken ct = default)
        {
            var fleetJson = JsonSerializer.Serialize(availableFleet.Take(15).Select(v => new
            {
                v.Id,
                Brand = v.CarModel?.Brand?.Name,
                Model = v.CarModel?.Name,
                Category = v.Category?.Name,
                City = v.Branch?.City,
                Transmission = v.Transmission.ToString(),
                v.Seats,
                v.DailyPrice
            }));
            string lang = isTurkish ? "Turkish" : "English";
            string prompt = $"Respond in {lang} as a car rental assistant. Pick up to 3 vehicles from: {fleetJson}. Request: {userMessage}. Return JSON: {{\"reply\":\"...\",\"vehicleIds\":[1]}}";
            string raw = await CallOllamaAsync(prompt, ct);
            return GeminiAiService.ParseAssistantJson(raw, availableFleet, ProviderName);
        }

        public async Task<FleetSearchFilter> ParseFleetSearchAsync(string naturalQuery, CancellationToken ct = default)
        {
            string prompt = $"Extract JSON filter from '{naturalQuery}': {{\"category\":null,\"transmission\":null,\"fuelType\":null,\"city\":null,\"maxDailyPrice\":null,\"minSeats\":null,\"keyword\":null}}";
            string raw = await CallOllamaAsync(prompt, ct);
            return GeminiAiService.ParseFilterJson(raw, ProviderName);
        }

        public async Task<DamageSummaryResult> SummarizeDamageAsync(string rawNotes, bool isTurkish, CancellationToken ct = default)
        {
            string lang = isTurkish ? "Turkish" : "English";
            string prompt = $"Summarize this car damage note professionally in {lang} as JSON {{\"summary\":\"...\",\"severity\":\"Low|Medium|High\",\"suggestedCost\":2000}}: {rawNotes}";
            string raw = await CallOllamaAsync(prompt, ct);
            return GeminiAiService.ParseDamageJson(raw, ProviderName);
        }

        private async Task<string> CallOllamaAsync(string prompt, CancellationToken ct)
        {
            var payload = new { model = _model, prompt, stream = false, format = "json" };
            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var resp = await _http.PostAsync($"{_baseUrl}/api/generate", content, ct);
            resp.EnsureSuccessStatusCode();
            string body = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("response").GetString() ?? string.Empty;
        }
    }

    /// <summary>
    /// Deterministic smart offline AI engine so demo scenarios always succeed even without internet or API keys.
    /// </summary>
    public sealed class OfflineSmartAiService : IAiService
    {
        public string ProviderName => "DriveNova Smart Engine (Offline)";

        public Task<AiAssistantResponse> AskAssistantAsync(
            string userMessage, IReadOnlyList<Vehicle> availableFleet, bool isTurkish, CancellationToken ct = default)
        {
            var filter = ParseOffline(userMessage);
            var matches = availableFleet.Where(v =>
            {
                if (filter.Category != null && !string.Equals(v.Category?.Name, filter.Category, StringComparison.OrdinalIgnoreCase)) return false;
                if (filter.Transmission != null && !string.Equals(v.Transmission.ToString(), filter.Transmission, StringComparison.OrdinalIgnoreCase)) return false;
                if (filter.FuelType != null && !string.Equals(v.FuelType.ToString(), filter.FuelType, StringComparison.OrdinalIgnoreCase)) return false;
                if (filter.City != null && !(v.Branch?.City?.Contains(filter.City, StringComparison.OrdinalIgnoreCase) ?? false)) return false;
                if (filter.MaxDailyPrice.HasValue && v.DailyPrice > filter.MaxDailyPrice.Value) return false;
                if (filter.MinSeats.HasValue && v.Seats < filter.MinSeats.Value) return false;
                return true;
            }).OrderBy(v => v.DailyPrice).Take(3).ToList();

            if (matches.Count == 0)
                matches = availableFleet.OrderBy(v => v.DailyPrice).Take(3).ToList();

            var ids = matches.Select(m => m.Id).ToList();
            string reply;
            if (isTurkish)
            {
                reply = matches.Count > 0
                    ? $"Talebinize göre filomuzda şu an müsait en uygun {matches.Count} aracı seçtim:\n" +
                      string.Join("\n", matches.Select(v => $"• {v.CarModel.Brand.Name} {v.CarModel.Name} ({v.Category.Name}, {v.Transmission}, {v.Branch.City}) — ₺{v.DailyPrice:N0}/gün"))
                    : "Şu an kriterlerinize uygun müsait araç bulunamadı.";
            }
            else
            {
                reply = matches.Count > 0
                    ? $"Based on your request, here are the top {matches.Count} available vehicles in our fleet right now:\n" +
                      string.Join("\n", matches.Select(v => $"• {v.CarModel.Brand.Name} {v.CarModel.Name} ({v.Category.Name}, {v.Transmission}, {v.Branch.City}) — ₺{v.DailyPrice:N0}/day"))
                    : "No available vehicles currently match your request.";
            }

            return Task.FromResult(new AiAssistantResponse(reply, ids, ProviderName));
        }

        public Task<FleetSearchFilter> ParseFleetSearchAsync(string naturalQuery, CancellationToken ct = default)
            => Task.FromResult(ParseOffline(naturalQuery));

        public Task<DamageSummaryResult> SummarizeDamageAsync(string rawNotes, bool isTurkish, CancellationToken ct = default)
        {
            string lower = (rawNotes ?? string.Empty).ToLowerInvariant();
            bool high = lower.Contains("broken") || lower.Contains("kırık") || lower.Contains("kirik") || lower.Contains("crack") || lower.Contains("çatlak") || lower.Contains("accident") || lower.Contains("kaza");
            bool med = !high && (lower.Contains("dent") || lower.Contains("göçük") || lower.Contains("gocuk") || lower.Contains("bumper") || lower.Contains("tampon") || lower.Contains("door") || lower.Contains("kapı"));

            string severity = high ? "High" : med ? "Medium" : "Low";
            decimal cost = high ? 12500m : med ? 5500m : 1800m;

            string cleanNotes = (rawNotes ?? string.Empty).Trim();
            string summary = isTurkish
                ? $"İade kontrolünde bildirilen hasar özeti ({severity} seviye): {cleanNotes}. Teknik servis incelemesi ve onarım planlaması önerilir."
                : $"Return inspection summary ({severity} severity): {cleanNotes}. Workshop inspection and repair scheduling recommended.";

            return Task.FromResult(new DamageSummaryResult(summary, severity, cost, ProviderName));
        }

        private FleetSearchFilter ParseOffline(string q)
        {
            string s = (q ?? string.Empty).ToLowerInvariant();
            string? cat =
                s.Contains("suv") || s.Contains("jeep") || s.Contains("urus") ? "SUV" :
                s.Contains("lux") || s.Contains("lüks") || s.Contains("luks") || s.Contains("vip") || s.Contains("bmw") || s.Contains("mercedes") || s.Contains("lamborghini") || s.Contains("lambo") || s.Contains("huracan") || s.Contains("supercar") ? "Luxury" :
                s.Contains("van") || s.Contains("minib") || s.Contains("family") || s.Contains("aile") || s.Contains("7") || s.Contains("8") ? "Van" :
                s.Contains("econ") || s.Contains("ekonom") || s.Contains("cheap") || s.Contains("ucuz") || s.Contains("swift") || s.Contains("suzuki") ? "Economy" :
                s.Contains("compact") || s.Contains("kompakt") || s.Contains("sedan") || s.Contains("vitara") ? "Compact" : null;

            string? trans =
                s.Contains("auto") || s.Contains("otomatik") ? nameof(TransmissionType.Automatic) :
                s.Contains("manual") || s.Contains("manuel") ? nameof(TransmissionType.Manual) : null;

            string? fuel =
                s.Contains("hybrid") || s.Contains("hibrit") ? nameof(FuelType.Hybrid) :
                s.Contains("diesel") || s.Contains("dizel") ? nameof(FuelType.Diesel) :
                s.Contains("electric") || s.Contains("elektrik") ? nameof(FuelType.Electric) :
                s.Contains("gas") || s.Contains("benzin") ? nameof(FuelType.Gasoline) : null;

            string? city =
                s.Contains("istanbul") || s.Contains("İstanbul") ? "Istanbul" :
                s.Contains("ankara") ? "Ankara" :
                s.Contains("antalya") ? "Antalya" : null;

            decimal? maxPrice = null;
            var priceMatch = Regex.Match(s, @"(\d{3,5})\s*(tl|₺|try|under|alt|bütçe|butce|budget)?");
            if (priceMatch.Success && decimal.TryParse(priceMatch.Groups[1].Value, out decimal p) && p >= 500)
                maxPrice = p;

            int? minSeats = null;
            var seatMatch = Regex.Match(s, @"(\d)\s*(seat|kişi|kisi|koltuk|person|family)");
            if (seatMatch.Success && int.TryParse(seatMatch.Groups[1].Value, out int seats))
                minSeats = seats;

            return new FleetSearchFilter(cat, trans, fuel, city, maxPrice, minSeats, null, ProviderName);
        }
    }

    /// <summary>
    /// Polymorphic composite AI service: tries Gemini Cloud → Ollama Local → Offline Smart Engine.
    /// </summary>
    public sealed class CompositeAiService : IAiService
    {
        private List<IAiService> _chain = new();
        private readonly string _ollamaUrl;
        private readonly string _ollamaModel;
        private string _geminiModel;
        private bool _geminiActive;

        public string ProviderName => _geminiActive ? $"Google Gemini ({_geminiModel})" : "DriveNova Smart Engine (Offline)";
        public bool IsGeminiConfigured => _geminiActive;

        public CompositeAiService(string geminiApiKey, string geminiModel, string ollamaUrl, string ollamaModel)
        {
            _geminiModel = string.IsNullOrWhiteSpace(geminiModel) ? "gemini-2.5-flash" : geminiModel;
            _ollamaUrl = ollamaUrl;
            _ollamaModel = ollamaModel;
            UpdateGeminiApiKey(geminiApiKey, _geminiModel);
        }

        public void UpdateGeminiApiKey(string apiKey, string? model = null)
        {
            if (!string.IsNullOrWhiteSpace(model)) _geminiModel = model.Trim();
            var list = new List<IAiService>();
            var gemini = new GeminiAiService(apiKey?.Trim() ?? string.Empty, _geminiModel);
            _geminiActive = gemini.IsConfigured;
            if (_geminiActive) list.Add(gemini);
            list.Add(new OllamaAiService(_ollamaUrl, _ollamaModel));
            list.Add(new OfflineSmartAiService());
            _chain = list;
        }

        public string? LastGeminiError { get; private set; }

        public async Task<AiAssistantResponse> AskAssistantAsync(
            string userMessage, IReadOnlyList<Vehicle> availableFleet, bool isTurkish, CancellationToken ct = default)
        {
            LastGeminiError = null;
            foreach (var svc in _chain)
            {
                try
                {
                    var res = await svc.AskAssistantAsync(userMessage, availableFleet, isTurkish, ct);
                    if (svc is OfflineSmartAiService && LastGeminiError != null)
                        return res with { ProviderUsed = $"{res.ProviderUsed}  [{LastGeminiError}]" };
                    return res;
                }
                catch (Exception ex)
                {
                    if (svc is GeminiAiService) LastGeminiError = ex.Message;
                }
            }
            var fallback = await new OfflineSmartAiService().AskAssistantAsync(userMessage, availableFleet, isTurkish, ct);
            return LastGeminiError != null
                ? fallback with { ProviderUsed = $"{fallback.ProviderUsed}  [{LastGeminiError}]" }
                : fallback;
        }

        public async Task<FleetSearchFilter> ParseFleetSearchAsync(string naturalQuery, CancellationToken ct = default)
        {
            foreach (var svc in _chain)
            {
                try { return await svc.ParseFleetSearchAsync(naturalQuery, ct); }
                catch { /* try next provider */ }
            }
            return await new OfflineSmartAiService().ParseFleetSearchAsync(naturalQuery, ct);
        }

        public async Task<DamageSummaryResult> SummarizeDamageAsync(string rawNotes, bool isTurkish, CancellationToken ct = default)
        {
            foreach (var svc in _chain)
            {
                try { return await svc.SummarizeDamageAsync(rawNotes, isTurkish, ct); }
                catch { /* try next provider */ }
            }
            return await new OfflineSmartAiService().SummarizeDamageAsync(rawNotes, isTurkish, ct);
        }
    }
}
