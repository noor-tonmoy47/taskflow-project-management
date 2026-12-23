using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TaskFlow.SharedKernel;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Workspaces;

/// <summary>A workspace as one of its members sees it.</summary>
public sealed record WorkspaceSummary(Guid Id, string Name, WorkspaceRole Role);

public sealed record WorkspaceName(string? Name)
{
    internal Dictionary<string, string[]>? Validate() => Name?.Trim() is { Length: > 0 and <= Workspace.MaxNameLength }
        ? null
        : new() { ["name"] = [$"Enter a name between 1 and {Workspace.MaxNameLength} characters."] };
}

internal static class WorkspaceEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var workspaces = app.MapGroup("/api/workspaces").WithTags("Workspaces")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        workspaces.MapGet("", List).WithName("ListWorkspaces");
        workspaces.MapPost("", Create).WithName("CreateWorkspace").RequireAntiforgery();

        var one = workspaces.MapGroup($"/{{{WorkspaceAuthorization.RouteParameter}:guid}}")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        one.MapGet("", View).WithName("GetWorkspace").RequireWorkspaceRole(WorkspaceRole.Viewer);
        one.MapPatch("", Rename).WithName("RenameWorkspace").RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin);
        one.MapDelete("", Delete).WithName("DeleteWorkspace").RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Owner);
    }

    private static async Task<Ok<WorkspaceSummary[]>> List(ClaimsPrincipal user, WorkspaceDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        return TypedResults.Ok(await (
            from membership in db.Memberships
            where membership.UserId == userId
            join workspace in db.Workspaces on membership.WorkspaceId equals workspace.Id
            orderby workspace.Name, workspace.Id
            select new WorkspaceSummary(workspace.Id, workspace.Name, membership.Role)).ToArrayAsync(ct));
    }

    private static async Task<Results<Created<WorkspaceSummary>, ValidationProblem>> Create(
        WorkspaceName request, ClaimsPrincipal user, WorkspaceDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (request.Validate() is { } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var now = clock.GetUtcNow();
        var workspace = new Workspace { Id = Guid.CreateVersion7(), Name = request.Name!.Trim(), CreatedAt = now };
        db.Add(workspace);
        db.Add(new Membership { WorkspaceId = workspace.Id, UserId = user.UserId(), Role = WorkspaceRole.Owner, JoinedAt = now });
        await db.SaveChangesAsync(ct);
        return TypedResults.Created(
            $"/api/workspaces/{workspace.Id}", new WorkspaceSummary(workspace.Id, workspace.Name, WorkspaceRole.Owner));
    }

    private static async Task<Results<Ok<WorkspaceSummary>, NotFound>> View(
        Guid workspaceId, HttpContext http, WorkspaceDbContext db, CancellationToken ct)
    {
        var member = http.WorkspaceMember();
        var name = await db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Name).SingleOrDefaultAsync(ct);
        return name is null ? TypedResults.NotFound() : TypedResults.Ok(new WorkspaceSummary(workspaceId, name, member.Role));
    }

    private static async Task<Results<Ok<WorkspaceSummary>, ValidationProblem, NotFound>> Rename(
        Guid workspaceId, WorkspaceName request, HttpContext http, WorkspaceDbContext db, CancellationToken ct)
    {
        if (request.Validate() is { } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var member = http.WorkspaceMember();
        var name = request.Name!.Trim();
        var renamed = await db.Workspaces.Where(w => w.Id == workspaceId)
            .ExecuteUpdateAsync(set => set.SetProperty(w => w.Name, name), ct);
        return renamed == 0 ? TypedResults.NotFound() : TypedResults.Ok(new WorkspaceSummary(workspaceId, name, member.Role));
    }

    /// <summary>Memberships and invitations go with the workspace, through cascading foreign keys.</summary>
    private static async Task<NoContent> Delete(Guid workspaceId, WorkspaceDbContext db, CancellationToken ct)
    {
        await db.Workspaces.Where(w => w.Id == workspaceId).ExecuteDeleteAsync(ct);
        return TypedResults.NoContent();
    }
}
