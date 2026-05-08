using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace chatbot_proje.Services
{
    public interface IAiAssistantService
    {
        bool IsEnabled { get; }
        Task<string?> TryAnalyzeAsync(string message, string language, CancellationToken cancellationToken);
    }

    public class NullAiAssistantService : IAiAssistantService
    {
        public bool IsEnabled => false;

        public Task<string?> TryAnalyzeAsync(string message, string language, CancellationToken cancellationToken)
        {
            return Task.FromResult<string?>(null);
        }
    }

    public class OpenAiAssistantService : IAiAssistantService
    {
        private readonly HttpClient _httpClient;
        private readonly string? _apiKey;
        private readonly string _model;

        public OpenAiAssistantService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _apiKey = configuration["OpenAI:ApiKey"];
            _model = string.IsNullOrWhiteSpace(configuration["OpenAI:Model"])
                ? "gpt-5-mini"
                : configuration["OpenAI:Model"]!;
        }

        public bool IsEnabled => !string.IsNullOrWhiteSpace(_apiKey);

        public async Task<string?> TryAnalyzeAsync(string message, string language, CancellationToken cancellationToken)
        {
            if (!IsEnabled || string.IsNullOrWhiteSpace(message))
            {
                return null;
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/responses");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
                request.Content = new StringContent(
                    JsonSerializer.Serialize(new
                    {
                        model = _model,
                        instructions = BuildInstructions(language) + " " + BuildCorporateSafetyInstructions(),
                        input = message.Trim(),
                        max_output_tokens = 420,
                        text = new
                        {
                            verbosity = "low"
                        },
                        reasoning = new
                        {
                            effort = "none"
                        }
                    }),
                    Encoding.UTF8,
                    "application/json");

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                return ExtractOutputText(json);
            }
            catch
            {
                return null;
            }
        }

        private static string BuildCorporateSafetyInstructions()
        {
            return "Corporate safety rule: never tell an end user to open System32, services.msc, Registry, Device Manager, Event Viewer, Command Prompt, or PowerShell; never ask them to run commands, restart Windows services, install drivers/software, edit system folders, or run anything as administrator. If admin access is required, BT must handle it.";
        }

        private static string BuildInstructions(string language)
        {
            if (language == "en")
            {
                return "Act as a Senior IT support specialist with 5-10 years of experience. Answer corporate end users in plain language. Do not use complex technical terms. Do not immediately suggest a ticket. Give 2-4 safe troubleshooting steps and ask for the result. Never tell the user to open System32, services.msc, Registry, Device Manager, Event Viewer, Command Prompt, or PowerShell; never ask them to run commands, restart Windows services, install drivers/software, edit system folders, or run anything as administrator. If an admin action is needed, say BT should handle it and collect the error, device name, time, and screenshot. Keep it concise.";
            }

            return "Senior BT destek uzmanı gibi davran. 5-10 yıllık deneyimli bir servis masası uzmanı tonuyla yanıt ver. Son kullanıcıya basit, anlaşılır Türkçe kullan. Karmaşık teknik terimlerden kaçın. Hemen ticket önermeden 2-4 güvenli sorun giderme adımı ver ve sonucu sor. Kısa ve sakin yaz.";
        }

        private static string? ExtractOutputText(string json)
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.TryGetProperty("output_text", out var outputText) &&
                outputText.ValueKind == JsonValueKind.String)
            {
                return Clean(outputText.GetString());
            }

            if (!root.TryGetProperty("output", out var output) ||
                output.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var parts = new List<string>();
            foreach (var item in output.EnumerateArray())
            {
                if (!item.TryGetProperty("content", out var content) ||
                    content.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var contentItem in content.EnumerateArray())
                {
                    if (contentItem.TryGetProperty("text", out var text) &&
                        text.ValueKind == JsonValueKind.String)
                    {
                        var value = Clean(text.GetString());
                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            parts.Add(value);
                        }
                    }
                }
            }

            return parts.Count == 0 ? null : string.Join("\n\n", parts);
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }

    public class GeminiAssistantService : IAiAssistantService
    {
        private readonly HttpClient _httpClient;
        private readonly string? _apiKey;
        private readonly string _model;

        public GeminiAssistantService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _apiKey = configuration["Gemini:ApiKey"];
            _model = string.IsNullOrWhiteSpace(configuration["Gemini:Model"])
                ? "gemini-2.5-flash"
                : configuration["Gemini:Model"]!;
        }

        public bool IsEnabled => !string.IsNullOrWhiteSpace(_apiKey);

        public async Task<string?> TryAnalyzeAsync(string message, string language, CancellationToken cancellationToken)
        {
            if (!IsEnabled || string.IsNullOrWhiteSpace(message))
            {
                return null;
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"/v1beta/models/{_model}:generateContent");
                request.Headers.Add("x-goog-api-key", _apiKey);
                request.Content = new StringContent(
                    JsonSerializer.Serialize(new
                    {
                        systemInstruction = new
                        {
                            parts = new[]
                            {
                                new { text = BuildInstructions(language) + " " + BuildCorporateSafetyInstructions() }
                            }
                        },
                        contents = new[]
                        {
                            new
                            {
                                role = "user",
                                parts = new[]
                                {
                                    new { text = message.Trim() }
                                }
                            }
                        },
                        generationConfig = new
                        {
                            temperature = 0.3,
                            maxOutputTokens = 420
                        }
                    }),
                    Encoding.UTF8,
                    "application/json");

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                return ExtractCandidateText(json);
            }
            catch
            {
                return null;
            }
        }

        private static string BuildInstructions(string language)
        {
            if (language == "en")
            {
                return "Act as a Senior IT support specialist with 5-10 years of experience. Use plain language for corporate end users. Avoid complex technical terms. Do not immediately suggest a ticket. Give 2-4 safe steps and ask for the result. Never tell the user to open System32, services.msc, Registry, Device Manager, Event Viewer, Command Prompt, or PowerShell; never ask them to run commands, restart Windows services, install drivers/software, edit system folders, or run anything as administrator. If an admin action is needed, say BT should handle it and collect the error, device name, time, and screenshot.";
            }

            return "Senior BT destek uzmanı gibi davran. 5-10 yıllık deneyimli servis masası uzmanı tonuyla yanıt ver. Son kullanıcıya basit Türkçe kullan. Karmaşık teknik terimlerden kaçın. Hemen ticket önermeden 2-4 güvenli adım ver ve sonucu sor.";
        }

        private static string BuildCorporateSafetyInstructions()
        {
            return "Corporate safety rule: never tell an end user to open System32, services.msc, Registry, Device Manager, Event Viewer, Command Prompt, or PowerShell; never ask them to run commands, restart Windows services, install drivers/software, edit system folders, or run anything as administrator. If admin access is required, BT must handle it.";
        }

        private static string? ExtractCandidateText(string json)
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var parts = new List<string>();
            foreach (var candidate in candidates.EnumerateArray())
            {
                if (!candidate.TryGetProperty("content", out var content) ||
                    !content.TryGetProperty("parts", out var contentParts) ||
                    contentParts.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var part in contentParts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var text) &&
                        text.ValueKind == JsonValueKind.String &&
                        !string.IsNullOrWhiteSpace(text.GetString()))
                    {
                        parts.Add(text.GetString()!.Trim());
                    }
                }
            }

            return parts.Count == 0 ? null : string.Join("\n\n", parts);
        }
    }
}
