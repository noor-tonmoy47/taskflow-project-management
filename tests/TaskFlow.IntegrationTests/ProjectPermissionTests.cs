namespace TaskFlow.IntegrationTests;

/// <summary>The rows of the roles table about projects, columns and tasks.</summary>
public class ProjectPermissionTests(TaskFlowApp app)
{
    private static readonly string[] Everyone = ["Owner", "Admin", "Member", "Viewer"];
    private static readonly string[] Contributors = ["Owner", "Admin", "Member"];
    private static readonly string[] Managers = ["Owner", "Admin"];

    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["view projects"] = Everyone,
        ["view board"] = Everyone,
        ["view task"] = Everyone,
        ["create task"] = Contributors,
        ["edit task"] = Contributors,
        ["move task"] = Contributors,
        ["delete task"] = Contributors,
        ["create project"] = Managers,
        ["rename project"] = Managers,
        ["archive project"] = Managers,
        ["restore project"] = Managers,
        ["add column"] = Managers,
        ["rename column"] = Managers,
        ["move column"] = Managers,
        ["delete column"] = Managers,
    };

    public static TheoryData<string, string> EveryCell() => RolesTable.EveryCell(Allowed);

    [Theory]
    [MemberData(nameof(EveryCell))]
    public async Task The_roles_table_is_enforced(string action, string role)
    {
        var project = await TestProject.Create(app);
        var actor = await project.Workspace.PersonAs(role);
        var request = await Prepare(project, action);

        var response = await actor.Browser.Send(request.Method, request.Url, request.Body);

        RolesTable.AssertAnswer(role, Allowed[action], response);
    }

    private static async Task<(HttpMethod Method, string Url, object? Body)> Prepare(TestProject p, string action)
    {
        var column = $"{p.Url}/columns/{await p.ColumnId()}";
        switch (action)
        {
            case "view projects": return (HttpMethod.Get, $"{p.Workspace.Url}/projects", null);
            case "view board": return (HttpMethod.Get, p.Url, null);
            case "view task": return (HttpMethod.Get, p.TaskUrl(await p.AddTask()), null);
            case "create task": return (HttpMethod.Post, $"{p.Url}/tasks", new { columnId = await p.ColumnId(), title = "Test" });
            case "edit task":
                var task = await p.AddTask();
                return (HttpMethod.Put, p.TaskUrl(task), task.Form());
            case "move task":
                return (HttpMethod.Put, $"{p.TaskUrl(await p.AddTask())}/position", new { columnId = await p.ColumnId(1), version = 1 });
            case "delete task": return (HttpMethod.Delete, p.TaskUrl(await p.AddTask()), null);
            case "create project": return (HttpMethod.Post, $"{p.Workspace.Url}/projects", new { name = "Gemini" });
            case "rename project": return (HttpMethod.Patch, p.Url, new { name = "Gemini" });
            case "archive project": return (HttpMethod.Post, $"{p.Url}/archive", null);
            case "restore project": return (HttpMethod.Post, $"{p.Url}/restore", null);
            case "add column": return (HttpMethod.Post, $"{p.Url}/columns", new { name = "Review" });
            case "rename column": return (HttpMethod.Patch, column, new { name = "Review" });
            case "move column": return (HttpMethod.Put, $"{column}/position", new { afterColumnId = await p.ColumnId(1) });
            case "delete column": return (HttpMethod.Delete, column, null);
            default: throw new ArgumentException(action);
        }
    }
}
