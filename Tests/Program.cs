using chatbot_proje.Models;
using chatbot_proje.Services;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http;
using System.Text;

var tests = new (string Name, Action Test)[]
{
    ("FileTicketService creates and reloads ticket records", TestFileTicketService),
    ("LanguageService returns Turkish and English labels", TestLanguageService),
    ("NullAiAssistantService reports disabled and returns no response", TestAiFallback),
    ("Troubleshooting does not push ticket on first failed solution", TestNoTicketOnFirstFailedSolution),
    ("Troubleshooting recognizes Turkish printer paper jam as a direct solution", TestPrinterPaperJamDirectSolution),
    ("Troubleshooting explains common causes before practical steps", TestCommonCauseGuidance),
    ("Troubleshooting escalates only after multiple attempts", TestTicketAfterMultipleFailedAttempts),
    ("Troubleshooting keeps end-user steps corporate-safe", TestCorporateSafeTroubleshootingSteps),
    ("TicketDashboardService calculates admin metrics", TestTicketDashboardMetrics),
    ("OpenAiAssistantService calls Responses API and parses output text", TestOpenAiAssistantService),
    ("GeminiAssistantService calls generateContent and parses candidate text", TestGeminiAssistantService),
    ("Complex free-text issue uses AI insight before category flow", TestComplexIssueUsesAiInsight),
    ("AdminAuthService validates configured credentials", TestAdminAuthService),
    ("FileTicketService updates ticket status", TestTicketStatusUpdate),
    ("UI styles use light SaaS theme tokens", TestLightSaasThemeTokens),
};

var failures = new List<string>();

foreach (var (name, test) in tests)
{
    try
    {
        test();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception ex)
    {
        failures.Add($"{name}: {ex.Message}");
        Console.WriteLine($"FAIL {name}: {ex.Message}");
    }
}

if (failures.Count > 0)
{
    Console.WriteLine();
    Console.WriteLine($"{failures.Count} test(s) failed.");
    Environment.Exit(1);
}

