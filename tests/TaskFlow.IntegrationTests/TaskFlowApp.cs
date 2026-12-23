using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskFlow.IntegrationTests;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskFlowApp))]

namespace TaskFlow.IntegrationTests;

/// <summary>The real API running against a real PostgreSQL container, shared by all tests.</summary>
public sealed class TaskFlowApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public string ConnectionString => _database.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        await Program.MigrateAsync(Services);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", ConnectionString);
        builder.UseSetting("RateLimiting:Auth:PermitLimit", "100000");
    }

    /// <summary>A separate browser session: its own cookies, over HTTPS.</summary>
    public HttpClient NewBrowser() => NewBrowser(this);

    public static HttpClient NewBrowser(WebApplicationFactory<Program> app) =>
        app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });
}

internal static class BrowserExtensions
{
    public const string ValidPassword = "correct horse battery";

    public static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    /// <summary>Sends as the web app does: a change carries a freshly fetched antiforgery token as a header.</summary>
    public static async Task<HttpResponseMessage> Send(this HttpClient browser, HttpMethod method, string url, object? body = null)
    {
        var ct = TestContext.Current.CancellationToken;
        using var request = new HttpRequestMessage(method, url);
        if (method != HttpMethod.Get)
        {
            var antiforgery = await browser.GetFromJsonAsync<JsonElement>("/api/auth/antiforgery", ct);
            request.Headers.Add("X-XSRF-TOKEN", antiforgery.GetProperty("token").GetString());
            request.Content = body is null ? null : JsonContent.Create(body);
        }

        return await browser.SendAsync(request, ct);
    }

    public static Task<HttpResponseMessage> PostAsApp(this HttpClient browser, string url, object? body = null) =>
        browser.Send(HttpMethod.Post, url, body);

    public static Task<HttpResponseMessage> Register(
        this HttpClient browser, string? email, string? password = ValidPassword, string? displayName = "Ada Lovelace") =>
        browser.PostAsApp("/api/auth/register", new { displayName, email, password });

    public static Task<HttpResponseMessage> SignIn(this HttpClient browser, string? email, string? password = ValidPassword) =>
        browser.PostAsApp("/api/auth/sign-in", new { email, password });

    public static Task<HttpResponseMessage> Me(this HttpClient browser) =>
        browser.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);

    public static Task<JsonElement> Json(this HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
