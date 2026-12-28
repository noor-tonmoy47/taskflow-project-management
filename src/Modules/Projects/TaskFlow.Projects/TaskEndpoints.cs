using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskFlow.SharedKernel;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Projects;

public sealed record NewTask(Guid ColumnId, string? Title);

public sealed record TaskDetails(
    Guid Id, Guid ColumnId, string Title, string Description, Guid? AssigneeId, TaskPriority Priority, DateOnly? DueDate, string[] Labels,
    int Version);

/// <summary>Everything about a task that can be edited. Fields left out are cleared.</summary>
/// <param name="Version">The version the edit is based on. It is refused if the task has changed since.</param>
public sealed record TaskForm(
    string? Title, string? Description, Guid? AssigneeId, TaskPriority? Priority, DateOnly? DueDate, string[]? Labels, int Version)
{
    /// <summary>Labels without surrounding spaces, blanks or repeats. Case does not make a label different.</summary>
    internal string[] CleanLabels() =>
        [.. (Labels ?? []).Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)];

    internal Dictionary<string, string[]> Validate()
    {
        var errors = TaskEndpoints.ValidateTitle(Title);
        if (Description?.Length > TaskItem.MaxDescriptionLength)
        {
            errors["description"] = [$"Use at most {TaskItem.MaxDescriptionLength} characters."];
        }

        var labels = CleanLabels();
        if (labels.Length > TaskItem.MaxLabels)
        {
            errors["labels"] = [$"Use at most {TaskItem.MaxLabels} labels."];
        }
        else if (labels.Any(l => l.Length > TaskItem.MaxLabelLength))
        {
            errors["labels"] = [$"Use at most {TaskItem.MaxLabelLength} characters for a label."];
        }

        return errors;
    }
}

/// <summary>Where to put a task: in a column after another task, or first when there is none.</summary>
/// <param name="Version">The version the move is based on. It is refused if the task has changed since.</param>
public sealed record TaskPlace(Guid ColumnId, Guid? AfterTaskId, int Version);

public sealed record TaskVersion(int Version);