static void TestFileTicketService()
{
    var tempRoot = Path.Combine(Path.GetTempPath(), "chatbot-ticket-tests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tempRoot);

    var service = new FileTicketService(tempRoot);
    var ticket = service.Create(new TicketCreateRequest
    {
        Language = "tr",
        Category = "internet",
        Severity = "high",
        UserDescription = "VPN bağlantısı kopuyor",
        TriedSteps = new List<string> { "Ağ sıfırlama", "DNS temizleme" }
    });

    Assert(ticket.Id.StartsWith("IT-"), "Ticket id should use IT- prefix.");
    Assert(ticket.Status == "open", "Ticket should start as open.");
    Assert(ticket.CreatedAtUtc.Kind == DateTimeKind.Utc, "CreatedAtUtc should be UTC.");
    Assert(File.Exists(Path.Combine(tempRoot, "tickets.json")), "tickets.json should be created.");

    var reloaded = service.List();
    Assert(reloaded.Count == 1, "One ticket should be persisted.");
    Assert(reloaded[0].UserDescription == "VPN bağlantısı kopuyor", "Ticket description should round-trip.");
}

static void TestLanguageService()
{
    var language = new LanguageService();

    Assert(language.Normalize("en-US") == "en", "en-US should normalize to en.");
    Assert(language.Normalize("de") == "tr", "Unsupported languages should fall back to tr.");
    Assert(language.Get("tr", "app.title") == "BT Destek Chatbot", "Turkish title should be available.");
    Assert(language.Get("en", "app.title") == "IT Support Chatbot", "English title should be available.");
}

static void TestAiFallback()
{
    IAiAssistantService service = new NullAiAssistantService();

    Assert(!service.IsEnabled, "Null AI service should be disabled.");
    var response = service.TryAnalyzeAsync("Outlook açılmıyor", "tr", CancellationToken.None).GetAwaiter().GetResult();
    Assert(response is null, "Disabled AI service should not return an analysis.");
}

static void TestNoTicketOnFirstFailedSolution()
{
    var session = new ChatSession { Language = "tr" };
    var solutionMessages = SmartAnalyzerService.AnalyzeUserMessage("VPN keeps disconnecting", session);
    var followUpOptions = solutionMessages.SelectMany(message => message.Options ?? new List<ChatOption>()).ToList();

    Assert(followUpOptions.Any(option => option.Value == "solved_no"), "Solution should let the user continue troubleshooting.");
    Assert(!followUpOptions.Any(option => option.Value == "create_ticket"), "First solution should not immediately offer ticket creation.");
    Assert(!followUpOptions.Any(option => option.Text.Contains("ticket", StringComparison.OrdinalIgnoreCase)), "First failed option text should avoid ticket wording.");

    var retryMessages = SmartAnalyzerService.GetAlternativeSolution(session);
    var retryOptions = retryMessages.SelectMany(message => message.Options ?? new List<ChatOption>()).ToList();

    Assert(retryMessages.Any(message => message.MessageType == "solution"), "First failed attempt should return another solution.");
    Assert(!retryOptions.Any(option => option.Value == "create_ticket"), "First failed attempt should not create a ticket yet.");
    Assert(retryOptions.Any(option => option.Value == "solved_no"), "First failed attempt should keep troubleshooting available.");
}

static void TestPrinterPaperJamDirectSolution()
{
    var session = new ChatSession { Language = "tr" };
    var messages = SmartAnalyzerService.AnalyzeUserMessage("yazıcıda kağıt sıkıştı hatası veriyor", session);
    var firstSolution = messages.FirstOrDefault(message => message.MessageType == "solution");
    var options = messages.SelectMany(message => message.Options ?? new List<ChatOption>()).ToList();

    Assert(session.SelectedCategory == "printer", "Paper jam should be classified as printer issue.");
    Assert(firstSolution is not null, "Paper jam should return a direct troubleshooting solution.");
    Assert(firstSolution!.Text.Contains("Kağıt sıkışması", StringComparison.OrdinalIgnoreCase), "Solution should be specific to paper jam.");
    Assert(options.Any(option => option.Value == "solved_no"), "Solution should continue troubleshooting instead of jumping to ticket.");
    Assert(!options.Any(option => option.Value == "create_ticket"), "Classic paper jam should not immediately create a ticket.");

    var messagesWithAi = SmartAnalyzerService.AnalyzeUserMessage(
        "yazıcıda kağıt sıkıştı hatası veriyor",
        new ChatSession { Language = "tr" },
        "AI: Yazıcıyı kontrol edin.");
    Assert(messagesWithAi[0].MessageType == "solution", "Known classic issues should prioritize rule-based fix over AI status.");
}

static void TestCommonCauseGuidance()
{
    var printerSession = new ChatSession
    {
        Language = "en",
        CurrentNodeId = "printer_start",
        SelectedCategory = "printer"
    };
    var printerText = TroubleshootingEngine.ProcessResponse("printer_queue", printerSession)
        .First(message => message.MessageType == "solution")
        .Text;

    Assert(printerText.Contains("Likely causes", StringComparison.OrdinalIgnoreCase), "Printer guidance should explain likely causes.");
    Assert(printerText.Contains("stuck job", StringComparison.OrdinalIgnoreCase), "Printer guidance should mention stuck print jobs.");
    Assert(printerText.Contains("offline", StringComparison.OrdinalIgnoreCase), "Printer guidance should mention offline printers.");
    Assert(printerText.Contains("connection", StringComparison.OrdinalIgnoreCase), "Printer guidance should mention connection problems.");

    var wifiSession = new ChatSession
    {
        Language = "en",
        CurrentNodeId = "internet_start",
        SelectedCategory = "internet"
    };
    var wifiText = TroubleshootingEngine.ProcessResponse("internet_wifi", wifiSession)
        .First(message => message.MessageType == "solution")
        .Text;

    Assert(wifiText.Contains("Likely causes", StringComparison.OrdinalIgnoreCase), "Wi-Fi guidance should explain likely causes.");
    Assert(wifiText.Contains("signal", StringComparison.OrdinalIgnoreCase), "Wi-Fi guidance should mention signal or range.");
    Assert(wifiText.Contains("portal", StringComparison.OrdinalIgnoreCase), "Wi-Fi guidance should guide the user to test a company portal.");

    var outlookSession = new ChatSession
    {
        Language = "en",
        CurrentNodeId = "software_start",
        SelectedCategory = "software"
    };
    var outlookText = TroubleshootingEngine.ProcessResponse("software_outlook", outlookSession)
        .First(message => message.MessageType == "solution")
        .Text;

    Assert(outlookText.Contains("Likely causes", StringComparison.OrdinalIgnoreCase), "Outlook guidance should explain likely causes.");
    Assert(outlookText.Contains("Outlook Web", StringComparison.OrdinalIgnoreCase), "Outlook guidance should include a safe web-mail comparison.");
    Assert(outlookText.Contains("profile", StringComparison.OrdinalIgnoreCase), "Outlook guidance should explain profile-related causes.");

    var naturalPrinterMessages = SmartAnalyzerService.AnalyzeUserMessage("yazici cikti vermiyor", new ChatSession { Language = "tr" });
    var naturalPrinterText = naturalPrinterMessages.FirstOrDefault(message => message.MessageType == "solution")?.Text ?? "";

    Assert(!string.IsNullOrWhiteSpace(naturalPrinterText), "Common free-text printer wording should produce a practical solution.");
    Assert(naturalPrinterText.Contains("Muhtemel nedenler", StringComparison.OrdinalIgnoreCase), "Turkish printer solution should explain likely causes.");
}

static void TestTicketAfterMultipleFailedAttempts()
{
    var session = new ChatSession
    {
        Language = "tr",
        SelectedCategory = "internet",
        LastSolutionCategory = "internet",
        LastIssueSummary = "VPN keeps disconnecting"
    };

    SmartAnalyzerService.GetAlternativeSolution(session);
    SmartAnalyzerService.GetAlternativeSolution(session);
    var escalationMessages = SmartAnalyzerService.GetAlternativeSolution(session);
    var options = escalationMessages.SelectMany(message => message.Options ?? new List<ChatOption>()).ToList();

    Assert(escalationMessages.Any(message => message.MessageType == "ticket"), "Third failed attempt should escalate to ticket guidance.");
    Assert(options.Any(option => option.Value == "create_ticket"), "Escalation should offer ticket creation after multiple attempts.");
}

static void TestCorporateSafeTroubleshootingSteps()
{
    var unsafeTerms = new[]
    {
        "services.msc",
        "System32",
        "Print Spooler",
        "Device Manager",
        "Command Prompt",
        "PowerShell",
        "ipconfig",
        "sfc /scannow",
        "administrator",
        "Event Viewer",
        "registry",
        "outlook /safe"
    };

    var directScenarios = new[]
    {
        ("printer", "printer_queue"),
        ("printer", "printer_conn_usb"),
        ("internet", "internet_eth"),
        ("software", "software_outlook"),
        ("software", "software_office"),
        ("hardware", "hardware_display"),
        ("hardware", "hardware_input")
    };

    foreach (var language in new[] { "en", "tr" })
    {
        foreach (var (category, response) in directScenarios)
        {
            var session = new ChatSession
            {
                Language = language,
                CurrentNodeId = $"{category}_start",
                SelectedCategory = category
            };
            var messages = TroubleshootingEngine.ProcessResponse(response, session);
            AssertNoUnsafeTerms(messages, unsafeTerms, $"{language} {response}");
        }
    }

    foreach (var language in new[] { "en", "tr" })
    {
        var errorSession = new ChatSession { Language = language };
        AssertNoUnsafeTerms(
            TroubleshootingEngine.ProcessInputMessage("software_error_detail", "access denied dll error", errorSession),
            unsafeTerms,
            $"{language} software_error_detail");

        foreach (var category in new[] { "printer", "internet", "software" })
        {
            var session = new ChatSession
            {
                Language = language,
                SelectedCategory = category,
                LastSolutionCategory = category
            };

            AssertNoUnsafeTerms(SmartAnalyzerService.GetAlternativeSolution(session), unsafeTerms, $"{language} {category} second step");
            AssertNoUnsafeTerms(SmartAnalyzerService.GetAlternativeSolution(session), unsafeTerms, $"{language} {category} third step");
        }
    }
}

static void TestTicketDashboardMetrics()
{
    var tickets = new List<TicketRecord>
    {
        new()
        {
            Id = "IT-1",
            Category = "internet",
            Severity = "high",
            Status = "open",
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-20),
            UserDescription = "VPN kopuyor"
        },
        new()
        {
            Id = "IT-2",
            Category = "software",
            Severity = "medium",
            Status = "resolved",
            CreatedAtUtc = DateTime.UtcNow.AddHours(-2),
            UserDescription = "Outlook acilmiyor"
        },
        new()
        {
            Id = "IT-3",
            Category = "internet",
            Severity = "high",
            Status = "open",
            CreatedAtUtc = DateTime.UtcNow.AddHours(-1),
            UserDescription = "Portal acilmiyor"
        }
    };

    var dashboard = TicketDashboardService.Create(tickets);

    Assert(dashboard.TotalTickets == 3, "Dashboard should count all tickets.");
    Assert(dashboard.OpenTickets == 2, "Dashboard should count open tickets.");
    Assert(dashboard.HighPriorityTickets == 2, "Dashboard should count high priority tickets.");
    Assert(dashboard.ResolvedTickets == 1, "Dashboard should count resolved tickets.");
    Assert(dashboard.CategoryBreakdown["internet"] == 2, "Dashboard should group tickets by category.");
    Assert(dashboard.PriorityBreakdown["high"] == 2, "Dashboard should group tickets by priority.");
    Assert(dashboard.RecentTickets[0].Id == "IT-1", "Dashboard should show newest tickets first.");
}

