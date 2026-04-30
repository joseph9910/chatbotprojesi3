using chatbot_proje.Models;

namespace chatbot_proje.Services
{
    public static class TroubleshootingEngine
    {
        public static List<ChatMessage> GetWelcomeMessages(string language)
        {
            var isEn = language == "en";
            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = isEn
                ? "Hello. I am IT Support Chatbot. Choose a category or describe the issue in your own words."
                : "Merhaba. Ben BT Destek Chatbot. Bir kategori seçebilir veya sorununuzu kendi cümlelerinizle yazabilirsiniz.",
                    IsBot = true,
                    MessageType = "question",
                    Options = GetCategoryOptions(language)
                }
            };
        }

        public static List<ChatMessage> ProcessCategory(string category, ChatSession session)
        {
            session.SelectedCategory = category;
            session.LastSolutionCategory = category;
            session.CurrentNodeId = $"{category}_start";
            session.AttemptCount = 0;
            session.TriedSolutions.Clear();

            var isEn = session.Language == "en";
            var messages = new List<ChatMessage>
            {
                Status(isEn
                    ? $"Category selected: {CategoryName(category, session.Language)}. I will ask a few focused questions."
                    : $"Kategori seçildi: {CategoryName(category, session.Language)}. Size birkaç kısa soru soracağım.",
                    category)
            };
            messages.AddRange(GetNodeMessages(session.CurrentNodeId, session));
            return messages;
        }

        public static List<ChatMessage> ProcessResponse(string response, ChatSession session)
        {
            session.UserInputs[session.CurrentNodeId] = response;
            var nextNode = GetNextNode(session.CurrentNodeId, response);
            session.CurrentNodeId = nextNode;
            return GetNodeMessages(nextNode, session);
        }

        public static List<ChatMessage> ProcessInputMessage(string inputNodeId, string message, ChatSession session)
        {
            session.UserInputs[$"{inputNodeId}_input"] = message;
            session.LastIssueSummary = message;
            session.CurrentNodeId = inputNodeId;
            return GetNodeMessages(inputNodeId, session);
        }

        public static List<string> BuildTriedSteps(ChatSession session)
        {
            var steps = new List<string>();
            if (!string.IsNullOrWhiteSpace(session.SelectedCategory))
            {
                steps.Add($"Category: {session.SelectedCategory}");
            }

            steps.AddRange(session.UserInputs.Select(input => $"{input.Key}: {input.Value}"));
            steps.AddRange(session.TriedSolutions);
            return steps.Distinct().ToList();
        }

        public static string CategoryName(string? category, string language)
        {
            var isEn = language == "en";
            return category switch
            {
                "printer" => isEn ? "Printer" : "Yazıcı",
                "internet" => isEn ? "Network / Internet" : "Ağ / İnternet",
                "password" => isEn ? "Password / Account" : "Şifre / Hesap",
                "software" => isEn ? "Software" : "Yazılım",
                "hardware" => isEn ? "Hardware" : "Donanım",
                _ => isEn ? "General" : "Genel"
            };
        }

        private static List<ChatMessage> GetNodeMessages(string nodeId, ChatSession session)
        {
            var en = session.Language == "en";
            return nodeId switch
            {
                "printer_start" => Ask(en ? "Is the printer powered on and ready?" : "Yazıcı açık ve hazır durumda mı?", YesNo("printer_power", session.Language), "printer"),
                "printer_power_yes" => Ask(en ? "How is the printer connected?" : "Yazıcı bilgisayara nasıl bağlı?", new List<ChatOption>
                {
                    Option(en ? "USB cable" : "USB kablo", "printer_conn_usb", "usb"),
                    Option(en ? "Wi-Fi / wireless" : "Wi-Fi / kablosuz", "printer_conn_wifi", "wifi"),
                    Option(en ? "Ethernet network cable" : "Ethernet ağ kablosu", "printer_conn_eth", "network")
                }, "printer"),
                "printer_power_no" => Solve(session, "printer", en ? "Power check" : "Güç kontrolü", en
                    ? "Check the power cable, try another outlet, hold the power button for 5 seconds, then restart the printer."
                    : "Güç kablosunu kontrol edin, farklı priz deneyin, güç düğmesine 5 saniye basılı tutun ve yazıcıyı yeniden başlatın."),
                "printer_paper_jam" => Solve(session, "printer", en ? "Paper jam check" : "Kağıt sıkışması kontrolü", en
                    ? "Turn the printer off first. Open the paper tray and rear cover if available, then gently pull the jammed paper in the paper path direction. Do not tear the paper. Check for small paper pieces, close all covers, reload the tray neatly, and turn the printer on again."
                    : "Önce yazıcıyı kapatın. Kağıt tepsisini ve varsa arka kapağı açın, sıkışan kağıdı yırtmadan kağıdın ilerleme yönünde yavaşça çıkarın. Küçük kağıt parçaları kalmadığını kontrol edin, kapakları kapatın, kağıdı düzgün yerleştirin ve yazıcıyı tekrar açın."),
                "printer_toner" => Solve(session, "printer", en ? "Toner and print quality check" : "Toner ve baskı kalitesi kontrolü", en
                    ? "Remove and gently shake the toner cartridge, place it back firmly, then print a test page. If the print is still faded or streaked, replace the toner or cartridge."
                    : "Toner/kartuşu çıkarıp hafifçe sallayın, yerine tam oturtun ve test sayfası yazdırın. Baskı hâlâ soluk veya çizgiliyse toner ya da kartuş değişimi gerekir."),
                "printer_offline" => Solve(session, "printer", en ? "Offline printer check" : "Çevrimdışı yazıcı kontrolü", en
                    ? "Open Printers & scanners, make sure the printer is not paused or offline, set it as default, then restart the printer and try a test page."
                    : "Yazıcılar ve tarayıcılar ekranını açın, yazıcının duraklatılmış veya çevrimdışı olmadığını kontrol edin, varsayılan yazıcı yapın, ardından yazıcıyı yeniden başlatıp test sayfası deneyin."),
                "printer_queue" => Solve(session, "printer", en ? "Print queue reset" : "Yazdırma kuyruğu sıfırlama", en
                    ? "Cancel stuck print jobs, restart the printer, then restart the Print Spooler service from Services. After that, send one small test page."
                    : "Takılı kalan yazdırma işlerini iptal edin, yazıcıyı yeniden başlatın, ardından Hizmetler ekranından Print Spooler hizmetini yeniden başlatın. Sonra küçük bir test sayfası gönderin."),
                "printer_conn_usb" => Solve(session, "printer", en ? "USB connection reset" : "USB bağlantısını sıfırlama", en
                    ? "Try another USB port, remove the printer from Windows settings, reconnect the cable, then add the printer again."
                    : "Farklı USB portu deneyin, yazıcıyı Windows ayarlarından kaldırın, kabloyu yeniden takın ve yazıcıyı tekrar ekleyin."),
                "printer_conn_wifi" => Solve(session, "printer", en ? "Wireless printer check" : "Kablosuz yazıcı kontrolü", en
                    ? "Confirm the printer and computer are on the same Wi-Fi, restart the printer, then add it again from Printers & scanners."
                    : "Yazıcı ve bilgisayarın aynı Wi-Fi ağında olduğunu kontrol edin, yazıcıyı yeniden başlatın ve Yazıcılar bölümünden tekrar ekleyin."),
                "printer_conn_eth" => Solve(session, "printer", en ? "Network printer check" : "Ağ yazıcısı kontrolü", en
                    ? "Check the Ethernet cable and port lights, print the network information page, then add the printer by IP address."
                    : "Ethernet kablosunu ve port ışıklarını kontrol edin, ağ bilgi sayfasını yazdırın ve yazıcıyı IP adresiyle ekleyin."),

                "internet_start" => Ask(en ? "Which connection are you using?" : "Hangi bağlantı türünü kullanıyorsunuz?", new List<ChatOption>
                {
                    Option("Wi-Fi", "internet_wifi", "wifi"),
                    Option("Ethernet", "internet_eth", "network"),
                    Option(en ? "VPN / corporate access" : "VPN / şirket erişimi", "internet_vpn", "shield")
                }, "internet"),
                "internet_wifi" => Solve(session, "internet", en ? "Wi-Fi recovery" : "Wi-Fi kurtarma", en
                    ? "Turn Wi-Fi off and on, forget and reconnect to the network, restart the modem, then run Windows network troubleshooter."
                    : "Wi-Fi'yi kapatıp açın, ağı unutup tekrar bağlanın, modemi yeniden başlatın ve Windows ağ sorun gidericisini çalıştırın."),
                "internet_eth" => Solve(session, "internet", en ? "Ethernet recovery" : "Ethernet kurtarma", en
                    ? "Reseat both cable ends, try another port, then run `ipconfig /release`, `ipconfig /renew`, and `ipconfig /flushdns`."
                    : "Kablonun iki ucunu çıkarıp takın, farklı port deneyin, ardından `ipconfig /release`, `ipconfig /renew` ve `ipconfig /flushdns` komutlarını çalıştırın."),
                "internet_vpn" => Solve(session, "internet", en ? "VPN triage" : "VPN ön kontrolü", en
                    ? "Reconnect VPN, verify your password and MFA, switch networks if possible, then check whether internal portals open."
                    : "VPN bağlantısını yenileyin, şifre ve MFA doğrulamasını kontrol edin, mümkünse farklı ağ deneyin ve iç portalların açılıp açılmadığını test edin."),

                "password_start" => Ask(en ? "Which account has the issue?" : "Hangi hesapta sorun yaşıyorsunuz?", new List<ChatOption>
                {
                    Option(en ? "Windows sign-in" : "Windows oturumu", "password_windows", "desktop"),
                    Option(en ? "Email / Outlook" : "E-posta / Outlook", "password_email", "mail"),
                    Option("VPN", "password_vpn", "shield")
                }, "password"),
                "password_windows" => Solve(session, "password", en ? "Windows sign-in check" : "Windows oturum kontrolü", en
                    ? "Check Caps Lock and keyboard layout, try the on-screen keyboard, then use the self-service password reset portal."
                    : "Caps Lock ve klavye dilini kontrol edin, ekran klavyesiyle deneyin ve self-servis şifre sıfırlama portalını kullanın."),
                "password_email" => Solve(session, "password", en ? "Email credential refresh" : "E-posta kimlik bilgisi yenileme", en
                    ? "Sign in from Outlook Web, update the password in Outlook, and clear old entries from Windows Credential Manager."
                    : "Outlook Web üzerinden giriş deneyin, Outlook içindeki şifreyi güncelleyin ve Windows Kimlik Bilgileri Yöneticisi'ndeki eski kayıtları temizleyin."),
                "password_vpn" => Solve(session, "password", en ? "VPN credential check" : "VPN kimlik doğrulama kontrolü", en
                    ? "Confirm your account is not locked, approve MFA promptly, and retry after reconnecting to the internet."
                    : "Hesabınızın kilitli olmadığını kontrol edin, MFA onayını zamanında verin ve internet bağlantısını yenileyip tekrar deneyin."),

                "software_start" => Ask(en ? "Which software scenario fits best?" : "Hangi yazılım senaryosu daha uygun?", new List<ChatOption>
                {
                    Option("Outlook", "software_outlook", "mail"),
                    Option(en ? "Office app" : "Office uygulaması", "software_office", "document"),
                    Option(en ? "App error / crash" : "Uygulama hatası / çökme", "software_error", "alert")
                }, "software"),
                "software_outlook" => Solve(session, "software", "Outlook", en
                    ? "Restart Outlook in safe mode with `outlook /safe`, rebuild the profile if needed, and verify mailbox access from the web."
                    : "`outlook /safe` ile güvenli modda açın, gerekirse profili yeniden oluşturun ve web üzerinden posta kutusu erişimini doğrulayın."),
                "software_office" => Solve(session, "software", "Office", en
                    ? "Run Office Quick Repair, disable recent add-ins, update Office, then retry the document."
                    : "Office Hızlı Onarım çalıştırın, son eklentileri devre dışı bırakın, Office'i güncelleyin ve belgeyi yeniden deneyin."),
                "software_error" => AskInput(en ? "Please paste the exact error message." : "Lütfen ekrandaki hata mesajını aynen yazın.", "software_error_detail", session.Language, "software"),
                "software_error_detail" => Solve(session, "software", en ? "Error message triage" : "Hata mesajı ön analizi", BuildSoftwareErrorSolution(session, en)),

                "hardware_start" => Ask(en ? "Which hardware area is affected?" : "Hangi donanım alanında sorun var?", new List<ChatOption>
                {
                    Option(en ? "Display / monitor" : "Ekran / monitör", "hardware_display", "monitor"),
                    Option(en ? "Keyboard / mouse" : "Klavye / mouse", "hardware_input", "keyboard"),
                    Option(en ? "Battery / power" : "Batarya / güç", "hardware_power", "battery")
                }, "hardware"),
                "hardware_display" => Solve(session, "hardware", en ? "Display check" : "Ekran kontrolü", en
                    ? "Check the display cable, try Win+Ctrl+Shift+B, switch projection mode with Win+P, then update the display driver."
                    : "Ekran kablosunu kontrol edin, Win+Ctrl+Shift+B deneyin, Win+P ile görüntü modunu değiştirin ve ekran sürücüsünü güncelleyin."),
                "hardware_input" => Solve(session, "hardware", en ? "Input device check" : "Giriş cihazı kontrolü", en
                    ? "Try another USB port, replace batteries for wireless devices, remove the device from Device Manager, then restart."
                    : "Farklı USB portu deneyin, kablosuz cihazların pilini değiştirin, Aygıt Yöneticisi'nden cihazı kaldırıp yeniden başlatın."),
                "hardware_power" => Solve(session, "hardware", en ? "Power check" : "Güç kontrolü", en
                    ? "Check the adapter and outlet, hold the power button for 15 seconds, disconnect peripherals, then boot again."
                    : "Adaptör ve prizi kontrol edin, güç düğmesine 15 saniye basılı tutun, çevre birimlerini çıkarın ve yeniden başlatın."),

                _ => new List<ChatMessage>
                {
                    new ChatMessage
                    {
                        Text = en
                            ? "I could not match that step. Return to the main menu and try again."
                            : "Bu adımı eşleştiremedim. Ana menüye dönüp tekrar deneyebilirsiniz.",
                        IsBot = true,
                        MessageType = "status",
                        Options = new List<ChatOption> { Option(en ? "Main menu" : "Ana menü", "reset", "home") }
                    }
                }
            };
        }

        private static List<ChatOption> GetCategoryOptions(string language)
        {
            var en = language == "en";
            return new List<ChatOption>
            {
                Option(en ? "Printer issues" : "Yazıcı sorunları", "printer", "printer"),
                Option(en ? "Network / internet" : "Ağ / internet", "internet", "wifi"),
                Option(en ? "Password / account" : "Şifre / hesap", "password", "key"),
                Option(en ? "Software errors" : "Yazılım hataları", "software", "app"),
                Option(en ? "Hardware issues" : "Donanım sorunları", "hardware", "cpu")
            };
        }

        private static List<ChatMessage> Ask(string question, List<ChatOption> options, string category)
        {
            return new List<ChatMessage>
            {
                new()
                {
                    Text = question,
                    IsBot = true,
                    MessageType = "question",
                    Category = category,
                    Options = options
                }
            };
        }

        private static ChatMessage Status(string text, string category)
        {
            return new ChatMessage
            {
                Text = text,
                IsBot = true,
                MessageType = "status",
                Category = category
            };
        }

        private static List<ChatMessage> AskInput(string question, string inputNodeId, string language, string category)
        {
            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = question,
                    IsBot = true,
                    MessageType = "question",
                    Category = category,
                    IsInput = true,
                    InputPlaceholder = language == "en" ? "Type the detail here..." : "Detayı buraya yazın...",
                    InputType = inputNodeId
                }
            };
        }

        private static List<ChatMessage> Solve(ChatSession session, string category, string title, string solution)
        {
            session.LastSolutionCategory = category;
            session.SelectedCategory ??= category;
            session.TriedSolutions.Add(title);

            var en = session.Language == "en";
            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = $"**{title}**\n\n{solution}",
                    IsBot = true,
                    MessageType = "solution",
                    Category = category,
                    Severity = InferSeverity(category),
                    SuggestedActions = new List<string> { title }
                },
                new ChatMessage
                {
                    Text = en ? "Did this resolve the issue?" : "Bu çözüm sorununuzu giderdi mi?",
                    IsBot = true,
                    MessageType = "question",
                    Category = category,
                    Options = new List<ChatOption>
                    {
                        Option(en ? "Yes, resolved" : "Evet, çözüldü", "solved_yes", "check"),
                        Option(en ? "No, keep troubleshooting" : "Hayır, devam edelim", "solved_no", "tools"),
                        Option(en ? "Main menu" : "Ana menü", "reset", "home")
                    }
                }
            };
        }

        private static List<ChatOption> YesNo(string baseNodeId, string language)
        {
            var en = language == "en";
            return new List<ChatOption>
            {
                Option(en ? "Yes" : "Evet", $"{baseNodeId}_yes", "check"),
                Option(en ? "No" : "Hayır", $"{baseNodeId}_no", "x")
            };
        }

        private static ChatOption Option(string text, string value, string icon)
        {
            return new ChatOption { Text = text, Value = value, Icon = icon };
        }

        private static string GetNextNode(string currentNode, string response)
        {
            if (response == "reset")
            {
                return "root";
            }

            if (response == "yes" || response == "no")
            {
                return $"{currentNode}_{response}";
            }

            return response;
        }

        private static string InferSeverity(string category)
        {
            return category is "password" or "internet" ? "high" : "medium";
        }

        private static string BuildSoftwareErrorSolution(ChatSession session, bool en)
        {
            var detail = session.UserInputs.GetValueOrDefault("software_error_detail_input", "");
            if (detail.Contains("access", StringComparison.OrdinalIgnoreCase) ||
                detail.Contains("erişim", StringComparison.OrdinalIgnoreCase))
            {
                return en
                    ? "Run the app as administrator, check folder permissions, and confirm corporate security software is not blocking it."
                    : "Uygulamayı yönetici olarak çalıştırın, klasör izinlerini kontrol edin ve kurumsal güvenlik yazılımının engellemediğini doğrulayın.";
            }

            if (detail.Contains("dll", StringComparison.OrdinalIgnoreCase))
            {
                return en
                    ? "Repair the application, install the latest Visual C++ Redistributable package, then run `sfc /scannow`."
                    : "Uygulamayı onarın, güncel Visual C++ Redistributable paketini kurun ve `sfc /scannow` çalıştırın.";
            }

            return en
                ? "Restart the app, update it, disable recent add-ins, and check Windows Event Viewer for the same error time."
                : "Uygulamayı yeniden başlatın, güncelleyin, son eklentileri kapatın ve aynı saat için Windows Event Viewer kayıtlarını kontrol edin.";
        }
    }
}
