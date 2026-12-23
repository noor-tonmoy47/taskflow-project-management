using System.Net;
using System.Text.Json;
using Npgsql;

namespace TaskFlow.IntegrationTests;

public class InvitationTests(TaskFlowApp app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Accepting_joins_with_the_role_the_inviter_chose()
    {
        var workspace = await TestWorkspace.Create(app);
        var person = await app.NewPerson("Nina New");

        var response = await person.Accept((await workspace.Invite("Member")).Token);

        Assert.Equal(workspace.Id, (await response.Json()).GetProperty("id").GetGuid());
        Assert.Equal("Member", await workspace.RoleOf(person));
    }

    [Fact]
    public async Task A_signed_out_visitor_sees_what_they_are_invited_to()
    {
        var workspace = await TestWorkspace.Create(app, "Apollo");

        var preview = await (await app.NewBrowser().Preview((await workspace.Invite("Viewer")).Token)).Json();

        Assert.Equal("Apollo", preview.GetProperty("workspaceName").GetString());
        Assert.Equal("Viewer", preview.GetProperty("role").GetString());
        Assert.Equal("Olive Owner", preview.GetProperty("invitedBy").GetString());
        Assert.Equal(JsonValueKind.Null, preview.GetProperty("joinedWorkspaceId").ValueKind);
    }

    [Theory]
    [InlineData("used")]
    [InlineData("revoked")]
    [InlineData("expired")]
    [InlineData("unknown")]
    public async Task Links_that_no_longer_work_all_give_the_same_answer(string reason)
    {
        var workspace = await TestWorkspace.Create(app);
        var (id, token) = await workspace.Invite("Member");
        switch (reason)
        {
            case "used": await (await app.NewPerson("First Person")).Accept(token); break;
            case "revoked": await workspace.Owner.Browser.Send(HttpMethod.Delete, $"{workspace.Url}/invitations/{id}"); break;
            case "expired": await Expire(id); break;
            case "unknown": token = "not-a-token"; break;
        }

        var person = await app.NewPerson("Late Person");
        foreach (var response in new[] { await person.Browser.Preview(token), await person.Accept(token) })
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("This invitation is no longer valid. Ask for a new link.", (await response.Json()).GetProperty("detail").GetString());
        }

        Assert.Null(await workspace.RoleOf(person));
    }

    [Fact]
    public async Task Links_last_seven_days()
    {
        var workspace = await TestWorkspace.Create(app);
        await workspace.Invite("Member");

        var listed = Assert.Single(await workspace.Owner.List($"{workspace.Url}/invitations"));

        var remaining = listed.GetProperty("expiresAt").GetDateTimeOffset() - DateTimeOffset.UtcNow;
        Assert.InRange(remaining, TimeSpan.FromDays(6.99), TimeSpan.FromDays(7));
    }

    [Fact]
    public async Task Only_pending_invitations_are_listed_and_never_with_their_token()
    {
        var workspace = await TestWorkspace.Create(app);
        await workspace.Add("Viewer");
        var (id, _) = await workspace.Invite("Member");

        var listed = Assert.Single(await workspace.Owner.List($"{workspace.Url}/invitations"));

        Assert.Equal(id, listed.GetProperty("id").GetGuid());
        Assert.Equal("Olive Owner", listed.GetProperty("createdBy").GetString());
        Assert.False(listed.TryGetProperty("token", out _));
    }

    [Fact]
    public async Task The_database_holds_no_usable_token()
    {
        var workspace = await TestWorkspace.Create(app);
        var (id, token) = await workspace.Invite("Member");

        await using var source = NpgsqlDataSource.Create(app.ConnectionString);
        await using var command = source.CreateCommand("""SELECT to_jsonb(i)::text FROM workspaces.invitations i WHERE "Id" = $1""");
        command.Parameters.AddWithValue(id);
        var row = (string)(await command.ExecuteScalarAsync(Ct))!;

        Assert.DoesNotContain(token, row);
        Assert.Equal(HttpStatusCode.NotFound,
            (await app.NewBrowser().Preview(JsonDocument.Parse(row).RootElement.GetProperty("TokenHash").GetString()!)).StatusCode);
    }

    [Fact]
    public async Task One_link_used_by_several_people_at_once_admits_one()
    {
        var workspace = await TestWorkspace.Create(app);
        var (_, token) = await workspace.Invite("Member");
        var people = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => app.NewPerson($"Racer {i}")));

        var responses = await Task.WhenAll(people.Select(p => p.Accept(token)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.NotFound));
        Assert.Equal(2, (await workspace.Owner.List($"{workspace.Url}/members")).Count);
    }

    [Fact]
    public async Task One_person_accepting_several_times_at_once_joins_once()
    {
        var workspace = await TestWorkspace.Create(app);
        var links = new[] { await workspace.Invite("Member"), await workspace.Invite("Member") };
        var person = await app.NewPerson("Eager Person");

        var responses = await Task.WhenAll(links.Concat(links).Select(link => person.Accept(link.Token)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(2, (await workspace.Owner.List($"{workspace.Url}/members")).Count);
    }

    [Fact]
    public async Task A_member_who_opens_a_link_keeps_their_role_and_does_not_use_it_up()
    {
        var workspace = await TestWorkspace.Create(app);
        var admin = await workspace.Add("Admin");
        var (_, token) = await workspace.Invite("Viewer");

        var preview = await (await admin.Browser.Preview(token)).Json();
        var accepted = await admin.Accept(token);

        Assert.Equal(workspace.Id, preview.GetProperty("joinedWorkspaceId").GetGuid());
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal("Admin", await workspace.RoleOf(admin));
        Assert.Equal(HttpStatusCode.OK, (await app.NewBrowser().Preview(token)).StatusCode);
    }

    private async Task Expire(Guid invitationId)
    {
        await using var source = NpgsqlDataSource.Create(app.ConnectionString);
        await using var command = source.CreateCommand(
            """UPDATE workspaces.invitations SET "ExpiresAt" = now() - interval '1 second' WHERE "Id" = $1""");
        command.Parameters.AddWithValue(invitationId);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(Ct));
    }
}
