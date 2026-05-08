using chatbot_proje.Models;

namespace chatbot_proje.Services
{
    public static class SmartAnalyzerService
    {
        public static List<ChatMessage> AnalyzeUserMessage(string message, ChatSession session, string? aiInsight = null)
        {
            session.LastIssueSummary = message.Trim();
            var (category, subIssue, confidence) = DetectIssue(message);

            if (!string.IsNullOrWhiteSpace(aiInsight) && IsComplexIssue(message))
            {
                session.SelectedCategory = category == "general" ? "software" : category;
                session.LastSolutionCategory = session.SelectedCategory;
                return AiSolution(aiInsight, session);
            }

            if (confidence < 0.3)
            {
                return AskForDetails(session.Language, aiInsight);
            }

            session.SelectedCategory = category;
            session.LastSolutionCategory = category;

            var messages = new List<ChatMessage>();
            if (!string.IsNullOrWhiteSpace(aiInsight) && string.IsNullOrEmpty(subIssue))
            {
                messages.Add(new ChatMessage
                {
                    Text = aiInsight,
                    IsBot = true,
                    MessageType = "status",
                    Category = category
                });
            }

            messages.AddRange(!string.IsNullOrEmpty(subIssue)
                ? TroubleshootingEngine.ProcessResponse(subIssue, session)
                : TroubleshootingEngine.ProcessCategory(category, session));

            return messages;
        }

        private static List<ChatMessage> AiSolution(string aiInsight, ChatSession session)
        {
            var en = session.Language == "en";
            session.TriedSolutions.Add(en ? "AI-assisted triage" : "AI destekli ön analiz");

            return new List<ChatMessage>
            {
                new()
                {
                    Text = aiInsight.Trim(),
                    IsBot = true,
                    MessageType = "solution",
                    Category = session.SelectedCategory,
                    Severity = session.SelectedCategory is "internet" or "password" ? "high" : "medium",
                    SuggestedActions = new List<string> { en ? "AI-assisted triage" : "AI destekli ön analiz" }
                },
                new()
                {
                    Text = en
                        ? "Try these steps and tell me the result. Did it fix the issue?"
                        : "Bu adımları deneyip sonucu bana bildirin. Sorun düzeldi mi?",
                    IsBot = true,
                    MessageType = "question",
                    Category = session.SelectedCategory,
                    Options = new List<ChatOption>
                    {
                        new() { Text = en ? "Yes, resolved" : "Evet, çözüldü", Value = "solved_yes", Icon = "check" },
                        new() { Text = en ? "No, keep going" : "Hayır, devam edelim", Value = "solved_no", Icon = "tools" },
                        new() { Text = en ? "Main menu" : "Ana menü", Value = "reset", Icon = "home" }
                    }
                }
            };
        }

