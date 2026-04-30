namespace chatbot_proje.Services
{
    public interface ILanguageService
    {
        string Normalize(string? language);
        string Get(string? language, string key);
    }

    public class LanguageService : ILanguageService
    {
        private readonly Dictionary<string, Dictionary<string, string>> _texts = new()
        {
            ["tr"] = new Dictionary<string, string>
            {
                ["app.title"] = "BT Destek Asistanı",
                ["status.ready"] = "Çevrimiçi - yanıt vermeye hazır",
                ["input.placeholder"] = "Sorununuzu buraya yazabilirsiniz...",
                ["input.hint"] = "Sorununuzu kendi cümlelerinizle yazabilir veya kategori seçebilirsiniz.",
                ["ticket.created"] = "Destek talebiniz oluşturuldu.",
                ["ticket.cta"] = "Destek Talebi Oluştur",
                ["reset"] = "Yeni Soru Sor",
                ["close"] = "Teşekkürler, Kapat"
            },
            ["en"] = new Dictionary<string, string>
            {
                ["app.title"] = "IT Support Assistant",
                ["status.ready"] = "Online - ready to respond",
                ["input.placeholder"] = "Describe your issue here...",
                ["input.hint"] = "Describe the issue in your own words or choose a category.",
                ["ticket.created"] = "Your support ticket has been created.",
                ["ticket.cta"] = "Create Support Ticket",
                ["reset"] = "Ask a New Question",
                ["close"] = "Thanks, Close"
            }
        };

        public string Normalize(string? language)
        {
            if (string.IsNullOrWhiteSpace(language))
            {
                return "tr";
            }

            var normalized = language.Trim().ToLowerInvariant();
            if (normalized.StartsWith("en"))
            {
                return "en";
            }

            return "tr";
        }

        public string Get(string? language, string key)
        {
            var normalized = Normalize(language);
            if (_texts.TryGetValue(normalized, out var texts) && texts.TryGetValue(key, out var value))
            {
                return value;
            }

            return _texts["tr"].GetValueOrDefault(key, key);
        }
    }
}
