using System.Net;
using System.Text.Json;

namespace TaskFlow.IntegrationTests;

public class TaskTests(TaskFlowApp app)
{
    [Fact]
    public async Task A_new_task_needs_only_a_title_and_goes_to_the_bottom_of_its_column()
    {
        var project = await TestProject.Create(app);
        await project.AddTask("First");

        var task = await project.Open(await project.AddTask("  Second  "));

        Assert.Equal(["First", "Second"], await project.Titles());
        Assert.Equal("", task.GetProperty("description").GetString());
        Assert.Equal(JsonValueKind.Null, task.GetProperty("assigneeId").ValueKind);
        Assert.Equal("Medium", task.GetProperty("priority").GetString());
        Assert.Equal(JsonValueKind.Null, task.GetProperty("dueDate").ValueKind);
        Assert.Empty(task.GetProperty("labels").EnumerateArray());
    }

    [Fact]
    public async Task Every_field_can_be_edited()
    {
        var project = await TestProject.Create(app);
        var member = await project.Workspace.Add("Member");
        var task = await project.AddTask();

        var saved = await project.Owner.Send(HttpMethod.Put, project.TaskUrl(task), new
        {
            title = "Book the venue",
            description = "Room for 40",
            assigneeId = member.Id,
            priority = "High",
            dueDate = "2027-01-15",
            labels = new[] { "events", "urgent" },
            version = task.GetProperty("version"),
        });

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var card = Assert.Single((await project.Columns())[0].GetProperty("tasks").EnumerateArray());
        var details = await project.Open(task);
        foreach (var seen in new[] { card, details })
        {
            Assert.Equal("Book the venue", seen.GetProperty("title").GetString());
            Assert.Equal(member.Id, seen.GetProperty("assigneeId").GetGuid());
            Assert.Equal("High", seen.GetProperty("priority").GetString());
            Assert.Equal("2027-01-15", seen.GetProperty("dueDate").GetString());
            Assert.Equal(["events", "urgent"], seen.GetProperty("labels").EnumerateArray().Select(l => l.GetString()));
        }

        Assert.Equal("Room for 40", details.GetProperty("description").GetString());
    }

    [Fact]
    public async Task Optional_fields_can_be_cleared()
    {
        var project = await TestProject.Create(app);
        var task = await project.AddTask();
        var filled = await (await project.Owner.Send(HttpMethod.Put, project.TaskUrl(task), task.Form()
            .With("description", "Text").With("assigneeId", project.Workspace.Owner.Id).With("dueDate", "2027-01-15").With("labels", new[] { "a" }))).Json();

        var response = await project.Owner.Send(
            HttpMethod.Put, project.TaskUrl(task), new { title = "Only a title", version = filled.GetProperty("version") });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var details = await project.Open(task);
        Assert.Equal("", details.GetProperty("description").GetString());
        Assert.Equal(JsonValueKind.Null, details.GetProperty("assigneeId").ValueKind);
        Assert.Equal(JsonValueKind.Null, details.GetProperty("dueDate").ValueKind);
        Assert.Empty(details.GetProperty("labels").EnumerateArray());
    }

    public static TheoryData<string, object?, string> InvalidFields() => new()
    {
        { "title", null, "between 1 and 200 characters" },
        { "title", "  ", "between 1 and 200 characters" },
        { "title", new string('x', 201), "between 1 and 200 characters" },
        { "description", new string('x', 5_001), "at most 5000 characters" },
        { "labels", new[] { new string('x', 31) }, "at most 30 characters" },
        { "labels", Enumerable.Range(1, 11).Select(i => $"label {i}").ToArray(), "at most 10 labels" },
        { "assigneeId", Guid.NewGuid(), "member of this workspace" },
    };

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public async Task An_invalid_field_is_rejected_with_a_reason(string field, object? value, string reason)
    {
        var project = await TestProject.Create(app);
        var task = await project.AddTask();

        var response = await project.Owner.Send(HttpMethod.Put, project.TaskUrl(task), task.Form().With(field, value));

        Assert.Contains(reason, await response.FieldError(field));
    }

