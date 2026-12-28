using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using RentACar.Entities.Models;

namespace RentACar.AI.Services
{
    public sealed class GeminiAiService : IAiService
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;
        private string _model;

        public string ProviderName => $"Google Gemini ({_model})";
        public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey) && !_apiKey.Contains("YOUR_GEMINI");

        public GeminiAiService(string apiKey, string model = "gemini-3-flash-preview", HttpClient? http = null)
        {
            _apiKey = apiKey;
            _model = string.IsNullOrWhiteSpace(model) || model.Contains("2.5") ? "gemini-3-flash-preview" : model;
            _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
        }

        public async Task<AiAssistantResponse> AskAssistantAsync(
            string userMessage, IReadOnlyList<Vehicle> availableFleet, bool isTurkish, CancellationToken ct = default)
        {
            if (!IsConfigured)
                throw new InvalidOperationException("Gemini API key is not configured.");

            var fleetJson = JsonSerializer.Serialize(availableFleet.Select(v => new
            {
                v.Id,
                Car = $"{v.CarModel?.Brand?.Name} {v.CarModel?.Name}",
                Cat = v.Category?.Name,
                City = v.Branch?.City,
                Trans = v.Transmission.ToString(),
                v.Seats,
                Price = v.DailyPrice
            }));

            string lang = isTurkish ? "Turkish" : "English";
            string prompt =
                $"You are DriveNova's luxury car rental concierge. Respond strictly in {lang}.\n" +
                $"ONLY recommend vehicles from this JSON list of currently available cars:\n{fleetJson}\n\n" +
                $"Customer request: {userMessage}\n\n" +
                "Return ONLY valid JSON with this exact shape (no markdown fences):\n" +
                "{\"reply\": \"concise, helpful recommendation explaining why\", \"vehicleIds\": [1, 2]}";

            string raw = await CallGeminiAsync(prompt, ct);
            return ParseAssistantJson(raw, availableFleet, ProviderName);
        }

        public async Task<FleetSearchFilter> ParseFleetSearchAsync(string naturalQuery, CancellationToken ct = default)
        {
            if (!IsConfigured)
                throw new InvalidOperationException("Gemini API key is not configured.");

            string prompt =
                "Extract car-rental search filters from this user query (Turkish or English).\n" +
                $"Query: \"{naturalQuery}\"\n" +
                "Allowed Category values: Economy, Compact, SUV, Luxury, Van, or null.\n" +
                "Allowed Transmission values: Automatic, Manual, or null.\n" +
                "Allowed FuelType values: Gasoline, Diesel, Hybrid, Electric, or null.\n" +
                "Return ONLY valid JSON (no markdown):\n" +
                "{\"category\":null,\"transmission\":null,\"fuelType\":null,\"city\":null,\"maxDailyPrice\":null,\"minSeats\":null,\"keyword\":null}";

            string raw = await CallGeminiAsync(prompt, ct);
            return ParseFilterJson(raw, ProviderName);
        }

        public async Task<DamageSummaryResult> SummarizeDamageAsync(string rawNotes, bool isTurkish, CancellationToken ct = default)
        {
            if (!IsConfigured)
                throw new InvalidOperationException("Gemini API key is not configured.");

            string lang = isTurkish ? "Turkish" : "English";
            string prompt =
                $"You are an automotive rental damage assessor. Write a concise, professional 1-2 sentence summary in {lang} from these raw return notes, classify severity (Low, Medium, or High), and estimate a realistic repair cost in TRY (number only).\n" +
                $"Notes: \"{rawNotes}\"\n" +
                "Return ONLY valid JSON (no markdown):\n" +
                "{\"summary\":\"...\",\"severity\":\"Low\",\"suggestedCost\":1500}";

            string raw = await CallGeminiAsync(prompt, ct);
            return ParseDamageJson(raw, ProviderName);
        }

        private async Task<string> CallGeminiAsync(string prompt, CancellationToken ct)
        {
            // Verified fastest live models first, then discovered fallbacks
            var preferred = new[]
            {
                _model,
                "gemini-3-flash-preview",
                "gemini-flash-lite-latest",
                "gemini-3.1-flash-lite",
                "gemini-3.1-flash-lite-preview"
            };

            var modelsToTry = preferred
                .Where(m => !string.IsNullOrWhiteSpace(m) && !m.Contains("2.5", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            Exception? lastEx = null;
            foreach (var candidateModel in modelsToTry)
            {
                string url = $"https://generativelanguage.googleapis.com/v1beta/models/{candidateModel}:generateContent?key={Uri.EscapeDataString(_apiKey)}";
                var payload = new
                {
                    contents = new[] { new { parts = new[] { new { text = prompt } } } },
                    generationConfig = new { temperature = 0.2 }
                };

                try
                {
                    using var perTryCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    perTryCts.CancelAfter(TimeSpan.FromSeconds(12));
                    using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                    using var resp = await _http.PostAsync(url, content, perTryCts.Token);
                    string body = await resp.Content.ReadAsStringAsync(perTryCts.Token);

                    if (!resp.IsSuccessStatusCode)
                    {
                        int code = (int)resp.StatusCode;
                        string reason = ExtractApiError(body, code);
                        lastEx = new HttpRequestException($"Gemini ({candidateModel}): {reason}");
                        if (code == 400 || code == 404 || code == 429 || code >= 500)
                            continue;
                        throw lastEx;
                    }

                    _model = candidateModel;
                    using var doc = JsonDocument.Parse(body);
                    return doc.RootElement
                        .GetProperty("candidates")[0]
                        .GetProperty("content")
                        .GetProperty("parts")[0]
                        .GetProperty("text")
                        .GetString() ?? string.Empty;
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    lastEx = new TimeoutException($"Gemini ({candidateModel}): timed out after 12s");
                    continue;
                }
            }

            throw lastEx ?? new InvalidOperationException("Gemini request failed.");
        }

        private static string ExtractApiError(string body, int statusCode)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("error", out var err) &&
                    err.TryGetProperty("message", out var msg))
                    return $"HTTP {statusCode} — {msg.GetString()}";
            }
            catch { }
            return $"HTTP {statusCode}";
        }

        internal static string CleanJson(string raw)
        {
            string s = raw.Trim();
            if (s.StartsWith("```"))
            {
                s = Regex.Replace(s, @"^```[a-zA-Z]*\s*", "");
                s = Regex.Replace(s, @"\s*```$", "");
            }
            int first = s.IndexOf('{');
            int last = s.LastIndexOf('}');
            return (first >= 0 && last > first) ? s[first..(last + 1)] : s;
        }

        internal static AiAssistantResponse ParseAssistantJson(string raw, IReadOnlyList<Vehicle> fleet, string provider)
        {
            try
            {
                using var doc = JsonDocument.Parse(CleanJson(raw));
                string reply = doc.RootElement.TryGetProperty("reply", out var r) ? r.GetString() ?? raw : raw;
                var ids = new List<int>();
                if (doc.RootElement.TryGetProperty("vehicleIds", out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    var validIds = fleet.Select(v => v.Id).ToHashSet();
                    foreach (var el in arr.EnumerateArray())
                        if (el.TryGetInt32(out int id) && validIds.Contains(id))
                            ids.Add(id);
                }
                return new AiAssistantResponse(reply, ids, provider);
            }
            catch
            {
                return new AiAssistantResponse(raw.Trim(), Array.Empty<int>(), provider);
            }
        }

        internal static FleetSearchFilter ParseFilterJson(string raw, string provider)
        {
            using var doc = JsonDocument.Parse(CleanJson(raw));
            var root = doc.RootElement;
            string? Str(string name) => root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;
            decimal? Dec(string name) => root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number ? p.GetDecimal() : null;
            int? Int(string name) => root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt32() : null;

            return new FleetSearchFilter(
                Str("category"), Str("transmission"), Str("fuelType"), Str("city"),
                Dec("maxDailyPrice"), Int("minSeats"), Str("keyword"), provider);
        }

        internal static DamageSummaryResult ParseDamageJson(string raw, string provider)
        {
            using var doc = JsonDocument.Parse(CleanJson(raw));
            var root = doc.RootElement;
            string summary = root.TryGetProperty("summary", out var s) ? s.GetString() ?? raw : raw;
            string severity = root.TryGetProperty("severity", out var sv) ? sv.GetString() ?? "Medium" : "Medium";
            decimal cost = root.TryGetProperty("suggestedCost", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetDecimal() : 2500m;
            return new DamageSummaryResult(summary, severity, cost, provider);
        }
    }
}
