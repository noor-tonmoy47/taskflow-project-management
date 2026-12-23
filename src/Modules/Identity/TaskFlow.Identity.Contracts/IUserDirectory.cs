namespace TaskFlow.Identity.Contracts;

/// <summary>Looks up people for other modules, which store only user IDs.</summary>
public interface IUserDirectory
{
    /// <summary>The users that exist, by ID. IDs without an account are left out.</summary>
    Task<IReadOnlyDictionary<Guid, UserSummary>> FindAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);
}
