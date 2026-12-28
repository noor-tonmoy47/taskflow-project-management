using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TaskFlow.SharedKernel;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Projects;

public sealed record ProjectSummary(Guid Id, string Name, bool IsArchived);

public sealed record ProjectName(string? Name)
{
    internal Dictionary<string, string[]>? Validate() => Name?.Trim() is { Length: > 0 and <= Project.MaxNameLength }
        ? null
        : new() { ["name"] = [$"Enter a name between 1 and {Project.MaxNameLength} characters."] };
}

/// <summary>A project with everything its board shows. Columns and tasks are in display order.</summary>
public sealed record Board(Guid Id, string Name, bool IsArchived, BoardColumn[] Columns);

public sealed record BoardColumn(Guid Id, string Name, TaskCard[] Tasks);

public sealed record TaskCard(Guid Id, string Title, Guid? AssigneeId, TaskPriority Priority, DateOnly? DueDate, string[] Labels, int Version);

internal static class ProjectEndpoints
{
    private static readonly string[] DefaultColumns = ["To do", "In progress", "Done"];

    public static void Map(RouteGroupBuilder projects)
    {
        projects.MapGet("", List).WithName("ListProjects").RequireWorkspaceRole(WorkspaceRole.Viewer);
        projects.MapPost("", Create).WithName("CreateProject").RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin);

        var one = projects.MapGroup($"/{{{ProjectAccess.RouteParameter}:guid}}");
        one.MapGet("", View).WithName("GetBoard")
            .RequireWorkspaceRole(WorkspaceRole.Viewer).RequireProject(allowArchived: true);
        one.MapPatch("", Rename).WithName("RenameProject")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin).RequireProject();
        one.MapPost("/archive", Archive).WithName("ArchiveProject")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin).RequireProject(allowArchived: true);
        one.MapPost("/restore", Restore).WithName("RestoreProject")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin).RequireProject(allowArchived: true);
    }

    private static async Task<Ok<ProjectSummary[]>> List(Guid workspaceId, ProjectDbContext db, CancellationToken ct) =>
        TypedResults.Ok(await db.Projects.Where(p => p.WorkspaceId == workspaceId)
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new ProjectSummary(p.Id, p.Name, p.ArchivedAt != null))
            .ToArrayAsync(ct));

    private static async Task<Results<Created<ProjectSummary>, ValidationProblem>> Create(
        Guid workspaceId, ProjectName request, ProjectDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (request.Validate() is { } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var project = new Project
        {
            Id = Guid.CreateVersion7(),
            WorkspaceId = workspaceId,
            Name = request.Name!.Trim(),
            CreatedAt = clock.GetUtcNow(),
        };
        db.Add(project);

        string? position = null;
        foreach (var name in DefaultColumns)
        {
            position = PositionKey.Between(position, null);
            db.Add(new Column { Id = Guid.CreateVersion7(), ProjectId = project.Id, Name = name, Position = position });
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.Created(
            $"/api/workspaces/{workspaceId}/projects/{project.Id}", new ProjectSummary(project.Id, project.Name, IsArchived: false));
    }

    private static async Task<Ok<Board>> View(Guid workspaceId, Guid projectId, ProjectDbContext db, CancellationToken ct)
    {
        var project = await db.Projects.AsNoTracking().SingleAsync(p => p.Id == projectId, ct);
        var columns = await db.ColumnsOf(projectId).AsNoTracking().OrderBy(c => c.Position).ThenBy(c => c.Id).ToListAsync(ct);
        var tasks = await db.TasksOf(projectId).OrderBy(t => t.Position).ThenBy(t => t.Id)
            .Select(t => new
            {
                t.ColumnId,
                Card = new TaskCard(t.Id, t.Title, t.AssigneeId, t.Priority, t.DueDate, t.Labels, t.Version),
            })
            .ToListAsync(ct);

        var cards = tasks.ToLookup(t => t.ColumnId, t => t.Card);
        return TypedResults.Ok(new Board(
            projectId, project.Name, project.ArchivedAt is not null,
            [.. columns.Select(c => new BoardColumn(c.Id, c.Name, [.. cards[c.Id]]))]));
    }

    private static async Task<Results<NoContent, ValidationProblem>> Rename(
        Guid workspaceId, Guid projectId, ProjectName request, ProjectDbContext db, CancellationToken ct)
    {
        if (request.Validate() is { } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var name = request.Name!.Trim();
        await db.Projects.Where(p => p.Id == projectId).ExecuteUpdateAsync(set => set.SetProperty(p => p.Name, name), ct);
        return TypedResults.NoContent();
    }

    private static Task<NoContent> Archive(
        Guid workspaceId, Guid projectId, ProjectDbContext db, TimeProvider clock, CancellationToken ct) =>
        SetArchivedAt(projectId, clock.GetUtcNow(), db, ct);

    private static Task<NoContent> Restore(Guid workspaceId, Guid projectId, ProjectDbContext db, CancellationToken ct) =>
        SetArchivedAt(projectId, null, db, ct);

    private static async Task<NoContent> SetArchivedAt(Guid projectId, DateTimeOffset? time, ProjectDbContext db, CancellationToken ct)
    {
        await db.Projects.Where(p => p.Id == projectId).ExecuteUpdateAsync(set => set.SetProperty(p => p.ArchivedAt, time), ct);
        return TypedResults.NoContent();
    }
}
