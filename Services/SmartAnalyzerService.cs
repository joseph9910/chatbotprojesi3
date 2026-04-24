using chatbot_proje.Models;

namespace chatbot_proje.Services
{
    public static class SmartAnalyzerService
    {
        /// <summary>
        /// Analyzes free-text user input and returns appropriate troubleshooting messages.
        /// Acts like a 10+ year experienced IT support specialist.
        /// </summary>
        public static List<ChatMessage> AnalyzeUserMessage(string message, ChatSession session)
        {
            string lower = message.ToLower().Trim();

            // Detect category
            var (category, subIssue, confidence) = DetectIssue(lower);

            if (confidence < 0.3)
            {
                // Not enough info - ask clarifying questions (never give up!)
                return AskForDetails(lower);
            }

            // Route to the appropriate category
            session.SelectedCategory = category;
            session.LastSolutionCategory = category;

            // If we detected a specific sub-issue, go directly there
            if (!string.IsNullOrEmpty(subIssue))
            {
                session.CurrentNodeId = subIssue;
                return TroubleshootingEngine.ProcessResponse(subIssue, session);
            }

            // Otherwise start the category flow
            return TroubleshootingEngine.ProcessCategory(category, session);
        }

        private static (string category, string? subIssue, double confidence) DetectIssue(string text)
        {
            // === YAZICI ===
            if (ContainsAny(text, "yazıcı", "printer", "yazdır", "baskı", "toner", "kartuş", "mürekkep", "kağıt sıkış", "print"))
            {
                string? sub = null;
                if (ContainsAny(text, "açılmıyor", "güç", "ışık yanmıyor", "çalışmıyor"))
                    sub = "printer_power_no";
                else if (ContainsAny(text, "wifi", "kablosuz", "wireless"))
                    sub = "printer_conn_wifi";
                else if (ContainsAny(text, "usb", "kablo"))
                    sub = "printer_conn_usb";
                else if (ContainsAny(text, "sıkış", "jam"))
                    sub = "printer_jam_yes";
                else if (ContainsAny(text, "kuyruk", "queue", "bekliyor"))
                    sub = "printer_queue_yes";
                return ("printer", sub, 0.9);
            }

            // === İNTERNET ===
            if (ContainsAny(text, "internet", "wifi", "ağ", "bağlantı", "net", "web", "site açılmıyor",
                "yavaş", "kopuyor", "bağlanamıyorum", "ethernet", "modem", "router"))
            {
                string? sub = null;
                if (ContainsAny(text, "yavaş", "slow", "ağır"))
                    sub = "internet_slow";
                else if (ContainsAny(text, "kopuyor", "kesiliyor", "aralıklı"))
                    sub = "internet_intermittent";
                else if (ContainsAny(text, "site açılmıyor", "engel", "blok"))
                    sub = "internet_blocked";
                else if (ContainsAny(text, "wifi", "kablosuz"))
                    sub = "internet_wifi";
                else if (ContainsAny(text, "kablo", "ethernet"))
                    sub = "internet_eth";
                return ("internet", sub, 0.9);
            }

            // === ŞİFRE ===
            if (ContainsAny(text, "şifre", "parola", "password", "oturum", "giriş yapamıyorum",
                "login", "kilitlendi", "hesap", "şifremi unuttum"))
            {
                string? sub = null;
                if (ContainsAny(text, "windows", "bilgisayar giriş", "oturum aç"))
                    sub = "password_windows";
                else if (ContainsAny(text, "mail", "outlook", "e-posta", "eposta"))
                    sub = "password_email";
                else if (ContainsAny(text, "vpn"))
                    sub = "password_vpn";
                else if (ContainsAny(text, "unuttum", "hatırlamıyorum", "sıfırla"))
                    sub = "password_forgot";
                return ("password", sub, 0.85);
            }

            // === YAZILIM ===
            if (ContainsAny(text, "hata", "error", "çöküyor", "crash", "donuyor", "açılmıyor",
                "uygulama", "program", "yazılım", "office", "word", "excel", "outlook",
                "güncelleme", "update", "kurulum", "install", "yükle"))
            {
                string? sub = null;
                if (ContainsAny(text, "office", "word", "excel", "powerpoint"))
                    sub = "software_office";
                else if (ContainsAny(text, "outlook", "mail"))
                    sub = "software_outlook";
                else if (ContainsAny(text, "tarayıcı", "chrome", "firefox", "edge", "browser"))
                    sub = "software_browser";
                else if (ContainsAny(text, "yavaş", "slow", "ağır", "kasıyor"))
                    sub = "software_slow";
                else if (ContainsAny(text, "güncelleme", "update"))
                    sub = "software_update";
                else if (ContainsAny(text, "kurulum", "install", "yükle"))
                    sub = "software_install";
                return ("software", sub, 0.8);
            }

            // === DONANIM ===
            if (ContainsAny(text, "ekran", "monitör", "klavye", "mouse", "fare", "ses",
                "hoparlör", "mikrofon", "batarya", "şarj", "pil", "disk", "hard disk",
                "ssd", "mavi ekran", "bsod", "açılmıyor", "kapanıyor", "fan"))
            {
                string? sub = null;
                if (ContainsAny(text, "mavi ekran", "bsod", "blue screen"))
                    sub = "hardware_bsod";
                else if (ContainsAny(text, "ekran", "monitör", "görüntü"))
                    sub = "hardware_display";
                else if (ContainsAny(text, "klavye", "mouse", "fare", "touchpad"))
                    sub = "hardware_input";
                else if (ContainsAny(text, "ses", "hoparlör", "mikrofon", "kulaklık"))
                    sub = "hardware_audio";
                else if (ContainsAny(text, "batarya", "şarj", "pil"))
                    sub = "hardware_battery";
                else if (ContainsAny(text, "disk", "hard disk", "ssd", "depolama", "yer kalmadı"))
                    sub = "hardware_disk";
                else if (ContainsAny(text, "açılmıyor", "kapanıyor", "fan"))
                    sub = "hardware_noboot";
                return ("hardware", sub, 0.8);
            }

            // Low confidence - need more info
            if (ContainsAny(text, "sorun", "problem", "çalışmıyor", "bozuk", "arıza", "yardım"))
            {
                return ("unknown", null, 0.2);
            }

            return ("unknown", null, 0.1);
        }

