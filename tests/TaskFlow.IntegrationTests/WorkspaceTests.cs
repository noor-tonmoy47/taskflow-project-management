using System.Net;
using System.Net.Http.Json;

namespace TaskFlow.IntegrationTests;

public class WorkspaceTests(TaskFlowApp app)
{
    [Fact]
    public async Task The_creator_becomes_the_owner()
    {
        var workspace = await TestWorkspace.Create(app, "  Apollo  ");

        var seen = await (await workspace.Owner.Browser.Send(HttpMethod.Get, workspace.Url)).Json();

        Assert.Equal("Apollo", seen.GetProperty("name").GetString());
        Assert.Equal("Owner", seen.GetProperty("role").GetString());
    }

    [Fact]
    public async Task The_list_shows_only_your_own_workspaces()
    {
        var mine = await TestWorkspace.Create(app);
        await TestWorkspace.Create(app, "Someone else's");

        var listed = Assert.Single(await mine.Owner.List("/api/workspaces"));

        Assert.Equal(mine.Id, listed.GetProperty("id").GetGuid());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("A workspace name that is much longer than the eighty characters that the page can show")]
    public async Task A_missing_or_overlong_name_is_rejected(string? name)
    {
        var workspace = await TestWorkspace.Create(app);

        foreach (var response in new[]
        {
            await workspace.Owner.Browser.Send(HttpMethod.Post, "/api/workspaces", new { name }),
            await workspace.Owner.Browser.Send(HttpMethod.Patch, workspace.Url, new { name }),
        })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var message = (await response.Json()).GetProperty("errors").GetProperty("name")[0].GetString();
            Assert.Contains("between 1 and 80 characters", message);
        }
    }

    [Fact]
    public async Task Renaming_changes_the_name_for_everyone()
    {
        var workspace = await TestWorkspace.Create(app);
        var viewer = await workspace.Add("Viewer");

        await workspace.Owner.Browser.Send(HttpMethod.Patch, workspace.Url, new { name = "Gemini" });

        var seen = await (await viewer.Browser.Send(HttpMethod.Get, workspace.Url)).Json();
        Assert.Equal("Gemini", seen.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Deleting_removes_the_workspace_for_everyone_and_ends_its_invitations()
    {
        var workspace = await TestWorkspace.Create(app);
        var member = await workspace.Add("Member");
        var (_, token) = await workspace.Invite("Viewer");

        await workspace.Owner.Browser.Send(HttpMethod.Delete, workspace.Url);

        Assert.Empty(await workspace.Owner.List("/api/workspaces"));
        Assert.Empty(await member.List("/api/workspaces"));
        Assert.Equal(HttpStatusCode.NotFound, (await app.NewBrowser().Preview(token)).StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/workspaces")]
    [InlineData("POST", "/api/workspaces")]
    [InlineData("GET", "/api/workspaces/0197a000-0000-7000-8000-000000000000/members")]
    [InlineData("POST", "/api/invitations/accept")]
    public async Task Signed_out_visitors_are_unauthorized(string method, string url)
    {
        var response = await app.NewBrowser().Send(new HttpMethod(method), url, new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "")]
    [InlineData("PATCH", "/{id}")]
    [InlineData("DELETE", "/{id}")]
    [InlineData("PUT", "/{id}/members/{user}/role")]
    [InlineData("DELETE", "/{id}/members/{user}")]
    [InlineData("POST", "/{id}/invitations")]
    [InlineData("DELETE", "/{id}/invitations/{user}")]
    public async Task Every_change_needs_an_antiforgery_token(string method, string path)
    {
        var workspace = await TestWorkspace.Create(app);
        var url = "/api/workspaces" + path.Replace("{id}", $"{workspace.Id}").Replace("{user}", $"{workspace.Owner.Id}");
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = JsonContent.Create(new { name = "Forged", role = "Viewer" }),
        };

        var response = await workspace.Owner.Browser.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("urn:taskflow:antiforgery", (await response.Json()).GetProperty("type").GetString());
    }
}
