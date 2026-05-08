# BT Destek Chatbot Proje Akis Diyagrami

Bu sema, kullanicinin ister kategori secerek ister sorununu kendi cumleleriyle yazarak destek alabilmesini gosterir.

```mermaid
flowchart TD
    A[Baslangic: Kullanici chatbot ekranini acar] --> B[Chatbot karsilama mesaji gosterir]
    B --> C{Kullanici nasil devam eder?}

    C -->|Kategori secer| D[Kategori belirlenir]
    C -->|Sorununu yazar| E[Serbest metin analiz edilir]

    D --> F[Kategoriye gore ilk tani sorusu sorulur]
    F --> G[Kullanici yanit verir]
    G --> H[Kural tabanli sorun giderme adimi secilir]

    E --> I{Klasik sorun tanindi mi?}
    I -->|Evet| H
    I -->|Hayir / karmasik sorun| J{AI modu aktif mi?}
    J -->|Evet| K[AI destekli sade BT onerisi uretilir]
    J -->|Hayir| L[Ek bilgi veya kategori sorulur]
    L --> D
    K --> M[Cozum adimlari gosterilir]

    H --> M
    M --> N{Cozum ise yaradi mi?}

    N -->|Evet| O[Konusma basariyla kapanir]
    N -->|Hayir, devam edelim| P[Alternatif sorun giderme adimi onerilir]
    P --> Q{Deneme sayisi yeterli mi?}
    Q -->|Hayir| M
    Q -->|Evet| R[Destek talebi onerilir]

    R --> S{Kullanici ticket olusturur mu?}
    S -->|Evet| T[Ticket JSON dosyasina kaydedilir]
    S -->|Hayir| B

    T --> U[Admin panelinde ticket listelenir]
    U --> V[BT yetkilisi durumu gunceller: Acik / Islemde / Cozuldu]
```

## Kisa Aciklama

1. Kullanici chatbot ekranini acar.
2. Chatbot iki yol sunar:
   - Hazir kategorilerden secim yapmak.
   - Sorunu kendi cumleleriyle yazmak.
3. Kategori secilirse chatbot ilgili alana gore tani sorulari sorar.
4. Serbest metin yazilirsa sistem once klasik sorunlari arar.
5. Klasik sorun bulunursa chatbot hemen cozum adimi verir.
6. Karmasik veya tanimsiz sorunlarda AI modu aktifse AI destekli sade oneriler uretilir.
7. Kullanici cozumun ise yarayip yaramadigini belirtir.
8. Sorun devam ederse chatbot hemen ticket acmaz, alternatif adimlar dener.
9. Birden fazla denemeden sonra sorun cozulmezse destek talebi olusturulur.
10. Ticket, admin panelinde gorulur ve durumu BT yetkilisi tarafindan guncellenir.

## Projedeki Ana Bilesenler

- **Chat arayuzu:** Kullanici kategori secer veya sorununu yazar.
- **SmartAnalyzerService:** Serbest metni analiz eder, kategori ve alt sorunu bulur.
- **TroubleshootingEngine:** Kural tabanli sorun giderme adimlarini yonetir.
- **AI Assistant Service:** API anahtari varsa karmasik sorunlarda destekleyici yanit uretir.
- **TicketService:** Cozulmeyen sorunlari JSON dosyasina ticket olarak kaydeder.
- **Admin Panel:** Ticket listesini, metrikleri ve durum guncellemelerini gosterir.
