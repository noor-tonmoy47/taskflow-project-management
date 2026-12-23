using System.Net;
using System.Net.Http.Json;
using static TaskFlow.IntegrationTests.BrowserExtensions;

namespace TaskFlow.IntegrationTests;

public class SignInTests(TaskFlowApp app)
{
    [Fact]
    public async Task A_registered_user_can_sign_in_from_another_browser()
    {
        var email = NewEmail();
        await app.NewBrowser().Register(email);
        var browser = app.NewBrowser();

        var response = await browser.SignIn(email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.Me()).StatusCode);
    }

    [Fact]
    public async Task Without_a_session_the_current_user_is_unauthorized_and_not_redirected()
    {
        var response = await app.NewBrowser().Me();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task An_unknown_email_and_a_wrong_password_give_the_same_answer()
    {
        var email = NewEmail();
        await app.NewBrowser().Register(email);

        var wrongPassword = await app.NewBrowser().SignIn(email, "not the password");
        var unknownEmail = await app.NewBrowser().SignIn(NewEmail(), "not the password");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(
            (await wrongPassword.Json()).GetProperty("detail").GetString(),
            (await unknownEmail.Json()).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Missing_credentials_are_refused()
    {
        var response = await app.NewBrowser().SignIn(null, null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Repeated_failures_lock_the_account()
    {
        var email = NewEmail();
        await app.NewBrowser().Register(email);
        for (var i = 0; i < 5; i++)
        {
            await app.NewBrowser().SignIn(email, "not the password");
        }

        var response = await app.NewBrowser().SignIn(email);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var browser = app.NewBrowser();
        await browser.Register(NewEmail());

        var response = await browser.PostAsApp("/api/auth/sign-out");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.Me()).StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/register")]
    [InlineData("/api/auth/sign-in")]
    [InlineData("/api/auth/sign-out")]
    public async Task State_changing_requests_need_an_antiforgery_token(string url)
    {
        var browser = app.NewBrowser();
        await browser.Register(NewEmail());

        var response = await browser.PostAsJsonAsync(
            url, new { displayName = "Ada", email = NewEmail(), password = ValidPassword }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("urn:taskflow:antiforgery", (await response.Json()).GetProperty("type").GetString());
        Assert.Equal(HttpStatusCode.OK, (await browser.Me()).StatusCode);
    }
}