internal static class TaskEndpoints
{
    public static void Map(RouteGroupBuilder projects)
    {
        var tasks = projects.MapGroup($"/{{{ProjectAccess.RouteParameter}:guid}}/tasks").WithTags("Tasks");
        tasks.MapPost("", Create).WithName("CreateTask")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Member).RequireProject();
        tasks.MapGet("/{taskId:guid}", View).WithName("GetTask")
            .RequireWorkspaceRole(WorkspaceRole.Viewer).RequireProject(allowArchived: true);
        tasks.MapPut("/{taskId:guid}", Edit).WithName("EditTask")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Member).RequireProject();
        tasks.MapPut("/{taskId:guid}/position", Move).WithName("MoveTask")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Member).RequireProject();
        tasks.MapDelete("/{taskId:guid}", Delete).WithName("DeleteTask")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Member).RequireProject();
    }

    public static Dictionary<string, string[]> ValidateTitle(string? title) => title?.Trim() is { Length: > 0 and <= TaskItem.MaxTitleLength }
        ? []
        : new() { ["title"] = [$"Enter a title between 1 and {TaskItem.MaxTitleLength} characters."] };

    private static async Task<Results<Created<TaskDetails>, ValidationProblem, ProblemHttpResult>> Create(
        Guid workspaceId, Guid projectId, NewTask request, ProjectDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (ValidateTitle(request.Title) is { Count: > 0 } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        if (!await db.ColumnsOf(projectId).AnyAsync(c => c.Id == request.ColumnId, ct))
        {
            return ColumnIsGone();
        }

        var last = await db.Tasks.Where(t => t.ColumnId == request.ColumnId).MaxAsync(t => (string?)t.Position, ct);
        var task = new TaskItem
        {
            Id = Guid.CreateVersion7(),
            ColumnId = request.ColumnId,
            Title = request.Title!.Trim(),
            Position = PositionKey.Between(last, null),
            CreatedAt = clock.GetUtcNow(),
        };
        db.Add(task);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return ColumnIsGone(); // Deleted after the check above.
        }

        return TypedResults.Created($"/api/workspaces/{workspaceId}/projects/{projectId}/tasks/{task.Id}", Describe(task));
    }

    private static async Task<Results<Ok<TaskDetails>, NotFound>> View(
        Guid workspaceId, Guid projectId, Guid taskId, ProjectDbContext db, CancellationToken ct) =>
        await db.TasksOf(projectId).AsNoTracking().SingleOrDefaultAsync(t => t.Id == taskId, ct) is { } task
            ? TypedResults.Ok(Describe(task))
            : TypedResults.NotFound();

    private static async Task<Results<Ok<TaskDetails>, ValidationProblem, NotFound, ProblemHttpResult>> Edit(
        Guid workspaceId, Guid projectId, Guid taskId, TaskForm request, ProjectDbContext db, IWorkspaceAccess access, CancellationToken ct)
    {
        if (request.Validate() is { Count: > 0 } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        if (await db.TasksOf(projectId).SingleOrDefaultAsync(t => t.Id == taskId, ct) is not { } task)
        {
            return TypedResults.NotFound();
        }

        if (task.Version != request.Version)
        {
            return TaskHasChanged();
        }

        // Only a new assignee is checked, so the task of someone who left can still be edited.
        if (request.AssigneeId is { } assigneeId && assigneeId != task.AssigneeId
            && await access.GetRoleAsync(workspaceId, assigneeId, ct) is null)
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["assigneeId"] = ["Choose a member of this workspace."] });
        }

        task.Title = request.Title!.Trim();
        task.Description = request.Description ?? "";
        task.AssigneeId = request.AssigneeId;
        task.Priority = request.Priority ?? TaskPriority.Medium;
        task.DueDate = request.DueDate;
        task.Labels = request.CleanLabels();
        task.Version++;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskHasChanged(); // Saved or deleted by someone else after it was read above.
        }

        return TypedResults.Ok(Describe(task));
    }

    private static async Task<Results<Ok<TaskVersion>, NotFound, ProblemHttpResult>> Move(
        Guid workspaceId, Guid projectId, Guid taskId, TaskPlace request, ProjectDbContext db, CancellationToken ct)
    {
        if (await db.TasksOf(projectId).SingleOrDefaultAsync(t => t.Id == taskId, ct) is not { } task)
        {
            return TypedResults.NotFound();
        }

        var others = db.Tasks.Where(t => t.ColumnId == request.ColumnId && t.Id != taskId);
        if (task.Version != request.Version
            || !await db.ColumnsOf(projectId).AnyAsync(c => c.Id == request.ColumnId, ct)
            || await others.PositionAfterAsync(request.AfterTaskId, ct) is not { } position)
        {
            return BoardHasChanged();
        }

        task.ColumnId = request.ColumnId;
        task.Position = position;
        task.Version++;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e is DbUpdateConcurrencyException
            || e.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return BoardHasChanged(); // The task changed, or its new column was deleted, after the checks above.
        }

        return TypedResults.Ok(new TaskVersion(task.Version));
    }

    private static async Task<Results<NoContent, NotFound>> Delete(
        Guid workspaceId, Guid projectId, Guid taskId, ProjectDbContext db, CancellationToken ct)
    {
        var deleted = await db.TasksOf(projectId).Where(t => t.Id == taskId).ExecuteDeleteAsync(ct);
        return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    private static TaskDetails Describe(TaskItem task) => new(
        task.Id, task.ColumnId, task.Title, task.Description, task.AssigneeId, task.Priority, task.DueDate, task.Labels, task.Version);

    private static ProblemHttpResult TaskHasChanged() =>
        ProjectAccess.Conflict("Task has changed", "Someone else changed this task. Check the current version, then save again.");

    private static ProblemHttpResult BoardHasChanged() =>
        ProjectAccess.Conflict("Board has changed", "Someone else changed the board. Check where the task is now, then move it again.");

    private static ProblemHttpResult ColumnIsGone() =>
        ProjectAccess.Conflict("Column is gone", "Someone else deleted this column. Choose another one.");
}
