using System.Text;

namespace TaskFlow.Projects;

/// <summary>
/// Text keys that keep columns and tasks in order. A key fits between any two others, so a move changes one row.
/// </summary>
internal static class PositionKey
{
    /// <summary>In the order that the "C" collation sorts them.</summary>
    private const string Digits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    /// <summary>
    /// A key that sorts after <paramref name="after"/> and before <paramref name="before"/>. Null means there is no neighbour
    /// on that side.
    /// </summary>
    public static string Between(string? after, string? before)
    {
        // Reads both keys as fractions, digit by digit, until there is room for a digit in the middle.
        // The result never ends in the lowest digit, because nothing could be placed before such a key.
        var key = new StringBuilder();
        for (var i = 0; ; i++)
        {
            var low = i < after?.Length ? Digits.IndexOf(after[i]) : 0;
            var high = before is null ? Digits.Length : Digits.IndexOf(before[i]);
            if (high - low > 1)
            {
                return key.Append(Digits[(low + high) / 2]).ToString();
            }

            key.Append(Digits[low]);
            if (high > low)
            {
                before = null; // The key is already lower, so from here only `after` limits it.
            }
        }
    }
}
