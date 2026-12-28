using System.Net;
using System.Text.Json;

namespace TaskFlow.IntegrationTests;

/// <summary>A project with its default columns, used as the workspace owner unless a test says otherwise.</summary>
internal sealed record TestProject(TestWorkspace Workspace, Guid Id)
{
    public HttpClient Owner => Workspace.Owner.Browser;
    public string Url => $"{Workspace.Url}/projects/{Id}";

    public static async Task<TestProject> Create(TaskFlowApp app) => await Create(await TestWorkspace.Create(app));

    public static async Task<TestProject> Create(TestWorkspace workspace, string name = "Launch")
    {
        var response = await workspace.Owner.Browser.Send(HttpMethod.Post, $"{workspace.Url}/projects", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return new TestProject(workspace, (await response.Json()).GetProperty("id").GetGuid());
    }

    public async Task<JsonElement> Board(Person? seenBy = null) =>
        await (await (seenBy?.Browser ?? Owner).Send(HttpMethod.Get, Url)).Json();

    public async Task<JsonElement[]> Columns() => [.. (await Board()).GetProperty("columns").EnumerateArray()];

    public async Task<string[]> ColumnNames() => [.. (await Columns()).Select(c => c.GetProperty("name").GetString()!)];

    public async Task<Guid> ColumnId(int index = 0) => (await Columns())[index].Id();

    /// <summary>The titles in one column, from top to bottom.</summary>
    public async Task<string[]> Titles(int column = 0) =>
        [.. (await Columns())[column].GetProperty("tasks").EnumerateArray().Select(t => t.GetProperty("title").GetString()!)];

    public async Task<JsonElement> AddTask(string title = "Write the plan", int column = 0)
    {
        var response = await Owner.Send(HttpMethod.Post, $"{Url}/tasks", new { columnId = await ColumnId(column), title });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Json();
    }

    public string TaskUrl(JsonElement task) => $"{Url}/tasks/{task.Id()}";

    public async Task<JsonElement> Open(JsonElement task) => await (await Owner.Send(HttpMethod.Get, TaskUrl(task))).Json();
}

internal static class ProjectClientExtensions
{
    public static Guid Id(this JsonElement item) => item.GetProperty("id").GetGuid();

    /// <summary>The message for one form field of a rejected request.</summary>
    public static async Task<string?> FieldError(this HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return (await response.Json()).GetProperty("errors").GetProperty(field)[0].GetString();
    }

    /// <summary>What the edit form of an unchanged task sends.</summary>
    public static Dictionary<string, object?> Form(this JsonElement task) =>
        new[] { "title", "description", "assigneeId", "priority", "dueDate", "labels", "version" }
            .ToDictionary(field => field, field => (object?)task.GetProperty(field));

    public static Dictionary<string, object?> With(this Dictionary<string, object?> form, string field, object? value) =>
        new(form) { [field] = value };
}
