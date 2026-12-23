using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static TaskFlow.IntegrationTests.BrowserExtensions;

namespace TaskFlow.IntegrationTests;

/// <summary>A signed-in person with their own browser.</summary>
internal sealed record Person(HttpClient Browser, Guid Id, string Email);

/// <summary>A workspace and its owner, with shortcuts for adding people through real invitations.</summary>
internal sealed record TestWorkspace(TaskFlowApp App, Person Owner, Guid Id)
{
    public string Url => $"/api/workspaces/{Id}";

    public static async Task<TestWorkspace> Create(TaskFlowApp app, string name = "Apollo")
    {
        var owner = await app.NewPerson("Olive Owner");
        var response = await owner.Browser.Send(HttpMethod.Post, "/api/workspaces", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return new TestWorkspace(app, owner, (await response.Json()).GetProperty("id").GetGuid());
    }

    public async Task<(Guid Id, string Token)> Invite(string role, Person? by = null)
    {
        var response = await (by ?? Owner).Browser.Send(HttpMethod.Post, $"{Url}/invitations", new { role });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var link = await response.Json();
        return (link.GetProperty("id").GetGuid(), link.GetProperty("token").GetString()!);
    }

    public async Task<Person> Add(string role)
    {
        var person = await App.NewPerson($"{role} Person");
        Assert.Equal(HttpStatusCode.OK, (await person.Accept((await Invite(role)).Token)).StatusCode);
        return person;
    }

    /// <summary>The person with this role, or someone outside the workspace for "Outsider".</summary>
    public async Task<Person> PersonAs(string role) => role switch
    {
        "Owner" => Owner,
        "Outsider" => await App.NewPerson("Oscar Outsider"),
        _ => await Add(role),
    };

    public async Task<string?> RoleOf(Person person)
    {
        var members = await (await Owner.Browser.Send(HttpMethod.Get, $"{Url}/members")).Json();
        return members.EnumerateArray()
            .Where(m => m.GetProperty("userId").GetGuid() == person.Id)
            .Select(m => m.GetProperty("role").GetString())
            .SingleOrDefault();
    }
}

internal static class WorkspaceClientExtensions
{
    public static async Task<Person> NewPerson(this TaskFlowApp app, string displayName)
    {
        var browser = app.NewBrowser();
        var email = NewEmail();
        var user = await (await browser.Register(email, displayName: displayName)).Json();
        return new Person(browser, user.GetProperty("id").GetGuid(), email);
    }

    public static Task<HttpResponseMessage> Accept(this Person person, string token) =>
        person.Browser.Send(HttpMethod.Post, "/api/invitations/accept", new { token });

    public static Task<HttpResponseMessage> Preview(this HttpClient browser, string token) =>
        browser.Send(HttpMethod.Post, "/api/invitations/preview", new { token });

    public static async Task<List<JsonElement>> List(this Person person, string url) =>
        [.. (await (await person.Browser.Send(HttpMethod.Get, url)).Json()).EnumerateArray()];
}
