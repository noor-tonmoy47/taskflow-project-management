using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskFlow.Identity.Contracts;
using TaskFlow.SharedKernel;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Workspaces;

/// <summary>Returned once, when the invitation is created. The token cannot be read again.</summary>
public sealed record NewInvitation(Guid Id, string Token, WorkspaceRole Role, DateTimeOffset ExpiresAt);

public sealed record InvitationSummary(Guid Id, WorkspaceRole Role, string CreatedBy, DateTimeOffset ExpiresAt);

public sealed record InvitationToken(string? Token);

/// <param name="WorkspaceName">Where the invitation leads.</param>
/// <param name="Role">The role it gives.</param>
/// <param name="InvitedBy">Who created it.</param>
/// <param name="JoinedWorkspaceId">Set when the person asking is already a member, so they can go straight there.</param>
public sealed record InvitationPreview(string WorkspaceName, WorkspaceRole Role, string InvitedBy, Guid? JoinedWorkspaceId);

internal static class InvitationEndpoints
{
    private const string UnknownPerson = "A former member";

    public static void Map(IEndpointRouteBuilder app)
    {
        var managed = app.MapGroup($"/api/workspaces/{{{WorkspaceAuthorization.RouteParameter}:guid}}/invitations").WithTags("Invitations")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        managed.MapGet("", List).WithName("ListInvitations").RequireWorkspaceRole(WorkspaceRole.Admin);
        managed.MapPost("", Create).WithName("CreateInvitation").RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin);
        managed.MapDelete("/{invitationId:guid}", Revoke).WithName("RevokeInvitation")
            .RequireAntiforgery().RequireWorkspaceRole(WorkspaceRole.Admin);

        // The token travels in the body, never in the address, so it stays out of logs and traces.
        var links = app.MapGroup("/api/invitations").WithTags("Invitations")
            .RequireAntiforgery()
            .ProducesProblem(StatusCodes.Status404NotFound);
        links.MapPost("/preview", Preview).WithName("PreviewInvitation")
            .RequireRateLimiting(EndpointConventions.AuthRateLimit)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        links.MapPost("/accept", Accept).WithName("AcceptInvitation")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<Ok<InvitationSummary[]>> List(
        Guid workspaceId, WorkspaceDbContext db, IUserDirectory directory, TimeProvider clock, CancellationToken ct)
    {
        var pending = await db.Invitations.AsNoTracking()
            .Where(i => i.WorkspaceId == workspaceId)
            .Where(Invitation.IsPending(clock.GetUtcNow()))
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(ct);
        var creators = await directory.FindAsync([.. pending.Select(i => i.CreatedBy).Distinct()], ct);
        return TypedResults.Ok(pending
            .Select(i => new InvitationSummary(i.Id, i.Role, creators.GetValueOrDefault(i.CreatedBy)?.DisplayName ?? UnknownPerson, i.ExpiresAt))
            .ToArray());
    }

    private static async Task<Results<Created<NewInvitation>, ValidationProblem, ForbidHttpResult>> Create(
        Guid workspaceId, RoleChoice request, HttpContext http, WorkspaceDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (request.Role is not { } role)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Choose a role."] });
        }

