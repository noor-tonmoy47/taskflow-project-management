using System.Net;
using Microsoft.AspNetCore.Hosting;
using static TaskFlow.IntegrationTests.BrowserExtensions;

namespace TaskFlow.IntegrationTests;

public class PlatformTests(TaskFlowApp app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_checks_pass_when_the_database_is_available(string url)
    {
        var response = await app.NewBrowser().GetAsync(url, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Without_a_database_the_app_is_live_but_not_ready()
    {
        await using var broken = app.WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Database", "Host=localhost;Port=1;Database=x;Username=x;Password=x;Timeout=1"));
        var browser = TaskFlowApp.NewBrowser(broken);

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/health/live", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await browser.GetAsync("/health/ready", Ct)).StatusCode);
    }

    [Fact]
    public async Task Too_many_sign_in_attempts_are_rate_limited()
    {
        await using var strict = app.WithWebHostBuilder(b => b.UseSetting("RateLimiting:Auth:PermitLimit", "2"));
        var browser = TaskFlowApp.NewBrowser(strict);
        await browser.SignIn(NewEmail());
        await browser.SignIn(NewEmail());

        var response = await browser.SignIn(NewEmail());

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Sessions_survive_a_restart()
    {
        await using var firstRun = app.WithWebHostBuilder(_ => { });
        var registered = await TaskFlowApp.NewBrowser(firstRun).Register(NewEmail());
        var cookie = registered.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("taskflow.session=")).Split(';')[0];
        await using var secondRun = app.WithWebHostBuilder(_ => { });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("Cookie", cookie);

        var response = await TaskFlowApp.NewBrowser(secondRun).SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_api_address_returns_problem_details()
    {
        var response = await app.NewBrowser().GetAsync("/api/nothing-here", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
