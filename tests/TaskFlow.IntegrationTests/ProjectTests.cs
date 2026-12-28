using System.Net;
using System.Net.Http.Json;

namespace TaskFlow.IntegrationTests;

public class ProjectTests(TaskFlowApp app)
{
    [Fact]
    public async Task A_new_project_starts_with_three_columns()
    {
        var project = await TestProject.Create(await TestWorkspace.Create(app), "  Launch  ");

        var board = await project.Board();

        Assert.Equal("Launch", board.GetProperty("name").GetString());
        Assert.False(board.GetProperty("isArchived").GetBoolean());
        Assert.Equal(["To do", "In progress", "Done"], await project.ColumnNames());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("A project name that is much longer than the eighty characters that the page is able to show")]
    public async Task A_missing_or_overlong_name_is_rejected(string? name)
    {
        var project = await TestProject.Create(app);

        var created = await project.Owner.Send(HttpMethod.Post, $"{project.Workspace.Url}/projects", new { name });
        var renamed = await project.Owner.Send(HttpMethod.Patch, project.Url, new { name });

        Assert.Contains("between 1 and 80 characters", await created.FieldError("name"));
        Assert.Contains("between 1 and 80 characters", await renamed.FieldError("name"));
    }

    [Fact]
    public async Task Renaming_and_archiving_show_in_the_project_list_for_everyone()
    {
        var project = await TestProject.Create(app);
        var viewer = await project.Workspace.Add("Viewer");

        await project.Owner.Send(HttpMethod.Patch, project.Url, new { name = "Gemini" });
        await project.Owner.Send(HttpMethod.Post, $"{project.Url}/archive");

        var listed = Assert.Single(await viewer.List($"{project.Workspace.Url}/projects"));
        Assert.Equal(project.Id, listed.Id());
        Assert.Equal("Gemini", listed.GetProperty("name").GetString());
        Assert.True(listed.GetProperty("isArchived").GetBoolean());
    }

    [Theory]
    [InlineData("PATCH", "")]
    [InlineData("POST", "/columns")]
    [InlineData("PATCH", "/columns/{column}")]
    [InlineData("PUT", "/columns/{column}/position")]
    [InlineData("DELETE", "/columns/{column}")]
    [InlineData("POST", "/tasks")]
    [InlineData("PUT", "/tasks/{task}")]
    [InlineData("PUT", "/tasks/{task}/position")]
    [InlineData("DELETE", "/tasks/{task}")]
    public async Task An_archived_project_is_read_only_until_it_is_restored(string method, string path)
    {
        var project = await TestProject.Create(app);
        var task = await project.AddTask(column: 1);
        var columnId = await project.ColumnId();
        var url = project.Url + path.Replace("{column}", $"{columnId}").Replace("{task}", $"{task.Id()}");
        var body = task.Form().With("name", "Changed").With("columnId", columnId);

        await project.Owner.Send(HttpMethod.Post, $"{project.Url}/archive");
        var refused = await project.Owner.Send(new HttpMethod(method), url, body);
        var board = await project.Board();
        await project.Owner.Send(HttpMethod.Post, $"{project.Url}/restore");
        var accepted = await project.Owner.Send(new HttpMethod(method), url, body);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("archived", (await refused.Json()).GetProperty("detail").GetString());
        Assert.True(board.GetProperty("isArchived").GetBoolean());
        Assert.True(accepted.IsSuccessStatusCode, $"Expected success, got {accepted.StatusCode}");
    }

    /// <summary>Someone who manages one workspace must not reach another by combining their addresses.</summary>
    [Theory]
    [InlineData("GET", "")]
    [InlineData("PATCH", "")]
    [InlineData("POST", "/archive")]
    [InlineData("POST", "/restore")]
    [InlineData("POST", "/columns")]
    [InlineData("PATCH", "/columns/{column}")]
    [InlineData("PUT", "/columns/{column}/position")]
    [InlineData("DELETE", "/columns/{column}")]
    [InlineData("POST", "/tasks")]
    [InlineData("GET", "/tasks/{task}")]
    [InlineData("PUT", "/tasks/{task}")]
    [InlineData("PUT", "/tasks/{task}/position")]
    [InlineData("DELETE", "/tasks/{task}")]
    public async Task A_project_is_found_only_through_its_own_workspace(string method, string path)
    {
        var target = await TestProject.Create(app);
        var task = await target.AddTask(column: 1);
        var columnId = await target.ColumnId();
        var attacker = await TestWorkspace.Create(app);
        var url = $"{attacker.Url}/projects/{target.Id}" + path.Replace("{column}", $"{columnId}").Replace("{task}", $"{task.Id()}");

        var response = await attacker.Owner.Browser.Send(
            new HttpMethod(method), url, task.Form().With("name", "Taken over").With("columnId", columnId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("PATCH", "/columns/{column}")]
    [InlineData("PUT", "/columns/{column}/position")]
    [InlineData("DELETE", "/columns/{column}")]
    [InlineData("GET", "/tasks/{task}")]
    [InlineData("PUT", "/tasks/{task}")]
    [InlineData("PUT", "/tasks/{task}/position")]
    [InlineData("DELETE", "/tasks/{task}")]
    public async Task Columns_and_tasks_are_found_only_through_their_own_project(string method, string path)
    {
        var target = await TestProject.Create(app);
        var task = await target.AddTask(column: 1);
        var columnId = await target.ColumnId();
        var other = await TestProject.Create(await TestWorkspace.Create(app));

        var response = await other.Owner.Send(
            new HttpMethod(method),
            other.Url + path.Replace("{column}", $"{columnId}").Replace("{task}", $"{task.Id()}"),
            task.Form().With("name", "Taken over"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Deleting_the_workspace_closes_its_projects()
    {
        var project = await TestProject.Create(app);

        await project.Owner.Send(HttpMethod.Delete, project.Workspace.Url);

        Assert.Equal(HttpStatusCode.NotFound, (await project.Owner.Send(HttpMethod.Get, project.Url)).StatusCode);
    }

    [Theory]
    [InlineData("POST", "")]
    [InlineData("PATCH", "/{id}")]
    [InlineData("POST", "/{id}/archive")]
    [InlineData("POST", "/{id}/restore")]
    [InlineData("POST", "/{id}/columns")]
    [InlineData("PATCH", "/{id}/columns/{id}")]
    [InlineData("PUT", "/{id}/columns/{id}/position")]
    [InlineData("DELETE", "/{id}/columns/{id}")]
    [InlineData("POST", "/{id}/tasks")]
    [InlineData("PUT", "/{id}/tasks/{id}")]
    [InlineData("PUT", "/{id}/tasks/{id}/position")]
    [InlineData("DELETE", "/{id}/tasks/{id}")]
    public async Task Every_change_needs_an_antiforgery_token(string method, string path)
    {
        var project = await TestProject.Create(app);
        using var request = new HttpRequestMessage(
            new HttpMethod(method), $"{project.Workspace.Url}/projects" + path.Replace("{id}", $"{project.Id}"))
        {
            Content = JsonContent.Create(new { name = "Forged", title = "Forged", columnId = project.Id }),
        };

        var response = await project.Owner.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("urn:taskflow:antiforgery", (await response.Json()).GetProperty("type").GetString());
    }
}
