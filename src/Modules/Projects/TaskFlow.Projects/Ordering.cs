using Microsoft.EntityFrameworkCore;

namespace TaskFlow.Projects;

/// <summary>Something that people arrange by hand. Lists sort by position, then by ID.</summary>
internal interface IOrdered
{
    Guid Id { get; }

    /// <summary>See <see cref="PositionKey"/>.</summary>
    string Position { get; }
}

internal static class Ordering
{
    /// <summary>
    /// The position right after one of <paramref name="others"/>, or first when <paramref name="afterId"/> is null.
    /// Null when that item is no longer among them.
    /// </summary>
    public static async Task<string?> PositionAfterAsync<T>(this IQueryable<T> others, Guid? afterId, CancellationToken ct)
        where T : class, IOrdered
    {
        string? after = null;
        if (afterId is not null)
        {
            after = await others.Where(o => o.Id == afterId).Select(o => o.Position).SingleOrDefaultAsync(ct);
            if (after is null)
            {
                return null;
            }
        }

        var before = await others.Where(o => after == null || string.Compare(o.Position, after) > 0)
            .MinAsync(o => (string?)o.Position, ct);
        return PositionKey.Between(after, before);
    }
}
