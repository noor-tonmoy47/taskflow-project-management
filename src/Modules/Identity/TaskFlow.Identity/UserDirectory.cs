using Microsoft.EntityFrameworkCore;
using TaskFlow.Identity.Contracts;

namespace TaskFlow.Identity;

internal sealed class UserDirectory(UserDbContext db) : IUserDirectory
{
    public async Task<IReadOnlyDictionary<Guid, UserSummary>> FindAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.ToSummary(), cancellationToken);
}