static void TestOpenAiAssistantService()
{
    var handler = new FakeHttpMessageHandler("""{"output_text":"Modemi yeniden baslatmadan once VPN uygulamasini kapatip tekrar acin."}""");
    var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri("https://api.openai.com")
    };
    var configuration = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["OpenAI:ApiKey"] = "test-key",
            ["OpenAI:Model"] = "gpt-test"
        })
        .Build();

    var service = new OpenAiAssistantService(httpClient, configuration);
    var result = service.TryAnalyzeAsync("VPN hata kodu 809 veriyor", "tr", CancellationToken.None).GetAwaiter().GetResult();

    Assert(service.IsEnabled, "Service should be enabled when API key exists.");
    Assert(result == "Modemi yeniden baslatmadan once VPN uygulamasini kapatip tekrar acin.", "Service should parse output_text.");
    Assert(handler.LastRequest is not null, "Service should call the OpenAI API.");
    Assert(handler.LastRequest!.RequestUri!.AbsolutePath == "/v1/responses", "Service should call Responses API.");
    Assert(handler.LastRequest.Headers.Authorization?.Scheme == "Bearer", "Service should use bearer auth.");
    Assert(handler.LastRequestBody.Contains("\"model\":\"gpt-test\""), "Service should send configured model.");
    Assert(handler.LastRequestBody.Contains("Senior BT destek uzman"), "Service should send IT support instructions.");
    Assert(handler.LastRequestBody.Contains("services.msc"), "Service should forbid admin-only tools.");
}

