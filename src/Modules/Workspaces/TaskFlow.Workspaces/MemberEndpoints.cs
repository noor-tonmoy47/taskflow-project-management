using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Identity.Contracts;
using TaskFlow.SharedKernel;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Workspaces;

public sealed record MemberSummary(Guid UserId, string DisplayName, string Email, WorkspaceRole Role);

public sealed record RoleChoice(WorkspaceRole? Role);

internal static class MemberEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var members = app.MapGroup($"/api/workspaces/{{{WorkspaceAuthorization.RouteParameter}:guid}}/members").WithTags("Members")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        members.MapGet("", List).WithName("ListMembers").RequireWorkspaceRole(WorkspaceRole.Viewer);
        members.MapPut("/{userId:guid}/role", ChangeRole).WithName("ChangeMemberRole")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin)
            .ProducesProblem(StatusCodes.Status409Conflict);
        members.MapDelete("/{userId:guid}", Remove).WithName("RemoveMember")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Viewer) // Everyone may remove themselves.
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Ok<MemberSummary[]>> List(
        Guid workspaceId, WorkspaceDbContext db, IUserDirectory directory, CancellationToken ct)
    {
        var memberships = await db.Memberships.AsNoTracking().Where(m => m.WorkspaceId == workspaceId).ToListAsync(ct);
        var users = await directory.FindAsync([.. memberships.Select(m => m.UserId)], ct);
        return TypedResults.Ok(memberships
            .Where(m => users.ContainsKey(m.UserId))
            .Select(m => new MemberSummary(m.UserId, users[m.UserId].DisplayName, users[m.UserId].Email, m.Role))
            .OrderByDescending(m => m.Role).ThenBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray());
    }

    private static async Task<Results<NoContent, ValidationProblem, NotFound, ForbidHttpResult, ProblemHttpResult>> ChangeRole(
        Guid workspaceId, Guid userId, RoleChoice request, HttpContext http, IWorkspaceAccess access, WorkspaceDbContext db, TimeProvider clock,
        CancellationToken ct)
    {
        if (request.Role is not { } newRole)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Choose a role."] });
        }

        var actor = http.WorkspaceMember();
        if (await access.GetRoleAsync(workspaceId, userId, ct) is not { } currentRole)
        {
            return TypedResults.NotFound();
        }

        if (!RolePolicy.CanManage(actor.Role, currentRole) || !RolePolicy.CanManage(actor.Role, newRole))
        {
            return TypedResults.Forbid();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var changed = await WithRole(db, workspaceId, userId, currentRole)
            .ExecuteUpdateAsync(set => set.SetProperty(m => m.Role, newRole), ct);
        if (changed == 0)
        {
            return RoleHasChanged();
        }

        if (newRole < WorkspaceRole.Admin)
        {
            await RevokeInvitationsBy(userId, workspaceId, db, clock, ct);
        }

        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult, ProblemHttpResult>> Remove(
        Guid workspaceId, Guid userId, HttpContext http, IWorkspaceAccess access, WorkspaceDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var actor = http.WorkspaceMember();
        if (await access.GetRoleAsync(workspaceId, userId, ct) is not { } currentRole)
        {
            return TypedResults.NotFound();
        }

        // The Owner cannot leave, because a workspace must always have one.
        var isLeaving = userId == actor.UserId && currentRole != WorkspaceRole.Owner;
        if (!isLeaving && !RolePolicy.CanManage(actor.Role, currentRole))
        {
            return TypedResults.Forbid();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (await WithRole(db, workspaceId, userId, currentRole).ExecuteDeleteAsync(ct) == 0)
        {
            return RoleHasChanged();
        }

        await RevokeInvitationsBy(userId, workspaceId, db, clock, ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    /// <summary>Matches only while the role is the one permission was checked against, so a simultaneous change is not overruled.</summary>
    private static IQueryable<Membership> WithRole(WorkspaceDbContext db, Guid workspaceId, Guid userId, WorkspaceRole role) =>
        db.Memberships.Where(m => m.WorkspaceId == workspaceId && m.UserId == userId && m.Role == role);

    /// <summary>Stops a former Admin from returning, or bringing others in, with a link they kept.</summary>
    private static Task<int> RevokeInvitationsBy(
        Guid userId, Guid workspaceId, WorkspaceDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return db.Invitations.Where(i => i.WorkspaceId == workspaceId && i.CreatedBy == userId)
            .Where(Invitation.IsPending(now))
            .ExecuteUpdateAsync(set => set.SetProperty(i => i.RevokedAt, now), ct);
    }

    private static ProblemHttpResult RoleHasChanged() => TypedResults.Problem(
        title: "This person's role has changed",
        detail: "Someone else changed this person's role. Check the member list and try again.",
        statusCode: StatusCodes.Status409Conflict);
}