    [Fact]
    public async Task A_new_task_without_a_title_is_rejected()
    {
        var project = await TestProject.Create(app);

        var response = await project.Owner.Send(
            HttpMethod.Post, $"{project.Url}/tasks", new { columnId = await project.ColumnId(), title = " " });

        Assert.Contains("between 1 and 200 characters", await response.FieldError("title"));
    }

    [Fact]
    public async Task Labels_are_trimmed_and_repeats_are_dropped()
    {
        var project = await TestProject.Create(app);
        var task = await project.AddTask();

        await project.Owner.Send(
            HttpMethod.Put, project.TaskUrl(task), task.Form().With("labels", new[] { " Bug ", "bug", "", "Design" }));

        var labels = (await project.Open(task)).GetProperty("labels").EnumerateArray().Select(l => l.GetString());
        Assert.Equal(["Bug", "Design"], labels);
    }

    [Fact]
    public async Task Someone_outside_the_workspace_cannot_be_assigned()
    {
        var project = await TestProject.Create(app);
        var task = await project.AddTask();
        var outsider = await project.Workspace.PersonAs("Outsider");

        var response = await project.Owner.Send(
            HttpMethod.Put, project.TaskUrl(task), task.Form().With("assigneeId", outsider.Id));

        Assert.Contains("member of this workspace", await response.FieldError("assigneeId"));
    }

    [Fact]
    public async Task A_task_of_someone_who_left_can_still_be_edited()
    {
        var project = await TestProject.Create(app);
        var member = await project.Workspace.Add("Member");
        var task = await project.AddTask();
        var assigned = await (await project.Owner.Send(
            HttpMethod.Put, project.TaskUrl(task), task.Form().With("assigneeId", member.Id))).Json();
        await project.Owner.Send(HttpMethod.Delete, $"{project.Workspace.Url}/members/{member.Id}");

        var response = await project.Owner.Send(
            HttpMethod.Put, project.TaskUrl(task), assigned.Form().With("title", "Hand this over"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(member.Id, (await project.Open(task)).GetProperty("assigneeId").GetGuid());
    }

    [Fact]
    public async Task Saving_over_a_newer_version_is_refused_and_keeps_the_newer_one()
    {
        var project = await TestProject.Create(app);
        var opened = await project.AddTask();
        var saved = await project.Owner.Send(HttpMethod.Put, project.TaskUrl(opened), opened.Form().With("title", "Newer"));

        var stale = await project.Owner.Send(HttpMethod.Put, project.TaskUrl(opened), opened.Form().With("title", "Older"));

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var current = await project.Open(opened);
        Assert.Equal("Newer", current.GetProperty("title").GetString());
        Assert.Equal((await saved.Json()).GetProperty("version").GetInt32(), current.GetProperty("version").GetInt32());
        Assert.True(current.GetProperty("version").GetInt32() > opened.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task When_two_people_save_at_once_exactly_one_succeeds()
    {
        var project = await TestProject.Create(app);
        var member = await project.Workspace.Add("Member");
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var task = await project.AddTask();

            var answers = await Task.WhenAll(
                project.Owner.Send(HttpMethod.Put, project.TaskUrl(task), task.Form().With("title", "Owner's")),
                member.Browser.Send(HttpMethod.Put, project.TaskUrl(task), task.Form().With("title", "Member's")));

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Select(a => a.StatusCode).Order());
        }
    }

    [Fact]
    public async Task A_deleted_task_is_gone()
    {
        var project = await TestProject.Create(app);
        var task = await project.AddTask();

        var deleted = await project.Owner.Send(HttpMethod.Delete, project.TaskUrl(task));

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty(await project.Titles());
        foreach (var method in new[] { HttpMethod.Get, HttpMethod.Put, HttpMethod.Delete })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await project.Owner.Send(method, project.TaskUrl(task), task.Form())).StatusCode);
        }
    }
}
