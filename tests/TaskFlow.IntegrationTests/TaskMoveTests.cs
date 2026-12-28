using System.Net;
using System.Text.Json;

namespace TaskFlow.IntegrationTests;

public class TaskMoveTests(TaskFlowApp app)
{
    [Theory]
    [InlineData("C", null, "C", "A", "B", "D")]
    [InlineData("A", "B", "B", "A", "C", "D")]
    [InlineData("A", "D", "B", "C", "D", "A")]
    [InlineData("D", "A", "A", "D", "B", "C")]
    [InlineData("B", "A", "A", "B", "C", "D")]
    public async Task A_task_can_be_moved_within_its_column(string task, string? after, params string[] expected)
    {
        var project = await TestProject.Create(app);
        var tasks = await AddTasks(project, 0, "A", "B", "C", "D");

        var response = await Move(project, tasks[task], await project.ColumnId(), after is null ? null : tasks[after]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expected, await project.Titles());
    }

    [Theory]
    [InlineData(null, "A", "X", "Y")]
    [InlineData("X", "X", "A", "Y")]
    [InlineData("Y", "X", "Y", "A")]
    public async Task A_task_can_be_moved_to_any_place_in_another_column(string? after, params string[] expected)
    {
        var project = await TestProject.Create(app);
        var moving = await project.AddTask("A");
        var tasks = await AddTasks(project, 1, "X", "Y");

        var response = await Move(project, moving, await project.ColumnId(1), after is null ? null : tasks[after]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await project.Titles(0));
        Assert.Equal(expected, await project.Titles(1));
    }

    [Fact]
    public async Task A_task_can_be_moved_to_an_empty_column()
    {
        var project = await TestProject.Create(app);

        await Move(project, await project.AddTask("A"), await project.ColumnId(2));

        Assert.Equal(["A"], await project.Titles(2));
    }

    [Fact]
    public async Task A_move_gives_a_new_version_and_changes_no_other_task()
    {
        var project = await TestProject.Create(app);
        var tasks = await AddTasks(project, 0, "A", "B");

        var moved = await (await Move(project, tasks["B"], await project.ColumnId())).Json();
        var movedAgain = await project.Owner.Send(HttpMethod.Put, $"{project.TaskUrl(tasks["B"])}/position", new
        {
            columnId = await project.ColumnId(1),
            version = moved.GetProperty("version"),
        });

        Assert.Equal(HttpStatusCode.OK, movedAgain.StatusCode);
        Assert.Equal((await movedAgain.Json()).GetProperty("version").GetInt32(), Version(await project.Open(tasks["B"])));
        Assert.Equal(Version(tasks["A"]), Version(await project.Open(tasks["A"])));
    }

    [Fact]
    public async Task Moving_a_task_that_has_changed_since_is_refused()
    {
        var project = await TestProject.Create(app);
        var task = await project.AddTask("A");
        await project.Owner.Send(HttpMethod.Put, project.TaskUrl(task), task.Form().With("title", "Changed"));

        var response = await Move(project, task, await project.ColumnId(1));

        await AssertBoardHasChanged(response);
        Assert.Equal(["Changed"], await project.Titles(0));
    }

    [Fact]
    public async Task Placing_a_task_after_one_that_is_no_longer_there_is_refused()
    {
        var project = await TestProject.Create(app);
        var tasks = await AddTasks(project, 0, "A", "B", "C");
        await Move(project, tasks["B"], await project.ColumnId(1));
        await project.Owner.Send(HttpMethod.Delete, project.TaskUrl(tasks["C"]));

        await AssertBoardHasChanged(await Move(project, tasks["A"], await project.ColumnId(0), tasks["B"]));
        await AssertBoardHasChanged(await Move(project, tasks["A"], await project.ColumnId(0), tasks["C"]));
        Assert.Equal(["A"], await project.Titles(0));
    }

    [Fact]
    public async Task A_task_cannot_be_moved_to_a_column_outside_its_project()
    {
        var project = await TestProject.Create(app);
        var other = await TestProject.Create(project.Workspace, "Other");
        var task = await project.AddTask("A");

        await AssertBoardHasChanged(await Move(project, task, await other.ColumnId()));

        Assert.Equal(["A"], await project.Titles());
        Assert.Empty(await other.Titles());
    }

    [Fact]
    public async Task When_two_people_move_a_task_at_once_exactly_one_succeeds()
    {
        var project = await TestProject.Create(app);
        var member = await project.Workspace.Add("Member");
        var (left, right) = (await project.ColumnId(1), await project.ColumnId(2));
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var task = await project.AddTask("A");

            var answers = await Task.WhenAll(Move(project, task, left), Move(project, task, right, by: member));

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Select(a => a.StatusCode).Order());
        }
    }

    [Fact]
    public async Task Moves_to_the_same_place_at_once_all_succeed_and_everyone_sees_one_order()
    {
        var project = await TestProject.Create(app);
        var viewer = await project.Workspace.Add("Viewer");
        var tasks = await AddTasks(project, 0, "A", "B", "C", "D", "E", "F");
        var done = await project.ColumnId(2);

        var answers = await Task.WhenAll(tasks.Values.Select(task => Move(project, task, done)));

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.OK, answer.StatusCode));
        var order = await project.Titles(2);
        Assert.Equal(tasks.Keys.Order(), order.Order());
        var seen = (await project.Board(viewer)).GetProperty("columns")[2].GetProperty("tasks").EnumerateArray();
        Assert.Equal(order, seen.Select(t => t.GetProperty("title").GetString()));
    }

    [Fact]
    public async Task Moving_a_task_while_its_new_column_is_deleted_never_loses_the_task()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var project = await TestProject.Create(app);
            var member = await project.Workspace.Add("Member");
            var task = await project.AddTask("A");
            var columnId = await project.ColumnId(1);

            var moving = Move(project, task, columnId, by: member);
            var deleting = project.Owner.Send(HttpMethod.Delete, $"{project.Url}/columns/{columnId}");
            var answers = (Moved: (await moving).StatusCode, Deleted: (await deleting).StatusCode);

            Assert.Contains(answers, new[]
            {
                (HttpStatusCode.OK, HttpStatusCode.Conflict),
                (HttpStatusCode.Conflict, HttpStatusCode.NoContent),
            });
            Assert.Equal(HttpStatusCode.OK, (await project.Owner.Send(HttpMethod.Get, project.TaskUrl(task))).StatusCode);
        }
    }

    private static async Task<Dictionary<string, JsonElement>> AddTasks(TestProject project, int column, params string[] titles)
    {
        var tasks = new Dictionary<string, JsonElement>();
        foreach (var title in titles)
        {
            tasks[title] = await project.AddTask(title, column);
        }

        return tasks;
    }

    private static Task<HttpResponseMessage> Move(
        TestProject project, JsonElement task, Guid columnId, JsonElement? after = null, Person? by = null) =>
        (by?.Browser ?? project.Owner).Send(
            HttpMethod.Put, $"{project.TaskUrl(task)}/position", new { columnId, afterTaskId = after?.Id(), version = Version(task) });

    private static int Version(JsonElement task) => task.GetProperty("version").GetInt32();

    private static async Task AssertBoardHasChanged(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("move it again", (await response.Json()).GetProperty("detail").GetString());
    }
}
