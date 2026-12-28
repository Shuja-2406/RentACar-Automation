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

        public GeminiAiService(string apiKey, string model = "gemini-2.5-flash", HttpClient? http = null)
        {
            _apiKey = apiKey;
            _model = string.IsNullOrWhiteSpace(model) ? "gemini-2.5-flash" : model;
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

        private List<string>? _discoveredModels;

        private async Task<List<string>> DiscoverGenerateContentModelsAsync(CancellationToken ct)
        {
            if (_discoveredModels != null && _discoveredModels.Count > 0)
                return _discoveredModels;

            var found = new List<string>();
            try
            {
                string listUrl = $"https://generativelanguage.googleapis.com/v1beta/models?key={Uri.EscapeDataString(_apiKey)}";
                using var resp = await _http.GetAsync(listUrl, ct);
                if (resp.IsSuccessStatusCode)
                {
                    string body = await resp.Content.ReadAsStringAsync(ct);
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("models", out var arr) && arr.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var m in arr.EnumerateArray())
                        {
                            string name = m.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                            if (name.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
                                name = name["models/".Length..];

                            if (!name.Contains("gemini", StringComparison.OrdinalIgnoreCase)) continue;
                            if (name.Contains("embedding", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("image", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("tts", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("audio", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("robotics", StringComparison.OrdinalIgnoreCase)) continue;

                            bool supportsGen = false;
                            if (m.TryGetProperty("supportedGenerationMethods", out var methods) && methods.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var meth in methods.EnumerateArray())
                                    if (string.Equals(meth.GetString(), "generateContent", StringComparison.OrdinalIgnoreCase))
                                        supportsGen = true;
                            }
                            if (supportsGen) found.Add(name);
                        }
                    }
                }
            }
            catch { }

            // Prioritize standard fast "flash" models first (e.g. gemini-2.5-flash), then lite/other gemini models
            _discoveredModels = found
                .OrderByDescending(m => m.Equals("gemini-2.5-flash", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(m => m.Equals("gemini-2.0-flash", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(m => m.Contains("flash", StringComparison.OrdinalIgnoreCase) && !m.Contains("lite", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(m => m.Contains("flash", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(m => m, StringComparer.OrdinalIgnoreCase)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return _discoveredModels;
        }

        private async Task<string> CallGeminiAsync(string prompt, CancellationToken ct)
        {
            var discovered = await DiscoverGenerateContentModelsAsync(ct);
            var modelsToTry = new List<string>();
            if (!string.IsNullOrWhiteSpace(_model) && (discovered.Count == 0 || discovered.Contains(_model, StringComparer.OrdinalIgnoreCase)))
                modelsToTry.Add(_model);
            modelsToTry.AddRange(discovered);
            if (modelsToTry.Count == 0)
                modelsToTry.AddRange(new[] { _model, "gemini-2.5-flash", "gemini-2.5-flash-lite", "gemini-2.0-flash" });

            modelsToTry = modelsToTry
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(8)
                .ToList();

            Exception? lastEx = null;
            foreach (var candidateModel in modelsToTry)
            {
                string url = $"https://generativelanguage.googleapis.com/v1beta/models/{candidateModel}:generateContent?key={Uri.EscapeDataString(_apiKey)}";
                bool is25 = candidateModel.Contains("2.5", StringComparison.OrdinalIgnoreCase);
                object genConfig = is25
                    ? new { temperature = 0.2, responseMimeType = "application/json", thinkingConfig = new { thinkingBudget = 0 } }
                    : new { temperature = 0.2, responseMimeType = "application/json" };

                var payload = new
                {
                    contents = new[] { new { parts = new[] { new { text = prompt } } } },
                    generationConfig = genConfig
                };

                try
                {
                    using var perTryCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    perTryCts.CancelAfter(TimeSpan.FromSeconds(15));
                    using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                    using var resp = await _http.PostAsync(url, content, perTryCts.Token);
                    string body = await resp.Content.ReadAsStringAsync(perTryCts.Token);

                    if (!resp.IsSuccessStatusCode)
                    {
                        int code = (int)resp.StatusCode;
                        string reason = ExtractApiError(body, code);
                        lastEx = new HttpRequestException($"Gemini ({candidateModel}): {reason}");
                        // Try next discovered Gemini model on 400/404/429/5xx (e.g. 503 high demand)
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
                    lastEx = new TimeoutException($"Gemini ({candidateModel}): timed out after 15s");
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