static void TestGeminiAssistantService()
{
    var handler = new FakeHttpMessageHandler("""{"candidates":[{"content":{"parts":[{"text":"Once VPN'i kapatip tekrar acin, sonra farkli agda deneyin."}]}}]}""");
    var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri("https://generativelanguage.googleapis.com")
    };
    var configuration = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Gemini:ApiKey"] = "test-gemini-key",
            ["Gemini:Model"] = "gemini-test"
        })
        .Build();

    var service = new GeminiAssistantService(httpClient, configuration);
    var result = service.TryAnalyzeAsync("VPN hata kodu 809 veriyor", "tr", CancellationToken.None).GetAwaiter().GetResult();

    Assert(service.IsEnabled, "Gemini service should be enabled when API key exists.");
    Assert(result == "Once VPN'i kapatip tekrar acin, sonra farkli agda deneyin.", "Gemini service should parse candidate text.");
    Assert(handler.LastRequest is not null, "Gemini service should call the API.");
    Assert(handler.LastRequest!.RequestUri!.AbsolutePath == "/v1beta/models/gemini-test:generateContent", "Gemini service should call generateContent.");
    Assert(handler.LastRequest.Headers.TryGetValues("x-goog-api-key", out var values) && values.Single() == "test-gemini-key", "Gemini service should send API key header.");
    Assert(handler.LastRequestBody.Contains("systemInstruction"), "Gemini service should send system instructions.");
    Assert(handler.LastRequestBody.Contains("services.msc"), "Gemini service should forbid admin-only tools.");
}

