var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<chatbot_proje.Services.ILanguageService, chatbot_proje.Services.LanguageService>();
builder.Services.AddSingleton<chatbot_proje.Services.ITicketService, chatbot_proje.Services.FileTicketService>();
builder.Services.AddSingleton<chatbot_proje.Services.IAdminAuthService, chatbot_proje.Services.AdminAuthService>();
builder.Services.AddHttpClient<chatbot_proje.Services.OpenAiAssistantService>(client =>
{
    client.BaseAddress = new Uri("https://api.openai.com");
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddHttpClient<chatbot_proje.Services.GeminiAssistantService>(client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com");
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddTransient<chatbot_proje.Services.IAiAssistantService>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var provider = configuration["AI:Provider"];

    if (string.Equals(provider, "Gemini", StringComparison.OrdinalIgnoreCase))
    {
        var gemini = sp.GetRequiredService<chatbot_proje.Services.GeminiAssistantService>();
        return gemini.IsEnabled ? gemini : new chatbot_proje.Services.NullAiAssistantService();
    }

    var openAi = sp.GetRequiredService<chatbot_proje.Services.OpenAiAssistantService>();
    return openAi.IsEnabled ? openAi : new chatbot_proje.Services.NullAiAssistantService();
});
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
