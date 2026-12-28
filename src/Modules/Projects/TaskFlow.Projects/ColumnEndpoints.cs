using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskFlow.SharedKernel;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Projects;

public sealed record ColumnSummary(Guid Id, string Name);

public sealed record ColumnName(string? Name)
{
    internal Dictionary<string, string[]>? Validate() => Name?.Trim() is { Length: > 0 and <= Column.MaxNameLength }
        ? null
        : new() { ["name"] = [$"Enter a name between 1 and {Column.MaxNameLength} characters."] };
}

/// <summary>Where to put a column: after another one, or first when there is none.</summary>
public sealed record ColumnPlace(Guid? AfterColumnId);

internal static class ColumnEndpoints
{
    public static void Map(RouteGroupBuilder projects)
    {
        var columns = projects.MapGroup($"/{{{ProjectAccess.RouteParameter}:guid}}/columns");
        columns.MapPost("", Add).WithName("AddColumn")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin).RequireProject();
        columns.MapPatch("/{columnId:guid}", Rename).WithName("RenameColumn")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin).RequireProject();
        columns.MapPut("/{columnId:guid}/position", Move).WithName("MoveColumn")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin).RequireProject();
        columns.MapDelete("/{columnId:guid}", Delete).WithName("DeleteColumn")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin).RequireProject();
    }

    private static async Task<Results<Created<ColumnSummary>, ValidationProblem>> Add(
        Guid workspaceId, Guid projectId, ColumnName request, ProjectDbContext db, CancellationToken ct)
    {
        if (request.Validate() is { } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var last = await db.ColumnsOf(projectId).MaxAsync(c => (string?)c.Position, ct);
        var column = new Column
        {
            Id = Guid.CreateVersion7(),
            ProjectId = projectId,
            Name = request.Name!.Trim(),
            Position = PositionKey.Between(last, null),
        };
        db.Add(column);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created(
            $"/api/workspaces/{workspaceId}/projects/{projectId}/columns/{column.Id}", new ColumnSummary(column.Id, column.Name));
    }

    private static async Task<Results<NoContent, ValidationProblem, NotFound>> Rename(
        Guid workspaceId, Guid projectId, Guid columnId, ColumnName request, ProjectDbContext db, CancellationToken ct)
    {
        if (request.Validate() is { } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var name = request.Name!.Trim();
        var renamed = await db.ColumnsOf(projectId).Where(c => c.Id == columnId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Name, name), ct);
        return renamed == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Move(
        Guid workspaceId, Guid projectId, Guid columnId, ColumnPlace request, ProjectDbContext db, CancellationToken ct)
    {
        var others = db.ColumnsOf(projectId).Where(c => c.Id != columnId);
        string? after = null;
        if (request.AfterColumnId is { } afterId)
        {
            after = await others.Where(c => c.Id == afterId).Select(c => c.Position).SingleOrDefaultAsync(ct);
            if (after is null)
            {
                return ProjectAccess.Conflict("The columns have changed", "Someone else changed the columns. Check their order and try again.");
            }
        }

        var before = await others.Where(c => after == null || string.Compare(c.Position, after) > 0)
            .MinAsync(c => (string?)c.Position, ct);
        var position = PositionKey.Between(after, before);
        var moved = await db.ColumnsOf(projectId).Where(c => c.Id == columnId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Position, position), ct);
        return moved == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Delete(
        Guid workspaceId, Guid projectId, Guid columnId, ProjectDbContext db, CancellationToken ct)
    {
        try
        {
            var deleted = await db.ColumnsOf(projectId).Where(c => c.Id == columnId).ExecuteDeleteAsync(ct);
            return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.RestrictViolation)
        {
            return ProjectAccess.Conflict("Column is not empty", "This column still has tasks. Move or delete them first.");
        }
    }
}
