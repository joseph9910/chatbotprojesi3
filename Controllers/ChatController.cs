using System.Text.Json;
using chatbot_proje.Models;
using chatbot_proje.Services;
using Microsoft.AspNetCore.Mvc;

namespace chatbot_proje.Controllers
{
    public class ChatController : Controller
    {
        private const string SessionKey = "ChatSession";
        private readonly ITicketService _ticketService;
        private readonly ILanguageService _languageService;
        private readonly IAiAssistantService _aiAssistantService;

        public ChatController(
            ITicketService ticketService,
            ILanguageService languageService,
            IAiAssistantService aiAssistantService)
        {
            _ticketService = ticketService;
            _languageService = languageService;
            _aiAssistantService = aiAssistantService;
        }

        [HttpGet("/api/chat/welcome")]
        public IActionResult Welcome([FromQuery] string? language)
        {
            var session = new ChatSession { Language = _languageService.Normalize(language) };
            SaveSession(session);
            return Json(TroubleshootingEngine.GetWelcomeMessages(session.Language));
        }

        [HttpPost("/api/chat/language")]
        public IActionResult SetLanguage([FromBody] LanguageRequest? request)
        {
            var session = GetSession();
            session.Language = _languageService.Normalize(request?.Language);
            SaveSession(session);

            return Json(new
            {
                language = session.Language,
                title = _languageService.Get(session.Language, "app.title"),
                status = _languageService.Get(session.Language, "status.ready"),
                placeholder = _languageService.Get(session.Language, "input.placeholder"),
                hint = _languageService.Get(session.Language, "input.hint"),
                welcome = TroubleshootingEngine.GetWelcomeMessages(session.Language)
            });
        }

        [HttpPost("/api/chat/select")]
        public IActionResult Select([FromBody] ChatRequest? request)
        {
            request ??= new ChatRequest();
            var session = GetSession();
            ApplyLanguage(request, session);

            var value = request.OptionValue ?? "";
            if (value == "reset")
            {
                session = new ChatSession { Language = session.Language };
                SaveSession(session);
                return Json(TroubleshootingEngine.GetWelcomeMessages(session.Language));
            }

            if (value == "solved_yes")
            {
                var en = session.Language == "en";
                SaveSession(session);
                return Json(new List<ChatMessage>
                {
                    new()
                    {
                        Text = en
                            ? "Great. I am glad the issue is resolved. You can start a new request any time."
                            : "Harika. Sorunun çözülmesine sevindim. İstediğiniz zaman yeni bir destek isteği başlatabilirsiniz.",
                        IsBot = true,
                        MessageType = "status",
                        Options = new List<ChatOption>
                        {
                            new() { Text = en ? "Ask a new question" : "Yeni soru sor", Value = "reset", Icon = "home" },
                            new() { Text = en ? "Close" : "Kapat", Value = "close", Icon = "close" }
                        }
                    }
                });
            }

            if (value == "solved_no")
            {
                var messages = SmartAnalyzerService.GetAlternativeSolution(session);
                SaveSession(session);
                return Json(messages);
            }

            if (value == "create_ticket")
            {
                var ticketMessages = CreateTicketMessages(session);
                SaveSession(session);
                return Json(ticketMessages);
            }

            if (value == "close")
            {
                return Json(new List<ChatMessage>
                {
                    new()
                    {
                        Text = session.Language == "en"
                            ? "Thank you. IT Support is here whenever you need help."
                            : "Teşekkürler. Yardıma ihtiyaç duyduğunuzda BT Destek burada.",
                        IsBot = true,
                        MessageType = "status"
                    }
                });
            }

            var response = session.SelectedCategory == null
                ? TroubleshootingEngine.ProcessCategory(value, session)
                : TroubleshootingEngine.ProcessResponse(value, session);

            SaveSession(session);
            return Json(response);
        }

        [HttpPost("/api/chat/message")]
        public async Task<IActionResult> Message([FromBody] ChatRequest? request, CancellationToken cancellationToken)
        {
            request ??= new ChatRequest();
            var session = GetSession();
            ApplyLanguage(request, session);

            if (string.IsNullOrWhiteSpace(request.Message))
            {
                return Json(new List<ChatMessage>());
            }

            List<ChatMessage> messages;
            if (!string.IsNullOrEmpty(request.OptionValue) && request.OptionValue != "free_text")
            {
                messages = TroubleshootingEngine.ProcessInputMessage(request.OptionValue, request.Message, session);
            }
            else
            {
                var aiInsight = await _aiAssistantService.TryAnalyzeAsync(request.Message, session.Language, cancellationToken);
                messages = SmartAnalyzerService.AnalyzeUserMessage(request.Message, session, aiInsight);
            }

            SaveSession(session);
            return Json(messages);
        }

        [HttpPost("/api/chat/ticket")]
        public IActionResult CreateTicket()
        {
            var session = GetSession();
            var messages = CreateTicketMessages(session);
            SaveSession(session);
            return Json(messages);
        }

        [HttpGet("/api/tickets")]
        public IActionResult Tickets()
        {
            return Json(_ticketService.List());
        }

        private List<ChatMessage> CreateTicketMessages(ChatSession session)
        {
            var en = session.Language == "en";
            var ticket = _ticketService.Create(new TicketCreateRequest
            {
                Language = session.Language,
                Category = session.LastSolutionCategory ?? session.SelectedCategory ?? "general",
                Severity = (session.LastSolutionCategory ?? session.SelectedCategory) is "internet" or "password" ? "high" : "medium",
                UserDescription = session.LastIssueSummary ?? BuildDescription(session),
                TriedSteps = TroubleshootingEngine.BuildTriedSteps(session)
            });

            session.LastTicket = ticket;
            return new List<ChatMessage>
            {
                new()
                {
                    Text = en
                        ? $"Support ticket **{ticket.Id}** has been created. The IT team can continue from the recorded triage notes."
                        : $"Destek talebi **{ticket.Id}** oluşturuldu. BT ekibi kayıtlı ön analiz notlarından devam edebilir.",
                    IsBot = true,
                    MessageType = "ticket",
                    Category = ticket.Category,
                    Severity = ticket.Severity,
                    Ticket = ticket,
                    Options = new List<ChatOption>
                    {
                        new() { Text = en ? "Ask a new question" : "Yeni soru sor", Value = "reset", Icon = "home" },
                        new() { Text = en ? "Close" : "Kapat", Value = "close", Icon = "close" }
                    }
                }
            };
        }

        private static string BuildDescription(ChatSession session)
        {
            if (session.UserInputs.Count == 0)
            {
                return session.Language == "en" ? "No user description captured." : "Kullanıcı açıklaması alınmadı.";
            }

            return string.Join(" | ", session.UserInputs.Select(input => $"{input.Key}: {input.Value}"));
        }

        private void ApplyLanguage(ChatRequest request, ChatSession session)
        {
            if (!string.IsNullOrWhiteSpace(request.Language))
            {
                session.Language = _languageService.Normalize(request.Language);
            }
        }

        private ChatSession GetSession()
        {
            var json = HttpContext.Session.GetString(SessionKey);
            if (string.IsNullOrEmpty(json))
            {
                return new ChatSession();
            }

            return JsonSerializer.Deserialize<ChatSession>(json) ?? new ChatSession();
        }

        private void SaveSession(ChatSession session)
        {
            HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(session));
        }
    }
}