        var actor = http.WorkspaceMember();
        if (!RolePolicy.CanManage(actor.Role, role))
        {
            return TypedResults.Forbid();
        }

        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var now = clock.GetUtcNow();
        var invitation = new Invitation
        {
            Id = Guid.CreateVersion7(),
            WorkspaceId = workspaceId,
            Role = role,
            TokenHash = Invitation.Hash(token),
            CreatedBy = actor.UserId,
            CreatedAt = now,
            ExpiresAt = now + Invitation.Lifetime,
        };
        db.Add(invitation);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created(
            $"/api/workspaces/{workspaceId}/invitations/{invitation.Id}",
            new NewInvitation(invitation.Id, token, role, invitation.ExpiresAt));
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult>> Revoke(
        Guid workspaceId, Guid invitationId, HttpContext http, WorkspaceDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var actor = http.WorkspaceMember();
        var now = clock.GetUtcNow();
        var pending = db.Invitations.Where(i => i.Id == invitationId && i.WorkspaceId == workspaceId).Where(Invitation.IsPending(now));
        if (await pending.Select(i => (WorkspaceRole?)i.Role).SingleOrDefaultAsync(ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!RolePolicy.CanManage(actor.Role, role))
        {
            return TypedResults.Forbid();
        }

        // Matches nothing if the invitation was accepted a moment ago.
        var revoked = await pending.ExecuteUpdateAsync(set => set.SetProperty(i => i.RevokedAt, now), ct);
        return revoked == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    private static async Task<Results<Ok<InvitationPreview>, ProblemHttpResult>> Preview(
        InvitationToken request, ClaimsPrincipal user, WorkspaceDbContext db, IUserDirectory directory, TimeProvider clock,
        CancellationToken ct)
    {
        if (await Find(request, db, ct) is not { } invitation)
        {
            return NoLongerValid();
        }

        var isMember = user.FindUserId() is { } userId && await db.GetRoleAsync(invitation.WorkspaceId, userId, ct) is not null;
        var isPending = await db.Invitations.Where(i => i.Id == invitation.Id).AnyAsync(Invitation.IsPending(clock.GetUtcNow()), ct);
        if (!isMember && !isPending)
        {
            return NoLongerValid();
        }

        var name = await db.Workspaces.Where(w => w.Id == invitation.WorkspaceId).Select(w => w.Name).SingleOrDefaultAsync(ct);
        if (name is null)
        {
            return NoLongerValid(); // The workspace was deleted during this request.
        }

        var inviter = (await directory.FindAsync([invitation.CreatedBy], ct)).GetValueOrDefault(invitation.CreatedBy);
        return TypedResults.Ok(new InvitationPreview(
            name, invitation.Role, inviter?.DisplayName ?? UnknownPerson, isMember ? invitation.WorkspaceId : null));
    }

    private static async Task<Results<Ok<WorkspaceSummary>, ProblemHttpResult>> Accept(
        InvitationToken request, ClaimsPrincipal user, WorkspaceDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (await Find(request, db, ct) is not { } invitation)
        {
            return NoLongerValid();
        }

        var userId = user.UserId();
        if (await db.GetRoleAsync(invitation.WorkspaceId, userId, ct) is null)
        {
            await TryJoin(invitation, userId, db, clock.GetUtcNow(), ct);
        }

        // Looking the membership up again covers every way to be a member: before this request, by it,
        // or by another request from the same person at the same moment.
        var joined = await (
            from membership in db.Memberships
            where membership.WorkspaceId == invitation.WorkspaceId && membership.UserId == userId
            join workspace in db.Workspaces on membership.WorkspaceId equals workspace.Id
            select new WorkspaceSummary(workspace.Id, workspace.Name, membership.Role)).SingleOrDefaultAsync(ct);
        return joined is null ? NoLongerValid() : TypedResults.Ok(joined);
    }

    /// <summary>Uses up the invitation and adds the membership together, or does neither.</summary>
    private static async Task TryJoin(Invitation invitation, Guid userId, WorkspaceDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // When several people use one link at once, the row lock lets one through and the others then match nothing.
        var claimed = await db.Invitations.Where(i => i.Id == invitation.Id).Where(Invitation.IsPending(now))
            .ExecuteUpdateAsync(set => set.SetProperty(i => i.AcceptedAt, now).SetProperty(i => i.AcceptedBy, userId), ct);
        if (claimed == 0)
        {
            return;
        }

        db.Add(new Membership { WorkspaceId = invitation.WorkspaceId, UserId = userId, Role = invitation.Role, JoinedAt = now });
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The same person joined through another link at the same moment. Rolling back leaves this one unused.
        }
    }

    private static Task<Invitation?> Find(InvitationToken request, WorkspaceDbContext db, CancellationToken ct)
    {
        var hash = Invitation.Hash(request.Token ?? "");
        return db.Invitations.AsNoTracking().SingleOrDefaultAsync(i => i.TokenHash == hash, ct);
    }

    /// <summary>The same answer for unknown, used, revoked and expired links.</summary>
    private static ProblemHttpResult NoLongerValid() => TypedResults.Problem(
        title: "Invitation not valid",
        detail: "This invitation is no longer valid. Ask for a new link.",
        statusCode: StatusCodes.Status404NotFound);
}
