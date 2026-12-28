using System.Net;

namespace TaskFlow.IntegrationTests;

public class ColumnTests(TaskFlowApp app)
{
    [Fact]
    public async Task Columns_can_be_added_at_the_end_and_renamed()
    {
        var project = await TestProject.Create(app);

        var added = await project.Owner.Send(HttpMethod.Post, $"{project.Url}/columns", new { name = " Released " });
        await project.Owner.Send(HttpMethod.Patch, $"{project.Url}/columns/{await project.ColumnId()}", new { name = "Backlog" });

        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        Assert.Equal(["Backlog", "In progress", "Done", "Released"], await project.ColumnNames());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("A column name that does not fit above a column")]
    public async Task A_missing_or_overlong_name_is_rejected(string? name)
    {
        var project = await TestProject.Create(app);

        var added = await project.Owner.Send(HttpMethod.Post, $"{project.Url}/columns", new { name });
        var renamed = await project.Owner.Send(HttpMethod.Patch, $"{project.Url}/columns/{await project.ColumnId()}", new { name });

        Assert.Contains("between 1 and 40 characters", await added.FieldError("name"));
        Assert.Contains("between 1 and 40 characters", await renamed.FieldError("name"));
    }

    [Theory]
    [InlineData(2, null, "Done", "To do", "In progress")]
    [InlineData(0, 2, "In progress", "Done", "To do")]
    [InlineData(0, 1, "In progress", "To do", "Done")]
    [InlineData(1, 0, "To do", "In progress", "Done")]
    public async Task Columns_can_be_reordered(int column, int? after, params string[] expected)
    {
        var project = await TestProject.Create(app);
        Guid? afterColumnId = after is { } index ? await project.ColumnId(index) : null;

        var response = await project.Owner.Send(
            HttpMethod.Put, $"{project.Url}/columns/{await project.ColumnId(column)}/position", new { afterColumnId });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(expected, await project.ColumnNames());
    }

    [Fact]
    public async Task Placing_a_column_after_one_that_is_gone_is_refused()
    {
        var project = await TestProject.Create(app);
        var gone = await project.ColumnId(2);
        await project.Owner.Send(HttpMethod.Delete, $"{project.Url}/columns/{gone}");

        var response = await project.Owner.Send(
            HttpMethod.Put, $"{project.Url}/columns/{await project.ColumnId()}/position", new { afterColumnId = gone });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Only_an_empty_column_can_be_deleted()
    {
        var project = await TestProject.Create(app);
        await project.AddTask(column: 0);

        var full = await project.Owner.Send(HttpMethod.Delete, $"{project.Url}/columns/{await project.ColumnId(0)}");
        var empty = await project.Owner.Send(HttpMethod.Delete, $"{project.Url}/columns/{await project.ColumnId(1)}");

        Assert.Equal(HttpStatusCode.Conflict, full.StatusCode);
        Assert.Contains("still has tasks", (await full.Json()).GetProperty("detail").GetString());
        Assert.Equal(HttpStatusCode.NoContent, empty.StatusCode);
        Assert.Equal(["To do", "Done"], await project.ColumnNames());
    }

    [Fact]
    public async Task Adding_a_task_while_its_column_is_deleted_never_loses_the_task()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var project = await TestProject.Create(app);
            var columnId = await project.ColumnId();
            var member = await project.Workspace.Add("Member");

            var adding = member.Browser.Send(HttpMethod.Post, $"{project.Url}/tasks", new { columnId, title = "Hold on" });
            var deleting = project.Owner.Send(HttpMethod.Delete, $"{project.Url}/columns/{columnId}");
            var answers = (Added: (await adding).StatusCode, Deleted: (await deleting).StatusCode);

            Assert.Contains(answers, new[]
            {
                (HttpStatusCode.Created, HttpStatusCode.Conflict),
                (HttpStatusCode.Conflict, HttpStatusCode.NoContent),
            });
        }
    }
}