static void TestComplexIssueUsesAiInsight()
{
    var session = new ChatSession { Language = "tr" };
    var messages = SmartAnalyzerService.AnalyzeUserMessage(
        "ERP programinda TX-778 handshake failed diye bir hata cikiyor",
        session,
        "AI: Once uygulamayi kapatip tekrar acin.");

    Assert(messages.Count == 2, "Complex issue with AI insight should return a solution and follow-up question.");
    Assert(messages[0].MessageType == "solution", "AI insight should be shown as a solution.");
    Assert(messages[0].Text.Contains("AI:"), "AI insight text should be preserved.");
    Assert(messages.SelectMany(message => message.Options ?? new List<ChatOption>()).Any(option => option.Value == "solved_no"), "AI solution should still let the user continue troubleshooting.");
}

static void TestAdminAuthService()
{
    var configuration = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Admin:Username"] = "admin",
            ["Admin:Password"] = "demo-pass"
        })
        .Build();
    var auth = new AdminAuthService(configuration);

    Assert(auth.Validate("admin", "demo-pass"), "Correct admin credentials should pass.");
    Assert(!auth.Validate("admin", "wrong"), "Wrong password should fail.");
    Assert(!auth.Validate("", "demo-pass"), "Empty username should fail.");
}

static void TestTicketStatusUpdate()
{
    var tempRoot = Path.Combine(Path.GetTempPath(), "chatbot-status-tests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tempRoot);
    var service = new FileTicketService(tempRoot);
    var ticket = service.Create(new TicketCreateRequest
    {
        Language = "tr",
        Category = "software",
        Severity = "medium",
        UserDescription = "Outlook acilmiyor"
    });

    var updated = service.UpdateStatus(ticket.Id, "in_progress");

    Assert(updated is not null, "Existing ticket should be updated.");
    Assert(updated!.Status == "in_progress", "Ticket status should change.");
    Assert(service.List().Single().Status == "in_progress", "Updated status should persist to JSON.");
    Assert(service.UpdateStatus(ticket.Id, "invalid") is null, "Invalid status should be rejected.");
    Assert(service.UpdateStatus("missing", "resolved") is null, "Missing ticket should return null.");
}

static void TestLightSaasThemeTokens()
{
    var repoRoot = FindRepoRoot();
    var chatCss = File.ReadAllText(Path.Combine(repoRoot, "wwwroot", "css", "chat.css"));
    var adminCss = File.ReadAllText(Path.Combine(repoRoot, "wwwroot", "css", "admin.css"));

    Assert(chatCss.Contains("color-scheme: light", StringComparison.Ordinal), "Chat UI should declare light color scheme.");
    Assert(adminCss.Contains("color-scheme: light", StringComparison.Ordinal), "Admin UI should declare light color scheme.");
    Assert(chatCss.Contains("--ease-out", StringComparison.Ordinal), "Chat UI should expose smooth animation timing.");
    Assert(adminCss.Contains("--ease-out", StringComparison.Ordinal), "Admin UI should expose smooth animation timing.");
    Assert(chatCss.Contains("animate-in", StringComparison.Ordinal), "Chat messages should have an entrance animation class.");
}

static string FindRepoRoot()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null)
    {
        if (Directory.Exists(Path.Combine(directory.FullName, "wwwroot")))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    throw new DirectoryNotFoundException("Could not locate repository root.");
}

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

static void AssertNoUnsafeTerms(IEnumerable<ChatMessage> messages, IEnumerable<string> unsafeTerms, string scenario)
{
    var combinedText = string.Join("\n", messages.Select(message => message.Text));
    foreach (var unsafeTerm in unsafeTerms)
    {
        Assert(
            !combinedText.Contains(unsafeTerm, StringComparison.OrdinalIgnoreCase),
            $"{scenario} should not tell a corporate end user to use '{unsafeTerm}'.");
    }
}

sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly string _responseJson;

    public HttpRequestMessage? LastRequest { get; private set; }
    public string LastRequestBody { get; private set; } = "";

    public FakeHttpMessageHandler(string responseJson)
    {
        _responseJson = responseJson;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastRequestBody = request.Content is null
            ? ""
            : await request.Content.ReadAsStringAsync(cancellationToken);

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(_responseJson, Encoding.UTF8, "application/json")
        };
    }
}
