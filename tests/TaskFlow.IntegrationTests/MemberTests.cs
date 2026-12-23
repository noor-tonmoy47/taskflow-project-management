using System.Net;
using Npgsql;

namespace TaskFlow.IntegrationTests;

public class MemberTests(TaskFlowApp app)
{
    [Fact]
    public async Task The_member_list_shows_names_emails_and_roles()
    {
        var workspace = await TestWorkspace.Create(app);
        var viewer = await workspace.Add("Viewer");

        var members = await viewer.List($"{workspace.Url}/members");

        Assert.Equal(
            [("Olive Owner", workspace.Owner.Email, "Owner"), ("Viewer Person", viewer.Email, "Viewer")],
            members.Select(m => (m.GetProperty("displayName").GetString()!, m.GetProperty("email").GetString()!, m.GetProperty("role").GetString()!)));
    }

    [Fact]
    public async Task Changing_a_role_takes_effect_on_the_next_request()
    {
        var workspace = await TestWorkspace.Create(app);
        var member = await workspace.Add("Member");
        Assert.Equal(HttpStatusCode.Forbidden, (await Rename(workspace, member)).StatusCode);

        await SetRole(workspace, member, "Admin");

        Assert.Equal(HttpStatusCode.OK, (await Rename(workspace, member)).StatusCode);
    }

    [Theory]
    [InlineData("Boss")]
    [InlineData(1)]
    [InlineData(null)]
    public async Task An_unknown_role_is_rejected(object? role)
    {
        var workspace = await TestWorkspace.Create(app);
        var member = await workspace.Add("Member");

        var response = await workspace.Owner.Browser.Send(HttpMethod.Put, $"{workspace.Url}/members/{member.Id}/role", new { role });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Member", await workspace.RoleOf(member));
    }

    [Fact]
    public async Task A_removed_person_loses_access_on_their_next_request()
    {
        var workspace = await TestWorkspace.Create(app);
        var member = await workspace.Add("Member");

        await workspace.Owner.Browser.Send(HttpMethod.Delete, $"{workspace.Url}/members/{member.Id}");

        Assert.Equal(HttpStatusCode.NotFound, (await member.Browser.Send(HttpMethod.Get, workspace.Url)).StatusCode);
        Assert.Null(await workspace.RoleOf(member));
    }

    [Theory]
    [InlineData("removed")]
    [InlineData("demoted")]
    public async Task Links_created_by_a_former_admin_stop_working(string how)
    {
        var workspace = await TestWorkspace.Create(app);
        var admin = await workspace.Add("Admin");
        var (_, adminLink) = await workspace.Invite("Member", by: admin);
        var (_, ownerLink) = await workspace.Invite("Member");

        await (how == "removed"
            ? workspace.Owner.Browser.Send(HttpMethod.Delete, $"{workspace.Url}/members/{admin.Id}")
            : SetRole(workspace, admin, "Member"));

        Assert.Equal(HttpStatusCode.NotFound, (await app.NewBrowser().Preview(adminLink)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.NewBrowser().Preview(ownerLink)).StatusCode);
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_cannot_be_changed_or_removed()
    {
        var workspace = await TestWorkspace.Create(app);
        var stranger = await app.NewPerson("Sam Stranger");

        Assert.Equal(HttpStatusCode.NotFound, (await SetRole(workspace, stranger, "Viewer")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await workspace.Owner.Browser.Send(HttpMethod.Delete, $"{workspace.Url}/members/{stranger.Id}")).StatusCode);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task A_decision_based_on_an_outdated_role_is_refused(string method)
    {
        var ct = TestContext.Current.CancellationToken;
        var workspace = await TestWorkspace.Create(app);
        var admin = await workspace.Add("Admin");
        var member = await workspace.Add("Member");
        await using var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync(ct);
        await using var promotion = await connection.BeginTransactionAsync(ct);
        await Execute(connection, """UPDATE workspaces.memberships SET "Role" = 'Admin' WHERE "UserId" = $1""", member.Id);

        // The admin's request reads the role as Member, then waits for the uncommitted promotion.
        var url = $"{workspace.Url}/members/{member.Id}" + (method == "PUT" ? "/role" : "");
        var pending = admin.Browser.Send(new HttpMethod(method), url, method == "PUT" ? new { role = "Viewer" } : null);
        await WaitUntilBlockedBy(connection);
        await promotion.CommitAsync(ct);

        Assert.Equal(HttpStatusCode.Conflict, (await pending).StatusCode);
        Assert.Equal("Admin", await workspace.RoleOf(member));
    }

    private async Task WaitUntilBlockedBy(NpgsqlConnection blocker)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var observer = new NpgsqlConnection(app.ConnectionString);
        await observer.OpenAsync(ct);
        await using var command = new NpgsqlCommand("SELECT count(*) FROM pg_stat_activity WHERE $1 = ANY(pg_blocking_pids(pid))", observer);
        command.Parameters.AddWithValue(blocker.ProcessID);
        for (var attempt = 0; attempt < 200; attempt++)
        {
            if ((long)(await command.ExecuteScalarAsync(ct))! > 0)
            {
                return;
            }

            await Task.Delay(25, ct);
        }

        Assert.Fail("The request never reached the locked row.");
    }

    private static async Task Execute(NpgsqlConnection connection, string sql, Guid id)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue(id);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
    }

    private static Task<HttpResponseMessage> Rename(TestWorkspace workspace, Person person) =>
        person.Browser.Send(HttpMethod.Patch, workspace.Url, new { name = "Gemini" });

    private static Task<HttpResponseMessage> SetRole(TestWorkspace workspace, Person person, string role) =>
        workspace.Owner.Browser.Send(HttpMethod.Put, $"{workspace.Url}/members/{person.Id}/role", new { role });
}
