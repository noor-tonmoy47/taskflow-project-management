using System.Net;

namespace TaskFlow.IntegrationTests;

/// <summary>The roles table in docs/requirements.md, checked against the running API.</summary>
public class WorkspacePermissionTests(TaskFlowApp app)
{
    private static readonly string[] Roles = ["Owner", "Admin", "Member", "Viewer", "Outsider"];

    /// <summary>Each action with the roles that may do it. Outsiders always get "not found".</summary>
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["view workspace"] = ["Owner", "Admin", "Member", "Viewer"],
        ["view members"] = ["Owner", "Admin", "Member", "Viewer"],
        ["rename"] = ["Owner", "Admin"],
        ["delete"] = ["Owner"],
        ["view invitations"] = ["Owner", "Admin"],
        ["invite Viewer"] = ["Owner", "Admin"],
        ["invite Member"] = ["Owner", "Admin"],
        ["invite Admin"] = ["Owner"],
        ["invite Owner"] = [],
        ["revoke Member invitation"] = ["Owner", "Admin"],
        ["revoke Admin invitation"] = ["Owner"],
        ["change Member to Viewer"] = ["Owner", "Admin"],
        ["change Viewer to Admin"] = ["Owner"],
        ["change Admin to Member"] = ["Owner"],
        ["change Member to Owner"] = [],
        ["change Owner to Member"] = [],
        ["remove Viewer"] = ["Owner", "Admin"],
        ["remove Member"] = ["Owner", "Admin"],
        ["remove Admin"] = ["Owner"],
        ["leave"] = ["Admin", "Member", "Viewer"],
    };

    public static TheoryData<string, string> EveryCell() =>
        [.. from action in Allowed.Keys from role in Roles select (action, role)];

    [Theory]
    [MemberData(nameof(EveryCell))]
    public async Task The_roles_table_is_enforced(string action, string role)
    {
        var workspace = await TestWorkspace.Create(app);
        var actor = await workspace.PersonAs(role);
        var request = await Prepare(workspace, actor, action);

        var response = await actor.Browser.Send(request.Method, request.Url, request.Body);

        if (role == "Outsider")
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        else if (Allowed[action].Contains(role))
        {
            Assert.True(response.IsSuccessStatusCode, $"Expected success, got {response.StatusCode}");
        }
        else
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    private static async Task<(HttpMethod Method, string Url, object? Body)> Prepare(TestWorkspace w, Person actor, string action)
    {
        switch (action.Split(' '))
        {
            case ["view", "workspace"]: return (HttpMethod.Get, w.Url, null);
            case ["view", var list]: return (HttpMethod.Get, $"{w.Url}/{list}", null);
            case ["rename"]: return (HttpMethod.Patch, w.Url, new { name = "Gemini" });
            case ["delete"]: return (HttpMethod.Delete, w.Url, null);
            case ["leave"]: return (HttpMethod.Delete, $"{w.Url}/members/{actor.Id}", null);
            case ["invite", var role]: return (HttpMethod.Post, $"{w.Url}/invitations", new { role });
            case ["revoke", var role, _]: return (HttpMethod.Delete, $"{w.Url}/invitations/{(await w.Invite(role)).Id}", null);
            case ["remove", var target]: return (HttpMethod.Delete, $"{w.Url}/members/{(await w.PersonAs(target)).Id}", null);
            case ["change", var target, _, var role]:
                return (HttpMethod.Put, $"{w.Url}/members/{(await w.PersonAs(target)).Id}/role", new { role });
            default: throw new ArgumentException(action);
        }
    }
}
