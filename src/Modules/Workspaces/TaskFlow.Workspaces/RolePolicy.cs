using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Workspaces;

/// <summary>Who may manage whom.</summary>
internal static class RolePolicy
{
    /// <summary>
    /// Whether <paramref name="actor"/> may add, change or remove people with <paramref name="role"/>, or give it to someone.
    /// Owners and Admins manage the roles below their own.
    /// </summary>
    public static bool CanManage(WorkspaceRole actor, WorkspaceRole role) => actor >= WorkspaceRole.Admin && role < actor;
}
