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
                    ? "Cancel stuck print jobs if the queue screen allows it, restart the printer, wait 30 seconds, then send one small test page. If the same job stays stuck, stop here so BT can clear the queue safely."
                    : "Kuyruk ekranı izin veriyorsa takılı yazdırma işlerini iptal edin, yazıcıyı kapatıp 30 saniye bekleyin, tekrar açıp küçük bir test sayfası gönderin. Aynı iş takılı kalıyorsa burada durun; kuyruğu BT güvenli şekilde temizlesin."),
                "printer_conn_usb" => Solve(session, "printer", en ? "USB connection reset" : "USB bağlantısını sıfırlama", en
                    ? "Check both ends of the USB cable, try another nearby USB port if available, restart the printer, then select the correct printer in the print window. If the printer is still missing, note the printer name and location for BT."
                    : "USB kablonun iki ucunu kontrol edin, varsa yakındaki başka bir USB portunu deneyin, yazıcıyı yeniden başlatın ve yazdırma ekranında doğru yazıcıyı seçin. Yazıcı hâlâ görünmüyorsa yazıcı adını ve konumunu BT için not edin."),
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
                    ? "Check both ends of the network cable and confirm the port light is on. Try the company portal in a browser and, if available, test Wi-Fi once. If only Ethernet fails, BT should check the desk port or network profile."
                    : "Ağ kablosunun iki ucunu kontrol edin ve port ışığının yandığını doğrulayın. Tarayıcıdan şirket portalını deneyin, mümkünse bir kez Wi-Fi ile test edin. Sadece kablolu bağlantı çalışmıyorsa masa portu veya ağ profili BT tarafından kontrol edilmelidir."),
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
                    ? "Close Outlook and open it again. Then try Outlook Web from the browser. If web mail works but the desktop app still fails, note the exact error and time so BT can check the mailbox profile safely."
                    : "Outlook'u kapatıp tekrar açın. Ardından tarayıcıdan Outlook Web'i deneyin. Web posta çalışıyor ama masaüstü uygulaması hata veriyorsa hata mesajını ve saatini not edin; BT posta profilini güvenli şekilde kontrol etsin."),
                "software_office" => Solve(session, "software", "Office", en
                    ? "Save your work, close the Office app, reopen the file, and try one different document. If your company has Office Web, test the same file there. If the issue repeats, capture the file name and error for BT."
                    : "Çalışmanızı kaydedin, Office uygulamasını kapatıp dosyayı yeniden açın ve farklı bir belgeyle deneyin. Kurumunuzda Office Web varsa aynı dosyayı orada test edin. Sorun tekrarlarsa dosya adını ve hatayı BT için not edin."),
                "software_error" => AskInput(en ? "Please paste the exact error message." : "Lütfen ekrandaki hata mesajını aynen yazın.", "software_error_detail", session.Language, "software"),
                "software_error_detail" => Solve(session, "software", en ? "Error message triage" : "Hata mesajı ön analizi", BuildSoftwareErrorSolution(session, en)),

                "hardware_start" => Ask(en ? "Which hardware area is affected?" : "Hangi donanım alanında sorun var?", new List<ChatOption>
                {
                    Option(en ? "Display / monitor" : "Ekran / monitör", "hardware_display", "monitor"),
                    Option(en ? "Keyboard / mouse" : "Klavye / mouse", "hardware_input", "keyboard"),
                    Option(en ? "Battery / power" : "Batarya / güç", "hardware_power", "battery")
                }, "hardware"),
                "hardware_display" => Solve(session, "hardware", en ? "Display check" : "Ekran kontrolü", en
                    ? "Check the monitor power and display cable, then press Win+P and choose the expected display mode. If it is a laptop, also check brightness. If the screen still does not return, BT should inspect the device."
                    : "Monitörün güç ve görüntü kablosunu kontrol edin, ardından Win+P ile doğru görüntü modunu seçin. Dizüstü bilgisayarsa parlaklığı da kontrol edin. Ekran hâlâ gelmiyorsa cihaz BT tarafından incelenmelidir."),
                "hardware_input" => Solve(session, "hardware", en ? "Input device check" : "Giriş cihazı kontrolü", en
                    ? "Try another USB port, check the on/off switch, and replace batteries for wireless devices. If there is a receiver, reconnect it once. If the device still fails, BT should test or replace it."
                    : "Farklı bir USB portu deneyin, açma-kapama düğmesini kontrol edin ve kablosuz cihazlarda pili değiştirin. Alıcı varsa bir kez çıkarıp takın. Cihaz hâlâ çalışmıyorsa BT test etmeli veya değiştirmelidir."),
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
            var safeSolution = CorporateSafeSolution(solution, en);
            var guidedSolution = CommonCauseSolution(category, title, safeSolution, en);
            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = $"**{title}**\n\n{guidedSolution}",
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

        private static string CommonCauseSolution(string category, string title, string fallback, bool en)
        {
            if (category == "printer" && ContainsAny(title, "Print queue", "Yazd"))
            {
                return en
                    ? "Likely causes:\n- A stuck job is blocking the print queue.\n- The printer is offline, paused, or waiting for paper.\n- A simple connection issue is stopping new jobs from reaching the printer.\n\nWhat to try:\n1. Open the print queue and cancel only the waiting jobs you sent.\n2. Check that the printer is on, has paper, covers are closed, and no warning light is shown.\n3. Restart the printer, wait 30 seconds, then send one small test page.\n\nIf the same job stays stuck, stop here so BT can clear the queue safely."
                    : "Muhtemel nedenler:\n- Kuyrukta takılı kalan bir yazdırma işi yeni işleri engelliyor olabilir.\n- Yazıcı çevrimdışı, duraklatılmış veya kağıt bekliyor olabilir.\n- Basit bir bağlantı sorunu yazdırma işinin yazıcıya ulaşmasını engelliyor olabilir.\n\nDenenecek güvenli adımlar:\n1. Yazdırma kuyruğunu açıp yalnızca size ait bekleyen işleri iptal edin.\n2. Yazıcının açık olduğunu, kağıt olduğunu, kapakların kapalı olduğunu ve uyarı ışığı olmadığını kontrol edin.\n3. Yazıcıyı kapatıp 30 saniye bekleyin, tekrar açıp küçük bir test sayfası gönderin.\n\nAynı iş takılı kalıyorsa burada durun; kuyruğu BT güvenli şekilde temizlesin.";
            }

            if (category == "printer" && ContainsAny(title, "Offline", "Çevrim", "USB", "Wireless", "Network printer", "Kablosuz", "baÄŸlant", "AÄŸ"))
            {
                return en
                    ? "Likely causes:\n- The wrong printer is selected.\n- The printer lost Wi-Fi, USB, or network connection.\n- The printer is in an offline or paused state.\n\nWhat to try:\n1. In the print window, confirm you selected the correct printer name.\n2. Check the cable or make sure the computer and printer are on the same Wi-Fi/network.\n3. Restart the printer and send one small test page.\n\nIf the printer is still missing or offline, note the printer name and location for BT."
                    : "Muhtemel nedenler:\n- Yazdırma ekranında yanlış yazıcı seçilmiş olabilir.\n- Yazıcı Wi-Fi, USB veya ağ bağlantısını kaybetmiş olabilir.\n- Yazıcı çevrimdışı ya da duraklatılmış durumda kalmış olabilir.\n\nDenenecek güvenli adımlar:\n1. Yazdırma ekranında doğru yazıcı adını seçtiğinizi kontrol edin.\n2. Kabloyu kontrol edin veya bilgisayar ile yazıcının aynı Wi-Fi/ağda olduğundan emin olun.\n3. Yazıcıyı yeniden başlatıp küçük bir test sayfası gönderin.\n\nYazıcı hâlâ görünmüyor veya çevrimdışı kalıyorsa yazıcı adını ve konumunu BT için not edin.";
            }

            if (category == "internet" && ContainsAny(title, "Wi-Fi", "Ethernet"))
            {
                return en
                    ? "Likely causes:\n- Wi-Fi signal is weak or the cable/port is loose.\n- The device is connected to the network but not reaching the internet.\n- The issue is limited to one website, app, or company portal.\n\nWhat to try:\n1. Check the Wi-Fi or cable icon and confirm it says connected.\n2. Open the company portal and one public website to see whether the issue is general or only one service.\n3. Turn Wi-Fi off and on, or unplug and reconnect the network cable.\n4. If possible, test one approved alternative network such as guest Wi-Fi or mobile hotspot.\n\nIf only your device fails while others work, BT should check the network profile."
                    : "Muhtemel nedenler:\n- Wi-Fi sinyali zayıf olabilir veya kablo/port gevşemiş olabilir.\n- Cihaz ağa bağlı görünse de internete çıkamıyor olabilir.\n- Sorun sadece tek bir site, uygulama veya şirket portalıyla sınırlı olabilir.\n\nDenenecek güvenli adımlar:\n1. Wi-Fi veya kablo simgesini kontrol edin ve bağlantının bağlı göründüğünü doğrulayın.\n2. Sorunun genel mi yoksa tek servise özel mi olduğunu anlamak için şirket portalını ve bir genel web sitesini açmayı deneyin.\n3. Wi-Fi'yi kapatıp açın veya ağ kablosunu çıkarıp tekrar takın.\n4. Mümkünse misafir Wi-Fi ya da mobil hotspot gibi onaylı alternatif bir ağda test edin.\n\nDiğer cihazlar çalışırken sadece sizin cihazınızda sorun varsa ağ profili BT tarafından kontrol edilmelidir.";
            }

            if (category == "internet" && ContainsAny(title, "VPN"))
            {
                return en
                    ? "Likely causes:\n- Password or MFA approval did not complete in time.\n- The internet connection is unstable before VPN connects.\n- VPN is connected, but the internal portal is not reachable.\n\nWhat to try:\n1. Disconnect VPN and reconnect once.\n2. Approve MFA quickly and confirm your password is accepted.\n3. Before reconnecting VPN, open a normal website to confirm internet works.\n4. After VPN connects, test one internal portal.\n\nIf VPN connects but internal systems still do not open, note the portal name and error for BT."
                    : "Muhtemel nedenler:\n- Şifre veya MFA onayı zamanında tamamlanmamış olabilir.\n- VPN bağlanmadan önce internet bağlantısı kararsız olabilir.\n- VPN bağlı görünse de iç portal erişimi sağlanamıyor olabilir.\n\nDenenecek güvenli adımlar:\n1. VPN bağlantısını kesip bir kez yeniden bağlanın.\n2. MFA onayını hızlıca verin ve şifrenizin kabul edildiğini kontrol edin.\n3. VPN'e bağlanmadan önce normal bir web sitesini açarak internetin çalıştığını doğrulayın.\n4. VPN bağlandıktan sonra bir iç portalı test edin.\n\nVPN bağlıyken iç sistemler açılmıyorsa portal adını ve hatayı BT için not edin.";
            }

            if (category == "software" && ContainsAny(title, "Outlook"))
            {
                return en
                    ? "Likely causes:\n- Outlook is stuck while loading the mailbox profile.\n- The desktop app has a temporary session problem.\n- Mail service works, but the local Outlook profile needs BT review.\n\nWhat to try:\n1. Close Outlook and open it again once.\n2. Open Outlook Web in the browser and check whether mail loads there.\n3. Confirm internet or VPN is connected if you are outside the office.\n4. If Outlook Web works but the desktop app does not, note the exact error and time for BT.\n\nThis helps us understand whether the issue is the mailbox service or the local app profile."
                    : "Muhtemel nedenler:\n- Outlook posta profili yüklenirken takılmış olabilir.\n- Masaüstü uygulamasında geçici oturum sorunu oluşmuş olabilir.\n- Posta servisi çalışıyor ama yerel Outlook profili BT kontrolü gerektiriyor olabilir.\n\nDenenecek güvenli adımlar:\n1. Outlook'u kapatıp bir kez yeniden açın.\n2. Tarayıcıdan Outlook Web'i açıp postanın orada yüklenip yüklenmediğini kontrol edin.\n3. Ofis dışındaysanız internet veya VPN bağlantısının açık olduğunu doğrulayın.\n4. Outlook Web çalışıyor ama masaüstü uygulaması çalışmıyorsa hata mesajını ve saatini BT için not edin.\n\nBu ayrım sorunun posta servisinde mi yoksa yerel uygulama profilinde mi olduğunu anlamamıza yardım eder.";
            }

            if (category == "software" && ContainsAny(title, "Office"))
            {
                return en
                    ? "Likely causes:\n- The file itself may be damaged or locked by another user.\n- The Office app may have a temporary session problem.\n- The issue may be limited to desktop Office while Office Web still works.\n\nWhat to try:\n1. Save your work, close the Office app, and reopen the file.\n2. Try one different document to see whether the issue is file-specific.\n3. If your company has Office Web, open the same file there.\n4. If the issue repeats, note the file name, location, and exact error for BT."
                    : "Muhtemel nedenler:\n- Dosyanın kendisi bozulmuş veya başka bir kullanıcı tarafından kilitlenmiş olabilir.\n- Office uygulamasında geçici oturum sorunu oluşmuş olabilir.\n- Sorun sadece masaüstü Office'te olabilir, Office Web çalışıyor olabilir.\n\nDenenecek güvenli adımlar:\n1. Çalışmanızı kaydedin, Office uygulamasını kapatıp dosyayı yeniden açın.\n2. Sorunun dosyaya özel olup olmadığını anlamak için farklı bir belge deneyin.\n3. Kurumunuzda Office Web varsa aynı dosyayı orada açmayı deneyin.\n4. Sorun tekrarlarsa dosya adını, konumunu ve hata metnini BT için not edin.";
            }

            return fallback;
        }

        private static string CorporateSafeSolution(string solution, bool en)
        {
            if (ContainsAny(solution, "Print Spooler", "Hizmetler"))
            {
                return en
                    ? "Cancel stuck print jobs if the queue screen allows it, restart the printer, wait 30 seconds, then send one small test page. If the same job stays stuck, stop here so BT can clear the queue safely."
                    : "Kuyruk ekranı izin veriyorsa takılı yazdırma işlerini iptal edin, yazıcıyı kapatıp 30 saniye bekleyin, tekrar açıp küçük bir test sayfası gönderin. Aynı iş takılı kalıyorsa burada durun; kuyruğu BT güvenli şekilde temizlesin.";
            }

            if (ContainsAny(solution, "remove the printer", "Windows ayarlar"))
            {
                return en
                    ? "Check both ends of the USB cable, try another nearby USB port if available, restart the printer, then select the correct printer in the print window. If the printer is still missing, note the printer name and location for BT."
                    : "USB kablonun iki ucunu kontrol edin, varsa yakındaki başka bir USB portunu deneyin, yazıcıyı yeniden başlatın ve yazdırma ekranında doğru yazıcıyı seçin. Yazıcı hâlâ görünmüyorsa yazıcı adını ve konumunu BT için not edin.";
            }

            if (ContainsAny(solution, "ipconfig", "Komut"))
            {
                return en
                    ? "Check both ends of the network cable and confirm the port light is on. Try the company portal in a browser and, if available, test Wi-Fi once. If only Ethernet fails, BT should check the desk port or network profile."
                    : "Ağ kablosunun iki ucunu kontrol edin ve port ışığının yandığını doğrulayın. Tarayıcıdan şirket portalını deneyin, mümkünse bir kez Wi-Fi ile test edin. Sadece kablolu bağlantı çalışmıyorsa masa portu veya ağ profili BT tarafından kontrol edilmelidir.";
            }

            if (ContainsAny(solution, "outlook /safe", "safe mode", "gÃ¼venli mod"))
            {
                return en
                    ? "Close Outlook and open it again. Then try Outlook Web from the browser. If web mail works but the desktop app still fails, note the exact error and time so BT can check the mailbox profile safely."
                    : "Outlook'u kapatıp tekrar açın. Ardından tarayıcıdan Outlook Web'i deneyin. Web posta çalışıyor ama masaüstü uygulaması hata veriyorsa hata mesajını ve saatini not edin; BT posta profilini güvenli şekilde kontrol etsin.";
            }

            if (ContainsAny(solution, "Quick Repair", "add-ins", "HÄ±zlÄ± OnarÄ±m", "eklenti"))
            {
                return en
                    ? "Save your work, close the Office app, reopen the file, and try one different document. If your company has Office Web, test the same file there. If the issue repeats, capture the file name and error for BT."
                    : "Çalışmanızı kaydedin, Office uygulamasını kapatıp dosyayı yeniden açın ve farklı bir belgeyle deneyin. Kurumunuzda Office Web varsa aynı dosyayı orada test edin. Sorun tekrarlarsa dosya adını ve hatayı BT için not edin.";
            }

            if (ContainsAny(solution, "display driver", "sÃ¼rÃ¼cÃ¼"))
            {
                return en
                    ? "Check the monitor power and display cable, then press Win+P and choose the expected display mode. If it is a laptop, also check brightness. If the screen still does not return, BT should inspect the device."
                    : "Monitörün güç ve görüntü kablosunu kontrol edin, ardından Win+P ile doğru görüntü modunu seçin. Dizüstü bilgisayarsa parlaklığı da kontrol edin. Ekran hâlâ gelmiyorsa cihaz BT tarafından incelenmelidir.";
            }

            if (ContainsAny(solution, "Device Manager", "AygÄ±t"))
            {
                return en
                    ? "Try another USB port, check the on/off switch, and replace batteries for wireless devices. If there is a receiver, reconnect it once. If the device still fails, BT should test or replace it."
                    : "Farklı bir USB portu deneyin, açma-kapama düğmesini kontrol edin ve kablosuz cihazlarda pili değiştirin. Alıcı varsa bir kez çıkarıp takın. Cihaz hâlâ çalışmıyorsa BT test etmeli veya değiştirmelidir.";
            }

            if (ContainsAny(solution, "administrator", "yÃ¶netici"))
            {
                return en
                    ? "Sign out of the app and sign in again, then try the web version or an approved shared location if available. If access is still denied, note the exact screen and account name so BT can check permissions."
                    : "Uygulamadan çıkış yapıp tekrar giriş yapın, varsa web sürümünü veya onaylı ortak klasörü deneyin. Erişim hâlâ reddediliyorsa ekranı ve hesap adınızı not edin; izin kontrolünü BT yapmalıdır.";
            }

            if (ContainsAny(solution, "sfc /scannow", "Visual C++"))
            {
                return en
                    ? "Do not download missing files from the internet. Restart the app and the computer once, then try again. If the same message appears, share the app name, screenshot, and time with BT."
                    : "Eksik dosyayı internetten indirmeyin. Uygulamayı ve bilgisayarı bir kez yeniden başlatıp tekrar deneyin. Aynı mesaj görünürse uygulama adını, ekran görüntüsünü ve saati BT ile paylaşın.";
            }

            if (ContainsAny(solution, "Event Viewer"))
            {
                return en
                    ? "Close and reopen the app, try the same action once more, and test the web version if available. If it repeats, note the exact error text, time, and what you clicked before the error."
                    : "Uygulamayı kapatıp tekrar açın, aynı işlemi bir kez daha deneyin ve varsa web sürümünde test edin. Sorun tekrarlarsa hata metnini, saatini ve hata öncesinde hangi işlemi yaptığınızı not edin.";
            }

            return solution;
        }

        private static bool ContainsAny(string text, params string[] values)
        {
            return values.Any(value => text.Contains(value, StringComparison.OrdinalIgnoreCase));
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
                    ? "Sign out of the app and sign in again, then try the web version or an approved shared location if available. If access is still denied, note the exact screen and account name so BT can check permissions."
                    : "Uygulamadan çıkış yapıp tekrar giriş yapın, varsa web sürümünü veya onaylı ortak klasörü deneyin. Erişim hâlâ reddediliyorsa ekranı ve hesap adınızı not edin; izin kontrolünü BT yapmalıdır.";
            }

            if (detail.Contains("dll", StringComparison.OrdinalIgnoreCase))
            {
                return en
                    ? "Do not download missing files from the internet. Restart the app and the computer once, then try again. If the same message appears, share the app name, screenshot, and time with BT."
                    : "Eksik dosyayı internetten indirmeyin. Uygulamayı ve bilgisayarı bir kez yeniden başlatıp tekrar deneyin. Aynı mesaj görünürse uygulama adını, ekran görüntüsünü ve saati BT ile paylaşın.";
            }

            return en
                ? "Close and reopen the app, try the same action once more, and test the web version if available. If it repeats, note the exact error text, time, and what you clicked before the error."
                : "Uygulamayı kapatıp tekrar açın, aynı işlemi bir kez daha deneyin ve varsa web sürümünde test edin. Sorun tekrarlarsa hata metnini, saatini ve hata öncesinde hangi işlemi yaptığınızı not edin.";
        }
    }
}