        public static List<ChatMessage> GetAlternativeSolution(ChatSession session)
        {
            session.AttemptCount++;
            var en = session.Language == "en";
            var category = session.LastSolutionCategory ?? session.SelectedCategory ?? "general";
            var categoryName = TroubleshootingEngine.CategoryName(category, session.Language);

            if (session.AttemptCount == 1)
            {
                var title = en ? "Let's try a second simple check" : "İkinci basit kontrolü deneyelim";
                session.TriedSolutions.Add(title);
                return AlternativeSolution(session, category, title, GetSecondStep(category, en));
            }

            if (session.AttemptCount == 2)
            {
                var title = en ? "One more deeper check" : "Biraz daha detaylı bakalım";
                session.TriedSolutions.Add(title);
                return AlternativeSolution(session, category, title, GetThirdStep(category, en));
            }

            session.TriedSolutions.Add(en ? "Ticket recommended after retry" : "Tekrar denemelerden sonra ticket önerildi");
            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = en
                        ? $"We tried a few safe checks for {categoryName}. At this point, a support ticket is the right next step. I will include the issue summary and the steps already tried."
                        : $"{categoryName} için birkaç güvenli kontrol denedik. Bu noktada destek talebi açmak doğru adım. Sorun özetini ve denenen adımları talebe ekleyeceğim.",
                    IsBot = true,
                    MessageType = "ticket",
                    Category = category,
                    Severity = category is "internet" or "password" ? "high" : "medium",
                    Options = new List<ChatOption>
                    {
                        new() { Text = en ? "Create support ticket" : "Destek talebi oluştur", Value = "create_ticket", Icon = "ticket" },
                        new() { Text = en ? "Main menu" : "Ana menü", Value = "reset", Icon = "home" }
                    }
                }
            };
        }

        private static List<ChatMessage> AlternativeSolution(ChatSession session, string category, string title, string body)
        {
            var en = session.Language == "en";
            var safeBody = CorporateSafeAlternative(category, body, en);
            return new List<ChatMessage>
            {
                new()
                {
                    Text = $"**{title}**\n\n{safeBody}",
                    IsBot = true,
                    MessageType = "solution",
                    Category = category,
                    Severity = category is "internet" or "password" ? "high" : "medium",
                    SuggestedActions = new List<string> { title }
                },
                new()
                {
                    Text = en
                        ? "Try this and tell me the result. Did it fix the issue?"
                        : "Bunu deneyip sonucu bana bildirin. Sorun düzeldi mi?",
                    IsBot = true,
                    MessageType = "question",
                    Category = category,
                    Options = new List<ChatOption>
                    {
                        new() { Text = en ? "Yes, resolved" : "Evet, çözüldü", Value = "solved_yes", Icon = "check" },
                        new() { Text = en ? "No, keep going" : "Hayır, devam edelim", Value = "solved_no", Icon = "tools" },
                        new() { Text = en ? "Main menu" : "Ana menü", Value = "reset", Icon = "home" }
                    }
                }
            };
        }

        private static string CorporateSafeAlternative(string category, string body, bool en)
        {
            if (ContainsAny(body, "Print Spooler", "remove the printer", "Windows'tan"))
            {
                return en
                    ? "Restart the printer, confirm the correct printer is selected, and send one small test page. If the printer stays missing, offline, or stuck, note the printer name and location so BT can check the queue or driver safely."
                    : "Yazıcıyı yeniden başlatın, doğru yazıcının seçili olduğunu kontrol edin ve küçük bir test sayfası gönderin. Yazıcı hâlâ görünmüyorsa, çevrimdışı ise veya takılı kalıyorsa yazıcı adı ve konumunu not edin; kuyruk veya sürücü kontrolünü BT güvenli şekilde yapsın.";
            }

            if (ContainsAny(body, "Command Prompt", "ipconfig", "Komut"))
            {
                return en
                    ? "Turn Wi-Fi off and on or unplug and reconnect the network cable. Then try the company portal in the browser. If available, test one approved alternative network such as guest Wi-Fi or mobile hotspot."
                    : "Wi-Fi'yi kapatıp açın veya ağ kablosunu çıkarıp tekrar takın. Ardından tarayıcıdan şirket portalını deneyin. Mümkünse misafir Wi-Fi ya da mobil hotspot gibi onaylı alternatif bir ağda bir kez test edin.";
            }

            if (ContainsAny(body, "Task Manager", "safe mode", "add-ins", "GÃ¶rev", "gÃ¼venli mod"))
            {
                return en
                    ? "Save your work, close the app normally, reopen it, and try the web version or a different browser if available. If it repeats, note the exact message and time for BT."
                    : "Çalışmanızı kaydedin, uygulamayı normal şekilde kapatıp tekrar açın ve varsa web sürümünü ya da farklı bir tarayıcıyı deneyin. Sorun tekrarlarsa hata mesajını ve saatini BT için not edin.";
            }

            return body;
        }

        private static string GetSecondStep(string category, bool en)
        {
            return category switch
            {
                "printer" => en
                    ? "Turn the printer off, unplug it for 60 seconds, restart the computer, then select the correct printer in the print window and send one small test page."
                    : "Yazıcıyı kapatın, fişini 60 saniye çıkarın, bilgisayarı yeniden başlatın, ardından yazdırma ekranında doğru yazıcıyı seçip küçük bir test sayfası gönderin.",
                "internet" => en
                    ? "Restart Wi-Fi or unplug and reconnect the network cable. Then try the company portal in the browser. If available, test one approved alternative network."
                    : "Wi-Fi'yi kapatıp açın veya ağ kablosunu çıkarıp takın. Ardından tarayıcıdan şirket portalını deneyin. Mümkünse onaylı alternatif bir ağda bir kez test edin.",
                "password" => en
                    ? "Check Caps Lock, keyboard language, and Num Lock. If possible, type the password once in Notepad to confirm the keys are correct, then try again."
                    : "Caps Lock, klavye dili ve Num Lock durumunu kontrol edin. Mümkünse şifreyi önce Not Defteri'nde yazıp tuşların doğru çalıştığını görün, sonra tekrar deneyin.",
                "software" => en
                    ? "Save your work, close the app normally, reopen it, and test once in a different browser or the web version if it exists."
                    : "Çalışmanızı kaydedin, uygulamayı normal şekilde kapatıp yeniden açın ve varsa web sürümünde ya da farklı tarayıcıda bir kez deneyin.",
                "hardware" => en
                    ? "Disconnect extra USB devices, restart the computer, and test only the affected device. This helps us see whether another device is causing the issue."
                    : "Ek USB cihazlarını çıkarın, bilgisayarı yeniden başlatın ve sadece sorunlu cihazı test edin. Böylece başka bir cihazın etkileyip etkilemediğini anlarız.",
                _ => en
                    ? "Restart the computer once, reopen only the needed app, and try the same action again."
                    : "Bilgisayarı bir kez yeniden başlatın, sadece gerekli uygulamayı açın ve aynı işlemi tekrar deneyin."
            };
        }

        private static string GetThirdStep(string category, bool en)
        {
            return category switch
            {
                "printer" => en
                    ? "Restart the printer, confirm the correct printer is selected, and send one small test page. If it stays missing, offline, or stuck, note the printer name and location so BT can check it safely."
                    : "Yazıcıyı yeniden başlatın, doğru yazıcının seçili olduğunu kontrol edin ve küçük bir test sayfası gönderin. Yazıcı hâlâ görünmüyor, çevrimdışı kalıyor veya takılıyorsa yazıcı adı ve konumunu BT için not edin.",
                "internet" => en
                    ? "Try one different network if available, such as mobile hotspot. If the issue disappears there, the office/home network is likely the source."
                    : "Mümkünse farklı bir ağ deneyin, örneğin mobil hotspot. Sorun orada yoksa kaynak büyük ihtimalle ofis/ev ağıdır.",
                "password" => en
                    ? "Use the password reset page or ask a colleague to confirm whether the same system opens for them. This tells us if it is your account or the service."
                    : "Şifre sıfırlama sayfasını deneyin veya aynı sistemin bir iş arkadaşınızda açılıp açılmadığını kontrol edin. Böylece hesabınız mı servis mi anlarız.",
                "software" => en
                    ? "Try the web version or a different browser if available, then note the exact error message, time, and the action that triggered it."
                    : "Varsa web sürümünü ya da farklı bir tarayıcıyı deneyin. Sorun tekrarlarsa hata mesajını, saatini ve hatadan önce yaptığınız işlemi not alın.",
                "hardware" => en
                    ? "Test the device on another computer if possible. If it fails there too, the device may need replacement."
                    : "Mümkünse cihazı başka bir bilgisayarda deneyin. Orada da çalışmıyorsa cihaz değişimi gerekebilir.",
                _ => en
                    ? "Check whether the issue happens for another user or another device. This helps narrow down the cause."
                    : "Sorunun başka kullanıcıda veya başka cihazda olup olmadığını kontrol edin. Bu, kaynağı daraltmamıza yardım eder."
            };
        }

        private static (string category, string? subIssue, double confidence) DetectIssue(string text)
        {
            var lower = NormalizeForSearch(text);

            if (ContainsAny(lower, "printer", "yazici", "yazdir", "toner", "kartus", "baski", "cikti"))
            {
                if (ContainsAny(lower, "kagit", "sikis", "jam")) return ("printer", "printer_paper_jam", 0.95);
                if (ContainsAny(lower, "toner", "kartus", "soluk", "cizgi")) return ("printer", "printer_toner", 0.9);
                if (ContainsAny(lower, "offline", "cevrimdisi", "hazir degil")) return ("printer", "printer_offline", 0.9);
                if (ContainsAny(lower, "kuyruk", "bekliyor", "takildi", "takili")) return ("printer", "printer_queue", 0.9);
                if (ContainsAny(lower, "cikti vermiyor", "basmiyor", "cikmiyor", "gelmiyor", "yazdirmiyor", "print etmiyor")) return ("printer", "printer_queue", 0.9);
                if (ContainsAny(lower, "wifi", "kablosuz")) return ("printer", "printer_conn_wifi", 0.9);
                if (ContainsAny(lower, "usb", "kablo")) return ("printer", "printer_conn_usb", 0.9);
                return ("printer", null, 0.8);
            }

            if (ContainsAny(lower, "internet", "wifi", "ag", "network", "vpn", "ethernet", "baglanti", "kopuyor"))
            {
                if (ContainsAny(lower, "vpn")) return ("internet", "internet_vpn", 0.9);
                if (ContainsAny(lower, "ethernet", "kablo")) return ("internet", "internet_eth", 0.9);
                if (ContainsAny(lower, "wifi", "kablosuz")) return ("internet", "internet_wifi", 0.9);
                return ("internet", null, 0.8);
            }

            if (ContainsAny(lower, "sifre", "parola", "password", "login", "oturum", "hesap", "account"))
            {
                if (ContainsAny(lower, "outlook", "mail", "e-posta", "eposta")) return ("password", "password_email", 0.9);
                if (ContainsAny(lower, "vpn")) return ("password", "password_vpn", 0.9);
                return ("password", null, 0.8);
            }

            if (ContainsAny(lower, "outlook", "office", "word", "excel", "uygulama", "program", "software", "error", "hata", "cok"))
            {
                if (ContainsAny(lower, "outlook")) return ("software", "software_outlook", 0.9);
                if (ContainsAny(lower, "office", "word", "excel")) return ("software", "software_office", 0.9);
                return ("software", null, 0.8);
            }

            if (ContainsAny(lower, "ekran", "monitor", "klavye", "mouse", "batarya", "sarj", "hardware", "donanim"))
            {
                if (ContainsAny(lower, "ekran", "monitor")) return ("hardware", "hardware_display", 0.9);
                if (ContainsAny(lower, "klavye", "mouse")) return ("hardware", "hardware_input", 0.9);
                if (ContainsAny(lower, "batarya", "sarj")) return ("hardware", "hardware_power", 0.9);
                return ("hardware", null, 0.8);
            }

            return ("general", null, ContainsAny(lower, "sorun", "problem", "issue") ? 0.2 : 0.1);
        }

        private static List<ChatMessage> AskForDetails(string language, string? aiInsight)
        {
            var en = language == "en";
            var messages = new List<ChatMessage>();
            if (!string.IsNullOrWhiteSpace(aiInsight))
            {
                messages.Add(new ChatMessage { Text = aiInsight, IsBot = true, MessageType = "status" });
            }

            messages.Add(new ChatMessage
            {
                Text = en
                    ? "I need one more detail to route this correctly. Which area is affected?"
                    : "Bunu doğru yönlendirmek için bir bilgiye daha ihtiyacım var. Hangi alan etkileniyor?",
                IsBot = true,
                MessageType = "question",
                Options = TroubleshootingEngine.GetWelcomeMessages(language)[0].Options
            });
            return messages;
        }

        private static bool ContainsAny(string text, params string[] keywords)
        {
            return keywords.Any(text.Contains);
        }

        private static string NormalizeForSearch(string text)
        {
            return text
                .ToLowerInvariant()
                .Replace('ı', 'i')
                .Replace('İ', 'i')
                .Replace('ğ', 'g')
                .Replace('ü', 'u')
                .Replace('ş', 's')
                .Replace('ö', 'o')
                .Replace('ç', 'c');
        }

        private static bool IsComplexIssue(string text)
        {
            var lower = NormalizeForSearch(text);
            return lower.Any(char.IsDigit) ||
                   ContainsAny(lower, "failed", "exception", "timeout", "handshake", "0x", "kod", "code", "erp", "sap");
        }
    }
}
