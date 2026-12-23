namespace TaskFlow.Workspaces.Contracts;

public interface IWorkspaceAccess
{
    /// <summary>The user's current role, or null when they are not a member or the workspace does not exist.</summary>
    Task<WorkspaceRole?> GetRoleAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
}