        private static List<ChatMessage> AskForDetails(string text)
        {
            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = "Anlıyorum, size yardımcı olmak istiyorum! 🤝\n\n" +
                           "Sorununuzu daha iyi anlayabilmem için birkaç bilgiye ihtiyacım var:\n\n" +
                           "1. **Hangi cihazda** sorun yaşıyorsunuz? (bilgisayar, yazıcı, telefon)\n" +
                           "2. **Ne zaman başladı** bu sorun?\n" +
                           "3. **Ekranda bir hata mesajı** görüyor musunuz?\n\n" +
                           "Ya da aşağıdaki kategorilerden birini seçebilirsiniz:",
                    IsBot = true,
                    Options = new List<ChatOption>
                    {
                        new() { Text = "🖨️ Yazıcı Problemleri", Value = "printer" },
                        new() { Text = "🌐 İnternet Sorunları", Value = "internet" },
                        new() { Text = "🔑 Şifre Problemleri", Value = "password" },
                        new() { Text = "💻 Yazılım Hataları", Value = "software" },
                        new() { Text = "🔧 Donanım Problemleri", Value = "hardware" }
                    }
                }
            };
        }

        /// <summary>
        /// Returns alternative solutions when user says "didn't work".
        /// Never gives up - always has a new approach to try.
        /// </summary>
        public static List<ChatMessage> GetAlternativeSolution(ChatSession session)
        {
            session.AttemptCount++;
            string category = session.LastSolutionCategory ?? session.SelectedCategory ?? "general";

            if (session.AttemptCount == 1)
            {
                return GetLevel2Solution(category, session);
            }
            else if (session.AttemptCount == 2)
            {
                return GetLevel3Solution(category, session);
            }
            else
            {
                return GetEscalationSolution(category, session);
            }
        }

        private static List<ChatMessage> GetLevel2Solution(string category, ChatSession session)
        {
            string solution = category switch
            {
                "printer" => "🔄 **Alternatif Çözüm - Yazıcı Sıfırlama**\n\n" +
                    "Önceki adımlar işe yaramadıysa, şimdi farklı bir yöntem deneyelim:\n\n" +
                    "1. Yazıcıyı tamamen **kapatın** ve prizden çekin\n" +
                    "2. **2 dakika** bekleyin (bu önemli, acele etmeyin)\n" +
                    "3. Bu sırada bilgisayarınızda:\n" +
                    "   - Win+R tuşlarına basın\n" +
                    "   - `services.msc` yazıp Enter'a basın\n" +
                    "   - **Print Spooler** servisini bulun\n" +
                    "   - Sağ tıklayıp **Yeniden Başlat** deyin\n" +
                    "4. Şimdi yazıcıyı **tekrar prize takıp açın**\n" +
                    "5. Ayarlar > Cihazlar > Yazıcılar'dan yazıcınızı **kaldırın**\n" +
                    "6. **Yazıcı Ekle** butonuyla yeniden ekleyin\n\n" +
                    "💡 Bu işlem yazıcı bağlantısını sıfırdan kurar.",

                "internet" => "🔄 **Alternatif Çözüm - Ağ Ayarlarını Sıfırlama**\n\n" +
                    "Şimdi ağ ayarlarını tamamen sıfırlayalım:\n\n" +
                    "1. **Komut İstemcisini yönetici olarak** açın:\n" +
                    "   - Başlat'a sağ tıklayın > Terminal (Yönetici)\n" +
                    "2. Şu komutları **tek tek** yazıp Enter'a basın:\n" +
                    "   ```\n" +
                    "   netsh winsock reset\n" +
                    "   netsh int ip reset\n" +
                    "   ipconfig /release\n" +
                    "   ipconfig /flushdns\n" +
                    "   ipconfig /renew\n" +
                    "   ```\n" +
                    "3. Bilgisayarı **yeniden başlatın**\n" +
                    "4. WiFi ağınızı **unutun** ve tekrar bağlanın\n\n" +
                    "⚡ Bu işlem tüm ağ ayarlarını fabrika ayarlarına döndürür.",

                "password" => "🔄 **Alternatif Çözüm - Şifre Kurtarma**\n\n" +
                    "Farklı bir yöntem deneyelim:\n\n" +
                    "1. Giriş ekranında **Num Lock** ve **Caps Lock** durumunu kontrol edin\n" +
                    "2. Ekran klavyesini kullanın:\n" +
                    "   - Giriş ekranında sağ alttaki **Erişilebilirlik** simgesine tıklayın\n" +
                    "   - **Ekran Klavyesi** seçin\n" +
                    "   - Şifrenizi ekran klavyesiyle girin\n" +
                    "3. İşe yaramazsa:\n" +
                    "   - Farklı bir kullanıcı hesabıyla giriş yapın\n" +
                    "   - Denetim Masası > Kullanıcı Hesapları'ndan şifre sıfırlayın\n\n" +
                    "🔑 Fiziksel klavyenizde bir tuş takılmış olabilir.",

                "software" => "🔄 **Alternatif Çözüm - Temiz Başlangıç**\n\n" +
                    "Şimdi 'temiz önyükleme' yapalım:\n\n" +
                    "1. Win+R tuşlarına basın, `msconfig` yazıp Enter'a basın\n" +
                    "2. **Hizmetler** sekmesine gidin\n" +
                    "3. **Tüm Microsoft hizmetlerini gizle** kutusunu işaretleyin\n" +
                    "4. **Tümünü devre dışı bırak** butonuna tıklayın\n" +
                    "5. **Başlangıç** sekmesinde > Görev Yöneticisini Aç\n" +
                    "6. Tüm başlangıç öğelerini **devre dışı bırakın**\n" +
                    "7. Bilgisayarı **yeniden başlatın**\n" +
                    "8. Sorunlu uygulamayı tekrar deneyin\n\n" +
                    "🔍 Bu yöntem, çakışan yazılımları tespit eder.",

                "hardware" => "🔄 **Alternatif Çözüm - Donanım Teşhis**\n\n" +
                    "Şimdi donanım testleri yapalım:\n\n" +
                    "1. **Bellek testi**: Win+R > `mdsched.exe` > Şimdi yeniden başlat\n" +
                    "2. **Disk kontrolü**: Komut İstemcisi (Yönetici) > `chkdsk C: /f /r`\n" +
                    "3. **Sistem dosyaları**: `sfc /scannow` komutunu çalıştırın\n" +
                    "4. **DISM onarımı**: `DISM /Online /Cleanup-Image /RestoreHealth`\n" +
                    "5. **Aygıt Yöneticisi**: Sarı ünlem işareti olan cihaz var mı kontrol edin\n\n" +
                    "⚙️ Bu testler sorunun kaynağını tespit etmemize yardımcı olacak.",

                _ => "🔄 **Farklı Bir Yaklaşım Deneyelim**\n\n" +
                    "1. Bilgisayarınızı tamamen **kapatıp 1 dakika bekleyin**\n" +
                    "2. Tüm USB cihazları çıkarın\n" +
                    "3. Bilgisayarı açın ve sadece gerekli cihazları takın\n" +
                    "4. Windows güncellemelerini kontrol edin:\n" +
                    "   Ayarlar > Güncelleme > Güncellemeleri denetle\n\n" +
                    "🔧 Temiz bir başlangıç çoğu sorunu çözer."
            };

            session.TriedSolutions.Add("level2_" + category);
            return new List<ChatMessage>
            {
                new ChatMessage { Text = "Anlıyorum, endişelenmeyin! 💪 Farklı bir yöntem deneyelim.", IsBot = true },
                new ChatMessage { Text = solution, IsBot = true },
                new ChatMessage
                {
                    Text = "Bu adımları deneyebilir misiniz? Sonucu bana bildirin.",
                    IsBot = true,
                    Options = new List<ChatOption>
                    {
                        new() { Text = "✅ Evet, sorun çözüldü!", Value = "solved_yes" },
                        new() { Text = "❌ Bu da olmadı", Value = "solved_no" },
                        new() { Text = "🏠 Ana Menüye Dön", Value = "reset" }
                    }
                }
            };
        }

        private static List<ChatMessage> GetLevel3Solution(string category, ChatSession session)
        {
            string solution = category switch
            {
                "printer" => "🔧 **Gelişmiş Çözüm - Driver Temizliği**\n\n" +
                    "Bu sefer köklü bir temizlik yapalım:\n\n" +
                    "1. **Eski driver'ı tamamen kaldırın**:\n" +
                    "   - Denetim Masası > Programlar > İlgili yazıcı yazılımını kaldırın\n" +
                    "2. **Driver artıklarını temizleyin**:\n" +
                    "   - Win+R > `printui /s /t2`\n" +
                    "   - Yazıcı sürücünüzü seçip **Kaldır** > Sürücü ve paketi kaldır\n" +
                    "3. **Bilgisayarı yeniden başlatın**\n" +
                    "4. **Güncel driver'ı üretici sitesinden indirin**\n" +
                    "5. **Yönetici olarak** kurulumu başlatın\n\n" +
                    "📌 Yazıcınızın IP adresini öğrenmek için yazıcı panelinden ağ bilgilerini yazdırın.",

                "internet" => "🔧 **Gelişmiş Çözüm - DNS ve Proxy**\n\n" +
                    "Daha derin bir müdahale yapalım:\n\n" +
                    "1. **Google DNS kullanın**:\n" +
                    "   - Ağ Bağlantıları > WiFi/Ethernet > Özellikler\n" +
                    "   - IPv4 > DNS: `8.8.8.8` ve `8.8.4.4`\n" +
                    "2. **Proxy ayarlarını kontrol edin**:\n" +
                    "   - Ayarlar > Ağ > Proxy > Her şeyi **kapalı** yapın\n" +
                    "3. **Firewall geçici kapatın**:\n" +
                    "   - Windows Güvenliği > Güvenlik Duvarı > Kapalı (test için)\n" +
                    "4. **Ağ bağdaştırıcısını sıfırlayın**:\n" +
                    "   - Aygıt Yöneticisi > Ağ Bağdaştırıcıları > Kaldır > Yeniden başlat\n\n" +
                    "🌐 Bunlar kurumsal ağlarda sıkça karşılaşılan sorunları çözer.",

                "software" => "🔧 **Gelişmiş Çözüm - Sistem Onarımı**\n\n" +
                    "Sistem düzeyinde onarım yapalım:\n\n" +
                    "1. **Sistem dosyalarını onarın**:\n" +
                    "   ```\n" +
                    "   sfc /scannow\n" +
                    "   DISM /Online /Cleanup-Image /RestoreHealth\n" +
                    "   ```\n" +
                    "2. **Güvenli Modda deneyin**:\n" +
                    "   - Ayarlar > Kurtarma > Gelişmiş Başlangıç > Güvenli Mod\n" +
                    "3. **Sistem Geri Yükleme** kullanın:\n" +
                    "   - Win+R > `rstrui` > Sorun öncesi tarihi seçin\n" +
                    "4. **Yeni kullanıcı hesabı** oluşturup orada deneyin\n\n" +
                    "💡 Güvenli Modda çalışıyorsa sorun bir eklenti veya servisten kaynaklanıyor.",

                _ => "🔧 **Gelişmiş Çözüm**\n\n" +
                    "1. **Güvenli Modda** başlatın ve sorunu tekrar test edin\n" +
                    "2. **Sistem Geri Yükleme** yapın (Win+R > `rstrui`)\n" +
                    "3. **Event Viewer** loglarını kontrol edin (Win+R > `eventvwr.msc`)\n" +
                    "4. **Windows Update** ile tüm güncellemeleri yükleyin\n\n" +
                    "📋 Event Viewer'daki hata mesajını bana yazarsanız daha spesifik yardımcı olabilirim."
            };

            session.TriedSolutions.Add("level3_" + category);
            return new List<ChatMessage>
            {
                new ChatMessage { Text = "Tamam, vazgeçmiyoruz! 🎯 Şimdi daha gelişmiş bir yöntem uygulayalım.", IsBot = true },
                new ChatMessage { Text = solution, IsBot = true },
                new ChatMessage
                {
                    Text = "Bu adımları uyguladıktan sonra durumu bana bildirin.",
                    IsBot = true,
                    Options = new List<ChatOption>
                    {
                        new() { Text = "✅ Evet, sorun çözüldü!", Value = "solved_yes" },
                        new() { Text = "❌ Hâlâ çözülmedi", Value = "solved_no" },
                        new() { Text = "🏠 Ana Menüye Dön", Value = "reset" }
                    }
                }
            };
        }

        private static List<ChatMessage> GetEscalationSolution(string category, ChatSession session)
        {
            session.TriedSolutions.Add("escalation_" + category);
            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = "💪 Birlikte çok şey denedik, ama sorununuz biraz daha özel ilgi gerektiriyor.\n\n" +
                           "Şimdi size **en etkili çözüm yollarını** sunuyorum:\n\n" +
                           "**🖥️ Uzaktan Destek (En Hızlı)**\n" +
                           "BT ekibimiz bilgisayarınıza uzaktan bağlanarak sorunu anında çözebilir.\n" +
                           "📞 Dahili: **1234** | 📧 destek@sirket.com\n\n" +
                           "**🎫 Destek Talebi Oluşturun**\n" +
                           "helpdesk.sirket.com adresinden ticket açın. Şu bilgileri ekleyin:\n" +
                           "- Sorun açıklaması\n" +
                           "- Denediğiniz adımlar (bu sohbeti ekran görüntüsü alarak ekleyebilirsiniz)\n" +
                           "- Bilgisayar adınız (Win+R > `hostname` yazarak öğrenebilirsiniz)\n\n" +
                           "**📅 Yerinde Destek Randevusu**\n" +
                           "BT ekibi masanıza gelip soruna yerinde bakabilir.\n" +
                           "Randevu için: helpdesk.sirket.com > Yerinde Destek\n\n" +
                           "⏰ **Yanıt süreleri**: Acil: 30 dk | Normal: 4 saat | Düşük: 1 iş günü",
                    IsBot = true
                },
                new ChatMessage
                {
                    Text = "Başka bir konuda daha yardımcı olabilir miyim?",
                    IsBot = true,
                    Options = new List<ChatOption>
                    {
                        new() { Text = "🏠 Yeni Soru Sor", Value = "reset" },
                        new() { Text = "👋 Teşekkürler", Value = "close" }
                    }
                }
            };
        }

        private static bool ContainsAny(string text, params string[] keywords)
        {
            return keywords.Any(k => text.Contains(k));
        }
    }
}
