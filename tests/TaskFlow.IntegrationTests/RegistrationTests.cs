using System.Net;
using static TaskFlow.IntegrationTests.BrowserExtensions;

namespace TaskFlow.IntegrationTests;

public class RegistrationTests(TaskFlowApp app)
{
    [Fact]
    public async Task Registering_signs_the_user_in()
    {
        var browser = app.NewBrowser();
        var email = NewEmail();

        var response = await browser.Register(email, displayName: " Grace Hopper ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await browser.Me();
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var user = await me.Json();
        Assert.Equal(email, user.GetProperty("email").GetString());
        Assert.Equal("Grace Hopper", user.GetProperty("displayName").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("A name that keeps going well past the sixty characters allowed")]
    public async Task A_missing_or_overlong_name_is_rejected(string? displayName)
    {
        var response = await app.NewBrowser().Register(NewEmail(), displayName: displayName);

        await AssertFieldError(response, "displayName", "between 1 and 60 characters");
    }

    [Fact]
    public async Task The_session_cookie_is_protected()
    {
        var response = await app.NewBrowser().Register(NewEmail());

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("taskflow.session=")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=lax", cookie);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("")]
    [InlineData(null)]
    public async Task A_weak_password_is_rejected_with_a_reason(string? password)
    {
        var response = await app.NewBrowser().Register(NewEmail(), password);

        await AssertFieldError(response, "password", "at least 12 characters");
    }

    [Fact]
    public async Task An_excessively_long_password_is_rejected()
    {
        var response = await app.NewBrowser().Register(NewEmail(), new string('a', 129));

        await AssertFieldError(response, "password", "at most 128 characters");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    [InlineData(null)]
    public async Task An_invalid_email_is_rejected(string? email)
    {
        var response = await app.NewBrowser().Register(email);

        await AssertFieldError(response, "email", "valid email");
    }

    [Fact]
    public async Task An_email_too_long_to_store_is_rejected()
    {
        var response = await app.NewBrowser().Register(new string('a', 300) + "@example.com");

        await AssertFieldError(response, "email", "valid email");
    }

    [Fact]
    public async Task An_email_can_only_be_registered_once_whatever_its_case()
    {
        var email = NewEmail();
        await app.NewBrowser().Register(email);

        var response = await app.NewBrowser().Register(email.ToUpperInvariant());

        await AssertFieldError(response, "email", "already registered");
    }

    [Fact]
    public async Task Simultaneous_registrations_of_one_email_create_one_account()
    {
        var email = NewEmail();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => app.NewBrowser().Register(email)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest));
    }

    private static async Task AssertFieldError(HttpResponseMessage response, string field, string expected)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var messages = (await response.Json()).GetProperty("errors").GetProperty(field);
        Assert.Contains(expected, messages[0].GetString());
    }
}
