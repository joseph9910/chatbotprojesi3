using Microsoft.AspNetCore.Mvc;
using chatbot_proje.Models;
using chatbot_proje.Services;
using System.Text.Json;

namespace chatbot_proje.Controllers
{
    public class ChatController : Controller
    {
        private const string SessionKey = "ChatSession";

        private ChatSession GetSession()
        {
            var json = HttpContext.Session.GetString(SessionKey);
            if (string.IsNullOrEmpty(json))
                return new ChatSession();
            return JsonSerializer.Deserialize<ChatSession>(json) ?? new ChatSession();
        }

        private void SaveSession(ChatSession session)
        {
            HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(session));
        }

        [HttpGet("/api/chat/welcome")]
        public IActionResult Welcome()
        {
            var session = new ChatSession();
            SaveSession(session);
            var messages = TroubleshootingEngine.GetWelcomeMessages();
            return Json(messages);
        }

        [HttpPost("/api/chat/select")]
        public IActionResult Select([FromBody] ChatRequest request)
        {
            var session = GetSession();

            if (request.OptionValue == "reset")
            {
                session = new ChatSession();
                SaveSession(session);
                return Json(TroubleshootingEngine.GetWelcomeMessages());
            }

            if (request.OptionValue == "solved_yes")
            {
                var msgs = new List<ChatMessage>
                {
                    new ChatMessage
                    {
                        Text = "🎉 Harika! Sorununuzu çözebildiğime sevindim! Başka bir konuda yardımcı olabilir miyim?",
                        IsBot = true,
                        Options = new List<ChatOption>
                        {
                            new() { Text = "🏠 Yeni Soru Sor", Value = "reset" },
                            new() { Text = "👋 Teşekkürler, Kapat", Value = "close" }
                        }
                    }
                };
                SaveSession(session);
                return Json(msgs);
            }

            if (request.OptionValue == "solved_no")
            {
                // ASLA pes etme! Her zaman alternatif çözüm sun.
                var msgs = SmartAnalyzerService.GetAlternativeSolution(session);
                SaveSession(session);
                return Json(msgs);
            }

            if (request.OptionValue == "close")
            {
                var msgs = new List<ChatMessage>
                {
                    new ChatMessage { Text = "İyi günler dilerim! 👋 Tekrar yardıma ihtiyacınız olursa buradayım. Her zaman sorabilirsiniz!", IsBot = true }
                };
                return Json(msgs);
            }

            // Category selection or tree navigation
            if (session.SelectedCategory == null)
            {
                session.LastSolutionCategory = request.OptionValue;
                session.AttemptCount = 0;
                session.TriedSolutions.Clear();
                var msgs = TroubleshootingEngine.ProcessCategory(request.OptionValue!, session);
                SaveSession(session);
                return Json(msgs);
            }
            else
            {
                var msgs = TroubleshootingEngine.ProcessResponse(request.OptionValue!, session);
                SaveSession(session);
                return Json(msgs);
            }
        }

        [HttpPost("/api/chat/message")]
        public IActionResult Message([FromBody] ChatRequest request)
        {
            var session = GetSession();
            if (!string.IsNullOrEmpty(request.Message))
            {
                string inputType = request.OptionValue ?? session.CurrentNodeId;

                // If there's a pending input field, process it normally
                if (!string.IsNullOrEmpty(request.OptionValue) && request.OptionValue != "free_text")
                {
                    var msgs = TroubleshootingEngine.ProcessInputMessage(inputType, request.Message, session);
                    SaveSession(session);
                    return Json(msgs);
                }

                // Free-text analysis - Smart Analyzer
                var analyzerMsgs = SmartAnalyzerService.AnalyzeUserMessage(request.Message, session);
                SaveSession(session);
                return Json(analyzerMsgs);
            }
            return Json(new List<ChatMessage>());
        }
    }
}
