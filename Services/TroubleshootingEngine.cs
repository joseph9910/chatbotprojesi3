using chatbot_proje.Models;

namespace chatbot_proje.Services
{
    public static class TroubleshootingEngine
    {
        public static List<ChatMessage> GetWelcomeMessages()
        {
            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = "Merhaba 👋 Ben BT Destek Asistanınızım. Neyde sorun yaşıyorsunuz?",
                    IsBot = true,
                    Options = new List<ChatOption>
                    {
                        new() { Text = "🖨️ Yazıcı Problemleri", Value = "printer", Icon = "printer" },
                        new() { Text = "🌐 İnternet Sorunları", Value = "internet", Icon = "wifi" },
                        new() { Text = "🔑 Şifre Problemleri", Value = "password", Icon = "key" },
                        new() { Text = "💻 Yazılım Hataları", Value = "software", Icon = "code" },
                        new() { Text = "🔧 Donanım Problemleri", Value = "hardware", Icon = "cpu" }
                    }
                }
            };
        }

        public static List<ChatMessage> ProcessCategory(string category, ChatSession session)
        {
            session.SelectedCategory = category;
            session.CurrentNodeId = category + "_start";
            var msgs = new List<ChatMessage>
            {
                new ChatMessage { Text = "Sorununuzu çözebilmem için birkaç soru soracağım. Hadi başlayalım! 🔍", IsBot = true }
            };
            msgs.AddRange(GetNodeMessages(session.CurrentNodeId, session));
            return msgs;
        }

        public static List<ChatMessage> ProcessResponse(string response, ChatSession session)
        {
            session.UserInputs[session.CurrentNodeId] = response;
            string nextNode = GetNextNode(session.CurrentNodeId, response, session);
            session.CurrentNodeId = nextNode;
            return GetNodeMessages(nextNode, session);
        }

        public static List<ChatMessage> ProcessInputMessage(string inputNodeId, string message, ChatSession session)
        {
            session.UserInputs[inputNodeId + "_input"] = message;
            session.CurrentNodeId = inputNodeId;
            return GetNodeMessages(inputNodeId, session);
        }

        private static List<ChatMessage> GetNodeMessages(string nodeId, ChatSession session)
        {
            return nodeId switch
            {
                // ===== YAZICI PROBLEMLERİ =====
                "printer_start" => Ask("Öncelikle, yazıcınız elektrik prizine takılı mı ve güç ışığı yanıyor mu?", YesNo("printer_power")),
                "printer_power_yes" => Ask("Yazıcınız bilgisayara nasıl bağlı?", new List<ChatOption>
                {
                    new() { Text = "🔌 USB Kablo ile", Value = "printer_conn_usb" },
                    new() { Text = "📶 WiFi/Kablosuz", Value = "printer_conn_wifi" },
                    new() { Text = "🌐 Ağ Kablosu (Ethernet)", Value = "printer_conn_eth" }
                }),
                "printer_power_no" => Solve("⚡ Lütfen şu adımları deneyin:\n\n1. Yazıcının güç kablosunu prizden çıkarıp tekrar takın\n2. Farklı bir prize taklamayı deneyin\n3. Güç kablosunun hasarlı olup olmadığını kontrol edin\n4. Yazıcının güç düğmesine basılı tutun (5 saniye)\n\n⚠️ Sorun devam ederse yazıcınızın güç kaynağında arıza olabilir. Teknik servise başvurmanızı öneririm."),

                "printer_conn_usb" => Ask("USB kabloyu farklı bir porta taktığınızda durum değişiyor mu?", YesNo("printer_usb_port")),
                "printer_usb_port_yes" => Solve("✅ Sorun USB portunuzla ilgiliydi. Çalışan portu kullanmaya devam edebilirsiniz.\n\n💡 Arızalı USB portu için BT ekibinden destek talep edebilirsiniz."),
                "printer_usb_port_no" => AskInput("Yazıcınızın marka ve modelini yazın (örn: HP LaserJet Pro M404n):", "printer_model"),

                "printer_conn_wifi" => Ask("Yazıcınız WiFi ağına bağlı görünüyor mu? (Yazıcı ekranında WiFi simgesi var mı?)", YesNo("printer_wifi")),
                "printer_wifi_yes" => Ask("Bilgisayarınız ve yazıcınız aynı WiFi ağına bağlı mı?", YesNo("printer_same_net")),
                "printer_wifi_no" => Solve("📶 WiFi bağlantısını kurmak için:\n\n1. Yazıcının kontrol panelinde 'Kablosuz Ayarlar' menüsüne girin\n2. 'Kablosuz Kurulum Sihirbazı'nı başlatın\n3. Ağınızı seçip şifrenizi girin\n4. Bağlantı onayını bekleyin\n\n💡 WPS destekliyorsa modeminizdeki WPS butonuna basarak da bağlanabilirsiniz."),
                "printer_same_net_yes" => AskInput("Yazıcınızın marka ve modelini yazın (örn: HP LaserJet Pro M404n):", "printer_model"),
                "printer_same_net_no" => Solve("🌐 Yazıcı ve bilgisayarınız farklı ağlarda!\n\n1. Her iki cihazı da aynı WiFi ağına bağlayın\n2. Yazıcıyı ağdan çıkarıp tekrar bağlayın\n3. Bilgisayarınızda yazıcıyı yeniden ekleyin\n\nAyarlar > Cihazlar > Yazıcılar > Yazıcı Ekle"),

                "printer_conn_eth" => Ask("Ağ kablosu hem yazıcıya hem switch/modeme düzgün takılı mı?", YesNo("printer_eth")),
                "printer_eth_yes" => AskInput("Yazıcınızın marka ve modelini yazın (örn: HP LaserJet Pro M404n):", "printer_model"),
                "printer_eth_no" => Solve("🔌 Ethernet bağlantısını kontrol edin:\n\n1. Kabloyu her iki uçtan çıkarıp tekrar takın\n2. Kablonun sağlam olduğundan emin olun\n3. Switch/modem üzerindeki port ışığının yandığını kontrol edin\n4. Farklı bir kablo veya port deneyin"),

                "printer_model" => ProcessPrinterModel(session),

                "printer_driver_done_yes" => Ask("Driver kurulumu sonrası yazdırma testi yaptınız mı?", YesNo("printer_test")),
                "printer_driver_done_no" => Solve("🔄 Driver kurulumunda sorun yaşıyorsanız:\n\n1. Eski driver'ı tamamen kaldırın (Denetim Masası > Programlar)\n2. Bilgisayarı yeniden başlatın\n3. Driver'ı yönetici olarak çalıştırarak tekrar yükleyin\n\n❓ Hâlâ sorun varsa BT destek ekibine ticket açmanızı öneririm."),
                "printer_test_yes" => Ask("Yazdırma başarılı oldu mu?", YesNo("printer_print_ok")),
                "printer_test_no" => Solve("🖨️ Yazdırma testi yapın:\n\n1. Ayarlar > Cihazlar > Yazıcılar bölümüne gidin\n2. Yazıcınıza sağ tıklayın > Yazıcı Özellikleri\n3. 'Test Sayfası Yazdır' butonuna tıklayın"),
                "printer_print_ok_yes" => Solve("🎉 Harika! Yazıcınız artık düzgün çalışıyor. Başka bir sorunuz varsa yardımcı olmaktan memnuniyet duyarım!"),
                "printer_print_ok_no" => Ask("Yazdırma kuyruğunda bekleyen iş var mı?", YesNo("printer_queue")),
                "printer_queue_yes" => Solve("📋 Yazdırma kuyruğunu temizleyin:\n\n1. Ayarlar > Cihazlar > Yazıcılar\n2. Yazıcınıza tıklayın > Kuyruğu Aç\n3. Tüm belgeleri iptal edin\n4. Print Spooler servisini yeniden başlatın:\n   - Win+R > services.msc\n   - Print Spooler > Yeniden Başlat\n5. Tekrar yazdırmayı deneyin"),
                "printer_queue_no" => Ask("Yazıcıda kağıt sıkışması veya mürekkep/toner uyarısı var mı?", YesNo("printer_jam")),
                "printer_jam_yes" => Solve("🔧 Fiziksel sorun çözümü:\n\n1. **Kağıt sıkışması**: Yazıcıyı kapatın, kapakları açıp sıkışan kağıdı yavaşça çekin\n2. **Mürekkep/Toner**: Kartuşu çıkarıp hafifçe sallayın veya yeni kartuş takın\n3. **Temizlik**: Yazıcı kafasını temizleme işlemini çalıştırın\n\n⚠️ Garanti kapsamındaysa yetkili servise başvurun."),
                "printer_jam_no" => Solve("🔍 Gelişmiş sorun giderme:\n\n1. Yazıcıyı tamamen kapatıp 30 saniye bekleyin, tekrar açın\n2. Yazıcıyı cihazlardan kaldırıp yeniden ekleyin\n3. Windows sorun gidericisini çalıştırın:\n   Ayarlar > Güncelleme > Sorun Gider > Yazıcı\n\n📞 Sorun devam ederse BT destek hattını arayın: Dahili 1234"),

                // ===== İNTERNET SORUNLARI =====
                "internet_start" => Ask("İnternete WiFi üzerinden mi yoksa kablo ile mi bağlısınız?", new List<ChatOption>
                {
                    new() { Text = "📶 WiFi (Kablosuz)", Value = "internet_wifi" },
                    new() { Text = "🔌 Ethernet (Kablolu)", Value = "internet_eth" },
                    new() { Text = "📱 Mobil Hotspot", Value = "internet_mobile" }
                }),

                "internet_wifi" => Ask("WiFi simgesi görev çubuğunda görünüyor mu?", YesNo("internet_wifi_icon")),
                "internet_wifi_icon_yes" => Ask("WiFi bağlı görünüyor ama internet çalışmıyor mu?", YesNo("internet_wifi_nonet")),
                "internet_wifi_icon_no" => Ask("Bilgisayarınızın WiFi adaptörü açık mı? (Uçak modu kapalı mı?)", YesNo("internet_wifi_adapter")),
                "internet_wifi_adapter_yes" => Solve("📶 WiFi ağınızı göremiyorsanız:\n\n1. WiFi'yi kapatıp tekrar açın\n2. Modem/router'ı yeniden başlatın (30 sn bekleyin)\n3. Komut satırında şunu çalıştırın:\n   `netsh wlan show networks`\n4. Driver güncellemesi yapın:\n   Aygıt Yöneticisi > Ağ Bağdaştırıcıları > WiFi > Driver Güncelle"),
                "internet_wifi_adapter_no" => Solve("✈️ Uçak modunu kapatın:\n\n1. Görev çubuğundaki ağ simgesine tıklayın\n2. Uçak modunu kapatın\n3. Veya Fn + WiFi tuşuna basın (genellikle F2 veya F3)\n4. Ayarlar > Ağ ve İnternet > Uçak modu > Kapat"),

                "internet_wifi_nonet_yes" => Ask("Modem/Router'ınızı son 5 dakika içinde yeniden başlattınız mı?", YesNo("internet_modem_restart")),
                "internet_wifi_nonet_no" => Ask("İnternet yavaş mı çalışıyor yoksa bazı siteler mi açılmıyor?", new List<ChatOption>
                {
                    new() { Text = "🐌 İnternet çok yavaş", Value = "internet_slow" },
                    new() { Text = "🚫 Bazı siteler açılmıyor", Value = "internet_blocked" },
                    new() { Text = "⏱️ Aralıklı bağlantı kopması", Value = "internet_intermittent" }
                }),

                "internet_modem_restart_yes" => Solve("🔧 DNS ayarlarını sıfırlayın:\n\n1. Komut İstemcisini yönetici olarak açın\n2. Sırasıyla çalıştırın:\n   ```\n   ipconfig /release\n   ipconfig /flushdns\n   ipconfig /renew\n   ```\n3. DNS sunucularını değiştirin:\n   Ağ Ayarları > DNS > 8.8.8.8 ve 8.8.4.4\n\n📞 Sorun devam ederse internet servis sağlayıcınızı arayın."),
                "internet_modem_restart_no" => Solve("🔄 Modem/Router'ı yeniden başlatın:\n\n1. Modemin güç kablosunu çekin\n2. 30 saniye bekleyin\n3. Kabloyu tekrar takın\n4. Tüm ışıkların yanmasını bekleyin (2-3 dakika)\n5. İnterneti tekrar deneyin\n\n💡 Bu işlem çoğu bağlantı sorununu çözer!"),

                "internet_slow" => Solve("🐌 İnternet hızını artırmak için:\n\n1. **Hız testi yapın**: speedtest.net adresinden mevcut hızınızı ölçün\n2. **Arka plan uygulamaları**: İndirme yapan uygulamaları kapatın\n3. **Modem konumu**: Modemi merkezi bir konuma taşıyın\n4. **Kanal değiştirin**: Router ayarlarından WiFi kanalını değiştirin\n5. **5GHz kullanın**: Cihazınız destekliyorsa 5GHz ağına bağlanın\n6. **QoS ayarları**: Router'da öncelik ayarlarını yapın\n\n📊 Hızınız paketinizin %70'inden düşükse ISP'nizi arayın."),
                "internet_blocked" => Solve("🚫 Belirli siteler açılmıyorsa:\n\n1. **DNS değiştirin**: 8.8.8.8 / 1.1.1.1 kullanın\n2. **Cache temizleyin**: Tarayıcı geçmişi ve önbelleğini temizleyin\n3. **Farklı tarayıcı**: Başka bir tarayıcıda deneyin\n4. **Proxy kontrol**: Ayarlar > Proxy > Otomatik algıla açık olsun\n5. **Firewall**: Windows Defender Firewall ayarlarını kontrol edin\n\n🏢 Şirket ağındaysanız IT ekibi siteyi engellemiş olabilir."),
                "internet_intermittent" => Solve("⏱️ Aralıklı kopma sorunu için:\n\n1. **Sinyal gücü**: Modeme yaklaşarak test edin\n2. **Cihaz sayısı**: Ağdaki cihaz sayısını azaltın\n3. **Firmware**: Router firmware'ini güncelleyin\n4. **Kanal kalabalığı**: WiFi Analyzer uygulamasıyla boş kanal bulun\n5. **Ağ sıfırlama**: Ayarlar > Ağ > Ağ Sıfırlama\n\n📡 Sorun modeme yakınken de oluyorsa modemin arızalı olabilir."),

                "internet_eth" => Ask("Ethernet kablosu bilgisayara ve modeme/switch'e düzgün takılı mı?", YesNo("internet_eth_cable")),
                "internet_eth_cable_yes" => Ask("Bağlantı noktasındaki ışık yanıyor mu?", YesNo("internet_eth_light")),
                "internet_eth_cable_no" => Solve("🔌 Ethernet kablosunu kontrol edin:\n\n1. Kabloyu her iki uçtan çıkarıp tekrar takın (tık sesi duymalısınız)\n2. Kablonun kırık veya ezilmiş olmadığından emin olun\n3. Farklı bir kablo deneyin\n4. Farklı bir port deneyin"),
                "internet_eth_light_yes" => Solve("🔧 Kablolu bağlantı sorun giderme:\n\n1. Komut İstemcisini açın ve çalıştırın:\n   ```\n   ipconfig /release\n   ipconfig /renew\n   ipconfig /flushdns\n   ```\n2. Ağ bağdaştırıcısını devre dışı bırakıp tekrar etkinleştirin\n3. TCP/IP sıfırlama: `netsh int ip reset`\n4. Bilgisayarı yeniden başlatın"),
                "internet_eth_light_no" => Solve("💡 Port ışığı yanmıyorsa:\n\n1. Farklı bir Ethernet portu deneyin\n2. Farklı bir kablo ile test edin\n3. Başka bir cihazda aynı kabloyu deneyin\n4. Switch/modem üzerindeki portu kontrol edin\n\n⚠️ Ağ kartınız arızalı olabilir. USB Ethernet adaptör alternatif olabilir."),

                "internet_mobile" => Solve("📱 Mobil Hotspot sorun giderme:\n\n1. Telefonunuzda mobil verinin açık olduğundan emin olun\n2. Hotspot'u kapatıp tekrar açın\n3. Hotspot şifresini kontrol edin\n4. Bağlı cihaz limitini kontrol edin\n5. Telefonunuzu yeniden başlatın\n6. APN ayarlarını operatörünüzden kontrol edin"),

                // ===== ŞİFRE PROBLEMLERİ =====
                "password_start" => Ask("Hangi sistemde şifre sorunu yaşıyorsunuz?", new List<ChatOption>
                {
                    new() { Text = "🖥️ Windows Oturum Açma", Value = "password_windows" },
                    new() { Text = "📧 E-posta (Outlook)", Value = "password_email" },
                    new() { Text = "🌐 Web Uygulaması / Portal", Value = "password_web" },
                    new() { Text = "🗄️ VPN Bağlantısı", Value = "password_vpn" },
                    new() { Text = "📁 Dosya/Klasör Şifresi", Value = "password_file" }
                }),

                "password_windows" => Ask("Caps Lock tuşu açık olmadığından emin misiniz?", YesNo("password_caps")),
                "password_caps_yes" => Ask("Şifrenizi en son ne zaman değiştirdiniz?", new List<ChatOption>
                {
                    new() { Text = "📅 Son 1 hafta içinde", Value = "password_recent" },
                    new() { Text = "📅 1 aydan fazla oldu", Value = "password_old" },
                    new() { Text = "❓ Hatırlamıyorum", Value = "password_forgot" }
                }),
                "password_caps_no" => Solve("⌨️ Caps Lock'u kapatın ve tekrar deneyin!\n\nKlavyenizde Caps Lock ışığının söndüğünden emin olun. NumLock durumunu da kontrol edin.\n\n💡 Şifrenizi yazarken 'göster' simgesine tıklayarak doğru yazdığınızı teyit edin."),

                "password_recent" => Solve("🔑 Son değişiklik sonrası sorun:\n\n1. Yeni şifrenizi dikkatlice yazın (büyük/küçük harf, özel karakter)\n2. Eski şifrenizle deneyin - değişiklik uygulanmamış olabilir\n3. Domain ortamındaysanız: Ctrl+Alt+Del > Şifre Değiştir\n4. VPN bağlıyken şifre değiştirin (uzaktan çalışıyorsanız)\n\n📞 3 başarısız denemeden sonra hesabınız kilitlenebilir! IT'yi arayın."),
                "password_old" => Solve("⏰ Şifreniz süresi dolmuş olabilir!\n\n1. Şirket politikası genellikle 90 günde şifre değişikliği ister\n2. Ctrl+Alt+Del > Şifre Değiştir seçeneğini deneyin\n3. Eski şifrenizi girip yeni şifre belirleyin\n4. Yeni şifre gereksinimleri: min 8 karakter, büyük+küçük harf, rakam, özel karakter\n\n🔒 Hesap kilitliyse IT Destek: Dahili 1234"),
                "password_forgot" => Solve("🔐 Şifre sıfırlama adımları:\n\n1. **Self-Service Portal**: password.sirketiniz.com adresine gidin\n2. **Güvenlik soruları** ile kimliğinizi doğrulayın\n3. **Yeni şifre** belirleyin\n4. Portal yoksa IT Destek'i arayın: Dahili 1234\n\n📧 IT destek e-posta: destek@sirket.com\n📱 Acil durum: 0XXX XXX XX XX"),

                "password_email" => Solve("📧 E-posta şifre sorunu:\n\n1. **Outlook Web**: outlook.office.com adresinden giriş deneyin\n2. **Şifre sıfırlama**: 'Şifremi unuttum' bağlantısına tıklayın\n3. **Uygulama şifresi**: 2FA aktifse uygulama şifresi oluşturun\n4. **Profil güncelleme**: Outlook > Dosya > Hesap Ayarları > Şifre güncelle\n\n⚠️ Outlook sürekli şifre soruyorsa: Kimlik Bilgileri Yöneticisi'nden eski kayıtları silin."),
                "password_web" => Solve("🌐 Web uygulaması şifre sıfırlama:\n\n1. Giriş sayfasında 'Şifremi Unuttum' bağlantısını kullanın\n2. Kayıtlı e-posta adresinize sıfırlama linki gelecek\n3. Tarayıcı önbelleğini temizleyin (Ctrl+Shift+Del)\n4. Kayıtlı şifreleri kontrol edin: chrome://settings/passwords\n5. Farklı bir tarayıcıda deneyin\n\n🔑 Şirket portalı ise IT destek ile iletişime geçin."),
                "password_vpn" => Solve("🗄️ VPN şifre sorunu:\n\n1. VPN şifreniz domain şifrenizle aynı olabilir\n2. Şifrenizi yakın zamanda değiştirdiyseniz VPN'de de güncelleyin\n3. VPN istemcisinde kayıtlı şifreyi silin ve tekrar girin\n4. Token/2FA kullanıyorsanız zamanın senkron olduğunu kontrol edin\n\n📞 VPN erişim sorunu devam ederse: IT Ağ Ekibi Dahili 1235"),
                "password_file" => Solve("📁 Dosya/Klasör şifre kurtarma:\n\n1. **Office dosyaları**: Şifre kaldırma araçları mevcut (IT onayı gerekir)\n2. **ZIP/RAR**: Şifresiz kopyası olup olmadığını kontrol edin\n3. **BitLocker**: Kurtarma anahtarını Microsoft hesabınızdan bulun\n4. **EFS**: Sertifika yedeğinizi kontrol edin\n\n⚠️ Şifre kurtarma işlemleri IT güvenlik politikasına tabidir."),

                // ===== YAZILIM HATALARI =====
                "software_start" => Ask("Ne tür bir yazılım sorunu yaşıyorsunuz?", new List<ChatOption>
                {
                    new() { Text = "❌ Uygulama açılmıyor/çöküyor", Value = "software_crash" },
                    new() { Text = "🐌 Uygulama çok yavaş", Value = "software_slow" },
                    new() { Text = "⚠️ Hata mesajı alıyorum", Value = "software_error" },
                    new() { Text = "🔄 Güncelleme sorunu", Value = "software_update" },
                    new() { Text = "📦 Yeni yazılım kurulumu", Value = "software_install" }
                }),

                "software_crash" => Ask("Hangi uygulama sorun çıkarıyor?", new List<ChatOption>
                {
                    new() { Text = "📊 Microsoft Office (Word, Excel, PowerPoint)", Value = "software_office" },
                    new() { Text = "📧 Outlook / E-posta", Value = "software_outlook" },
                    new() { Text = "🌐 Web Tarayıcı", Value = "software_browser" },
                    new() { Text = "🔧 Diğer Uygulama", Value = "software_other" }
                }),

                "software_office" => Solve("📊 Office uygulaması çözümleri:\n\n1. **Güvenli Mod**: Win+R > `winword /safe` (veya excel, powerpnt)\n2. **Onarım**: Denetim Masası > Programlar > Office > Değiştir > Hızlı Onarım\n3. **Eklentileri devre dışı bırakın**: Dosya > Seçenekler > Eklentiler\n4. **Profil onarımı**: `%appdata%\\Microsoft` klasörünü yeniden adlandırın\n5. **Çevrimiçi onarım**: Hızlı onarım işe yaramazsa çevrimiçi onarım yapın\n\n💾 Önemli: Onarım öncesi belgelerinizi yedekleyin!"),
                "software_outlook" => Solve("📧 Outlook sorun giderme:\n\n1. **Güvenli Mod**: Win+R > `outlook /safe`\n2. **Profil onarımı**: Denetim Masası > Mail > Profiller > Onar\n3. **OST dosyasını yeniden oluşturun**:\n   `%localappdata%\\Microsoft\\Outlook` klasöründeki .ost dosyasını silin\n4. **Eklentiler**: COM eklentilerini devre dışı bırakın\n5. **Yeni profil**: Mail > Profiller > Ekle ile yeni profil oluşturun"),
                "software_browser" => Solve("🌐 Tarayıcı sorun giderme:\n\n1. **Önbellek temizle**: Ctrl+Shift+Del\n2. **Uzantıları devre dışı bırakın**: Gizli modda test edin\n3. **Tarayıcıyı sıfırlayın**: Ayarlar > Sıfırla\n4. **Donanım hızlandırmayı kapatın**: Ayarlar'da arayın\n5. **Farklı tarayıcı**: Sorunun siteye mi tarayıcıya mı ait olduğunu tespit edin\n\n🔄 Son çare: Tarayıcıyı kaldırıp tekrar yükleyin"),
                "software_other" => AskInput("Sorun yaşadığınız uygulamanın adını ve gördüğünüz hatayı yazın:", "software_other_detail"),

                "software_other_detail" => ProcessSoftwareDetail(session),

                "software_slow" => Solve("🐌 Yavaş uygulama çözümleri:\n\n1. **Görev Yöneticisi**: Ctrl+Shift+Esc ile kaynak kullanımını kontrol edin\n2. **Gereksiz uygulamaları kapatın**: Arka planda çalışan programları sonlandırın\n3. **Disk temizliği**: Win+R > `cleanmgr` > Temizle\n4. **Başlangıç programları**: Görev Yöneticisi > Başlangıç > Gereksizleri devre dışı bırakın\n5. **RAM kontrolü**: 80%+ kullanım varsa bellek yetersiz olabilir\n6. **SSD kontrol**: Disk sağlığını CrystalDiskInfo ile kontrol edin\n\n⚡ Bilgisayarınız 4GB RAM altındaysa yükseltme öneririm."),
                "software_error" => AskInput("Aldığınız hata mesajını buraya yazın (ekran görüntüsü alamıyorsanız hatayı kelimesi kelimesine yazın):", "software_error_msg"),
                "software_error_msg" => ProcessErrorMessage(session),

                "software_update" => Solve("🔄 Güncelleme sorun giderme:\n\n1. **Windows Update**: Ayarlar > Güncelleme > Sorun Giderici çalıştırın\n2. **Update servisi**: services.msc > Windows Update > Yeniden Başlat\n3. **Disk alanı**: En az 20GB boş alan olmalı\n4. **SoftwareDistribution**: Klasörü temizleyin:\n   ```\n   net stop wuauserv\n   ren C:\\Windows\\SoftwareDistribution SoftwareDistribution.old\n   net start wuauserv\n   ```\n5. **Manuel güncelleme**: Microsoft Update Catalog'dan indirin"),
                "software_install" => Solve("📦 Yazılım kurulum rehberi:\n\n1. **Yönetici hakları**: Kurulum dosyasına sağ tık > Yönetici olarak çalıştır\n2. **Antivirüs**: Geçici olarak devre dışı bırakın (kurulum sonrası açın)\n3. **Uyumluluk**: Program uyumluluk sorun gidericisini çalıştırın\n4. **Bağımlılıklar**: .NET Framework, Visual C++ Redistributable güncel mi kontrol edin\n5. **Disk alanı**: Yeterli boş alan olduğundan emin olun\n\n🏢 Şirket bilgisayarıysa Software Center / SCCM üzerinden yükleyin."),

                // ===== DONANIM PROBLEMLERİ =====
                "hardware_start" => Ask("Hangi donanımda sorun yaşıyorsunuz?", new List<ChatOption>
                {
                    new() { Text = "💻 Bilgisayar açılmıyor", Value = "hardware_noboot" },
                    new() { Text = "🖥️ Ekran/Monitör sorunu", Value = "hardware_display" },
                    new() { Text = "⌨️ Klavye/Mouse çalışmıyor", Value = "hardware_input" },
                    new() { Text = "🔊 Ses sorunu", Value = "hardware_audio" },
                    new() { Text = "🔋 Batarya/Şarj sorunu", Value = "hardware_battery" },
                    new() { Text = "💾 Disk/Depolama sorunu", Value = "hardware_disk" }
                }),

                "hardware_noboot" => Ask("Güç düğmesine bastığınızda herhangi bir ışık yanıyor mu veya fan sesi geliyor mu?", YesNo("hardware_power")),
                "hardware_power_yes" => Ask("Ekranda herhangi bir şey görünüyor mu (logo, hata mesajı, mavi ekran)?", new List<ChatOption>
                {
                    new() { Text = "🔵 Mavi ekran (BSOD)", Value = "hardware_bsod" },
                    new() { Text = "⬛ Ekran tamamen siyah", Value = "hardware_black" },
                    new() { Text = "🔄 Logo görünüp kapanıyor", Value = "hardware_loop" },
                    new() { Text = "⚙️ BIOS/UEFI ekranı", Value = "hardware_bios" }
                }),
                "hardware_power_no" => Solve("⚡ Güç sorunu çözümleri:\n\n1. **Güç kablosu**: Kabloyu çıkarıp tekrar takın, farklı priz deneyin\n2. **Laptop**: Şarj adaptörünü takın, bataryayı çıkarıp takın (mümkünse)\n3. **Hard reset**: Güç düğmesine 15 saniye basılı tutun, tüm kabloları çıkarın, 30 sn bekleyin\n4. **RAM**: RAM modüllerini çıkarıp tekrar takın\n5. **PSU testi**: Masaüstü ise güç kaynağını test ettirin\n\n⚠️ Bunlar işe yaramazsa anakart veya güç kaynağı arızası olabilir. Garanti durumunu kontrol edin."),

                "hardware_bsod" => Solve("🔵 Mavi Ekran (BSOD) çözümleri:\n\n1. **Hata kodunu not alın** (örn: IRQL_NOT_LESS_OR_EQUAL)\n2. **Güvenli Mod**: Başlangıçta F8 > Güvenli Mod\n3. **Son yüklenen driver'ı kaldırın**\n4. **RAM testi**: Windows Bellek Tanılama aracını çalıştırın\n5. **SFC taraması**: `sfc /scannow` komutunu çalıştırın\n6. **DISM**: `DISM /Online /Cleanup-Image /RestoreHealth`\n\n📋 Hata sık tekrarlanıyorsa disk veya RAM arızası olabilir."),
                "hardware_black" => Solve("⬛ Siyah ekran çözümleri:\n\n1. **Monitör bağlantısı**: Kabloyu kontrol edin (HDMI/VGA/DP)\n2. **Harici monitör**: Laptop ise harici monitöre bağlayın\n3. **Parlaklık**: Parlaklık tuşlarını deneyin\n4. **GPU sıfırlama**: Win+Ctrl+Shift+B tuşlarına basın\n5. **Güvenli Mod**: Bilgisayarı 3 kez zorla kapatın > Otomatik Onarım\n\n🖥️ Harici monitörde görüntü varsa ekran paneli arızalı olabilir."),
                "hardware_loop" => Solve("🔄 Önyükleme döngüsü çözümleri:\n\n1. **Otomatik onarım**: 3 kez zorla kapatın, onarım ekranı gelecek\n2. **Güvenli Mod**: Gelişmiş Seçenekler > Güvenli Mod\n3. **Sistem geri yükleme**: Gelişmiş Seçenekler > Sistem Geri Yükleme\n4. **Başlangıç onarımı**: Gelişmiş Seçenekler > Başlangıç Onarımı\n5. **Son güncellemeyi kaldırın**: Gelişmiş Seçenekler > Güncellemeleri Kaldır"),
                "hardware_bios" => Solve("⚙️ BIOS'ta takılıyorsa:\n\n1. **Boot sırası**: BIOS'ta boot sırasını kontrol edin (HDD/SSD ilk olmalı)\n2. **Disk algılama**: BIOS'ta disk görünüyor mu kontrol edin\n3. **BIOS ayarları**: 'Load Optimized Defaults' seçin\n4. **CMOS pil**: Pili çıkarıp 5 dk bekleyip tekrar takın\n5. **Secure Boot**: UEFI ayarlarında Secure Boot'u kontrol edin"),

                "hardware_display" => Solve("🖥️ Ekran/Monitör sorun giderme:\n\n1. **Kablo kontrolü**: Video kablosunu (HDMI/DP/VGA) çıkarıp tekrar takın\n2. **Farklı kablo**: Başka bir kablo deneyin\n3. **Çözünürlük**: Sağ tık > Ekran Ayarları > Önerilen çözünürlük\n4. **Driver**: Aygıt Yöneticisi > Ekran Bağdaştırıcıları > Driver Güncelle\n5. **Çoklu monitör**: Win+P ile projeksiyon modunu değiştirin\n6. **Titreme**: Yenileme hızını kontrol edin (60Hz önerilir)\n\n🔌 Monitör hiç açılmıyorsa güç kablosunu ve güç düğmesini kontrol edin."),
                "hardware_input" => Solve("⌨️ Klavye/Mouse sorun giderme:\n\n1. **USB**: Farklı USB porta takın\n2. **Bluetooth**: Pil seviyesini kontrol edin, yeniden eşleştirin\n3. **Driver**: Aygıt Yöneticisi > Klavye/Mouse > Kaldır > Bilgisayarı yeniden başlat\n4. **Filtre tuşları**: Ayarlar > Erişilebilirlik > Klavye > Filtre Tuşlarını kapatın\n5. **Temizlik**: Klavye altındaki kiri temizleyin\n6. **Test**: Farklı bir klavye/mouse deneyin\n\n🖱️ Touchpad çalışmıyorsa: Fn+F6/F7 tuşlarını deneyin."),
                "hardware_audio" => Solve("🔊 Ses sorunu çözümleri:\n\n1. **Ses seviyesi**: Görev çubuğundaki hoparlör simgesini kontrol edin\n2. **Çıkış cihazı**: Sağ tık > Ses Ayarları > Doğru cihaz seçili mi?\n3. **Driver**: Aygıt Yöneticisi > Ses > Driver Güncelle\n4. **Sorun giderici**: Hoparlör simgesi > Ses sorunlarını gider\n5. **Ses servisi**: services.msc > Windows Audio > Yeniden Başlat\n6. **Kulaklık**: Kulaklık takıyorsanız çıkarıp hoparlörden test edin\n\n🎧 Bluetooth kulaklıkta ses yoksa: Kulaklığı kaldırıp yeniden eşleştirin."),
                "hardware_battery" => Solve("🔋 Batarya/Şarj sorun giderme:\n\n1. **Adaptör**: Farklı bir priz deneyin, adaptör ışığını kontrol edin\n2. **Pil raporu**: cmd > `powercfg /batteryreport` ile pil sağlığını kontrol edin\n3. **Güç planı**: Ayarlar > Güç > Dengeli mod seçin\n4. **Pil kalibrasyonu**: %100 şarj edip, tamamen bitirin, tekrar şarj edin\n5. **Driver**: Aygıt Yöneticisi > Piller > Microsoft ACPI driver'ı kaldırıp yeniden başlatın\n\n⚠️ Pil sağlığı %40 altındaysa pil değişimi gerekebilir."),
                "hardware_disk" => Solve("💾 Disk/Depolama sorun giderme:\n\n1. **Disk alanı kontrol**: Bu Bilgisayar'da boş alanı kontrol edin\n2. **Disk temizliği**: Win+R > `cleanmgr`\n3. **CHKDSK**: cmd > `chkdsk C: /f /r` (yeniden başlatma gerekir)\n4. **SMART durumu**: CrystalDiskInfo ile disk sağlığını kontrol edin\n5. **Disk birleştirme**: SSD ise yapMAYIN, HDD ise Birleştir > Optimize et\n6. **Büyük dosyalar**: WinDirStat ile büyük dosyaları bulun\n\n🚨 Disk'ten tıkırtı sesi geliyorsa verilerinizi HEMEN yedekleyin!"),

                _ => new List<ChatMessage>
                {
                    new ChatMessage
                    {
                        Text = "Bir sorunla karşılaştım. Ana menüye dönmek ister misiniz?",
                        IsBot = true,
                        Options = new List<ChatOption>
                        {
                            new() { Text = "🏠 Ana Menüye Dön", Value = "reset" }
                        }
                    }
                }
            };
        }

        private static string GetNextNode(string currentNode, string response, ChatSession session)
        {
            if (response == "reset") return "root";

            // For yes/no style, append response
            if (response == "yes" || response == "no")
            {
                return currentNode + "_" + response;
            }

            // For input fields, store the input and go to processing node
            if (currentNode.EndsWith("_input"))
            {
                string baseNode = currentNode.Replace("_input", "");
                return baseNode;
            }

            // Direct option value
            return response;
        }

        private static List<ChatOption> YesNo(string baseNodeId)
        {
            return new List<ChatOption>
            {
                new() { Text = "✅ Evet", Value = baseNodeId + "_yes" },
                new() { Text = "❌ Hayır", Value = baseNodeId + "_no" }
            };
        }

        private static List<ChatMessage> Ask(string question, List<ChatOption> options)
        {
            return new List<ChatMessage>
            {
                new ChatMessage { Text = question, IsBot = true, Options = options }
            };
        }

        private static List<ChatMessage> AskInput(string question, string inputNodeId)
        {
            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = question,
                    IsBot = true,
                    IsInput = true,
                    InputPlaceholder = "Cevabınızı buraya yazın...",
                    InputType = inputNodeId
                }
            };
        }

        private static List<ChatMessage> Solve(string solution)
        {
            return new List<ChatMessage>
            {
                new ChatMessage { Text = solution, IsBot = true },
                new ChatMessage
                {
                    Text = "Bu çözüm sorununuzu giderdi mi?",
                    IsBot = true,
                    Options = new List<ChatOption>
                    {
                        new() { Text = "✅ Evet, sorun çözüldü!", Value = "solved_yes" },
                        new() { Text = "❌ Hayır, hâlâ sorun var", Value = "solved_no" },
                        new() { Text = "🏠 Ana Menüye Dön", Value = "reset" }
                    }
                }
            };
        }

        private static List<ChatMessage> ProcessPrinterModel(ChatSession session)
        {
            string model = session.UserInputs.GetValueOrDefault("printer_model_input", "bilinmeyen model").ToLower();
            string driverUrl = "";
            string driverInfo = "";

            if (model.Contains("hp"))
            {
                driverUrl = "https://support.hp.com/tr-tr/drivers/printers";
                driverInfo = "HP";
            }
            else if (model.Contains("canon"))
            {
                driverUrl = "https://www.canon.com.tr/support/consumer_products/products/printers/";
                driverInfo = "Canon";
            }
            else if (model.Contains("epson"))
            {
                driverUrl = "https://www.epson.com.tr/destek";
                driverInfo = "Epson";
            }
            else if (model.Contains("brother"))
            {
                driverUrl = "https://support.brother.com/g/b/productsearch.aspx?c=tr&lang=tr";
                driverInfo = "Brother";
            }
            else if (model.Contains("samsung"))
            {
                driverUrl = "https://www.samsung.com/tr/support/";
                driverInfo = "Samsung";
            }
            else if (model.Contains("xerox"))
            {
                driverUrl = "https://www.xerox.com/tr-tr/destek/drivers";
                driverInfo = "Xerox";
            }
            else if (model.Contains("lexmark"))
            {
                driverUrl = "https://www.lexmark.com/en_us/support/download-search.html";
                driverInfo = "Lexmark";
            }
            else
            {
                driverUrl = "https://www.google.com/search?q=" + Uri.EscapeDataString(model + " driver download");
                driverInfo = "Yazıcı";
            }

            return new List<ChatMessage>
            {
                new ChatMessage
                {
                    Text = $"🖨️ **{model.ToUpper()}** için çözüm adımları:\n\n" +
                           $"1. **Driver İndirin**: [{driverInfo} Driver Sayfası]({driverUrl})\n" +
                           $"2. Modelinizi arama kutusuna yazın\n" +
                           $"3. İşletim sisteminize uygun driver'ı indirin (Windows 10/11)\n" +
                           $"4. İndirilen dosyayı **yönetici olarak** çalıştırın\n" +
                           $"5. Kurulum tamamlandıktan sonra bilgisayarı **yeniden başlatın**\n\n" +
                           $"💡 Mevcut driver'ı önce kaldırmanız önerilir:\n" +
                           $"Denetim Masası > Programlar > {driverInfo} driver'ı kaldır",
                    IsBot = true
                },
                new ChatMessage
                {
                    Text = "Driver'ı indirip kurdunuz mu?",
                    IsBot = true,
                    Options = YesNo("printer_driver_done")
                }
            };
        }

        private static List<ChatMessage> ProcessSoftwareDetail(ChatSession session)
        {
            string detail = session.UserInputs.GetValueOrDefault("software_other_detail_input", "").ToLower();

            string solution = "🔧 Genel yazılım sorun giderme adımları:\n\n";

            if (detail.Contains("java") || detail.Contains("jre") || detail.Contains("jdk"))
            {
                solution = "☕ Java ile ilgili sorun:\n\n1. Java'yı güncelleyin: java.com/tr/download\n2. Eski Java sürümlerini kaldırın\n3. JAVA_HOME ortam değişkenini kontrol edin\n4. Path'e Java'yı ekleyin\n5. Uygulamayı cmd'den `java -jar uygulama.jar` ile çalıştırın\n";
            }
            else if (detail.Contains("python") || detail.Contains("pip"))
            {
                solution = "🐍 Python sorunu:\n\n1. Python sürümünü kontrol edin: `python --version`\n2. pip güncelleyin: `python -m pip install --upgrade pip`\n3. Sanal ortam kullanın: `python -m venv myenv`\n4. PATH'te Python olduğunu kontrol edin\n5. Bağımlılıkları yeniden yükleyin: `pip install -r requirements.txt`\n";
            }
            else if (detail.Contains("teams") || detail.Contains("zoom") || detail.Contains("meet"))
            {
                solution = "📹 Video konferans sorunu:\n\n1. Uygulamayı tamamen kapatıp tekrar açın\n2. Kamera ve mikrofon izinlerini kontrol edin\n3. Web versiyonunu deneyin\n4. Önbelleği temizleyin: `%appdata%\\Microsoft\\Teams\\Cache`\n5. Uygulamayı yeniden yükleyin\n";
            }
            else
            {
                solution += "1. Uygulamayı tamamen kapatıp tekrar açın\n" +
                           "2. Bilgisayarı yeniden başlatın\n" +
                           "3. Uygulamayı yönetici olarak çalıştırın\n" +
                           "4. Uygulamayı güncelleyin veya yeniden yükleyin\n" +
                           "5. Windows Event Viewer'dan hata loglarını kontrol edin\n" +
                           "6. Antivirüs yazılımının uygulamayı engellemediğinden emin olun\n";
            }

            return Solve(solution);
        }

        private static List<ChatMessage> ProcessErrorMessage(ChatSession session)
        {
            string error = session.UserInputs.GetValueOrDefault("software_error_msg_input", "").ToLower();

            string solution;

            if (error.Contains("dll") || error.Contains("missing") || error.Contains("eksik"))
            {
                solution = "📦 Eksik DLL / Dosya hatası:\n\n1. **Visual C++ Redistributable** paketlerini yükleyin (2015-2022)\n2. **.NET Framework**'ü güncelleyin\n3. **DirectX**'i güncelleyin\n4. `sfc /scannow` komutunu çalıştırın\n5. Uygulamayı yeniden yükleyin\n\n🔗 Visual C++: https://aka.ms/vs/17/release/vc_redist.x64.exe";
            }
            else if (error.Contains("access denied") || error.Contains("erişim") || error.Contains("izin"))
            {
                solution = "🔒 Erişim/İzin hatası:\n\n1. Uygulamayı **yönetici olarak** çalıştırın\n2. Dosya/klasör izinlerini kontrol edin (sağ tık > Özellikler > Güvenlik)\n3. **UAC** seviyesini geçici olarak düşürün\n4. Klasör sahipliğini alın: Güvenlik > Gelişmiş > Sahipliği Değiştir";
            }
            else if (error.Contains("memory") || error.Contains("bellek") || error.Contains("ram"))
            {
                solution = "💾 Bellek hatası:\n\n1. Gereksiz uygulamaları kapatın\n2. Sanal belleği artırın:\n   Sistem > Gelişmiş > Performans > Sanal Bellek\n3. Windows Bellek Tanılama aracını çalıştırın\n4. RAM modüllerini kontrol edin\n5. 64-bit uygulama sürümünü kullanın";
            }
            else if (error.Contains("timeout") || error.Contains("zaman aşımı") || error.Contains("bağlantı"))
            {
                solution = "⏱️ Zaman aşımı / Bağlantı hatası:\n\n1. İnternet bağlantınızı kontrol edin\n2. Firewall/Antivirüs'ün engellemediğinden emin olun\n3. Proxy ayarlarını kontrol edin\n4. DNS önbelleğini temizleyin: `ipconfig /flushdns`\n5. Uygulamanın sunucularının çalışır durumda olduğunu kontrol edin";
            }
            else
            {
                solution = $"🔍 Hata analizi:\n\nBildirdiğiniz hata: \"{error}\"\n\n1. Hatayı Google'da aratın - genellikle çözüm bulunur\n2. Uygulama loglarını kontrol edin (Event Viewer)\n3. Uygulamayı yeniden başlatın\n4. Son güncellemeyi kaldırıp deneyin\n5. Uygulamayı uyumluluk modunda çalıştırın\n\n📞 Sorununuz çözülmediyse IT Destek: Dahili 1234";
            }

            return Solve(solution);
        }
    }
}
