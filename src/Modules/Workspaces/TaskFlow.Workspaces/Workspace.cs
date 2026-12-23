using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Workspaces;

internal sealed class Workspace
{
    public const int MaxNameLength = 80;

    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}

internal sealed class Membership
{
    public required Guid WorkspaceId { get; init; }
    public required Guid UserId { get; init; }
    public required WorkspaceRole Role { get; init; }
    public required DateTimeOffset JoinedAt { get; init; }
}

internal sealed class Invitation
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public required Guid Id { get; init; }
    public required Guid WorkspaceId { get; init; }
    public required WorkspaceRole Role { get; init; }

    /// <summary>The token itself is shown once and never stored.</summary>
    public required string TokenHash { get; init; }
    public required Guid CreatedBy { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public Guid? AcceptedBy { get; init; }
    public DateTimeOffset? AcceptedAt { get; init; }
    public DateTimeOffset? RevokedAt { get; init; }

    /// <summary>Invitations that can still be accepted.</summary>
    public static Expression<Func<Invitation, bool>> IsPending(DateTimeOffset now) =>
        invitation => invitation.AcceptedAt == null && invitation.RevokedAt == null && invitation.ExpiresAt > now;

    /// <summary>A plain hash is enough: the token is 256 random bits, so it cannot be guessed as a password can.</summary>
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
