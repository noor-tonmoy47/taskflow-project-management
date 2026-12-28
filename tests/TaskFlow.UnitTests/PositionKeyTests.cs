using TaskFlow.Projects;

namespace TaskFlow.UnitTests;

public class PositionKeyTests
{
    [Fact]
    public void A_key_fits_before_after_and_between_others()
    {
        var middle = PositionKey.Between(null, null);
        var first = PositionKey.Between(null, middle);
        var last = PositionKey.Between(middle, null);
        var inner = PositionKey.Between(first, middle);

        AssertAscending([first, inner, middle, last]);
    }

    [Theory]
    [InlineData("A", "B")]
    [InlineData("A", "A1")]
    [InlineData("A", "A01")]
    [InlineData("Az", "B")]
    [InlineData("Azz", "B1")]
    [InlineData(null, "1")]
    [InlineData(null, "001")]
    [InlineData("z", null)]
    [InlineData("zzz", null)]
    public void A_key_fits_between_the_closest_neighbours(string? after, string? before)
    {
        AssertAscending([after ?? "", PositionKey.Between(after, before), before ?? "~"]);
    }

    [Fact]
    public void Any_order_of_inserts_keeps_the_list_sorted()
    {
        var random = new Random(20261228);
        List<string> keys = [];
        for (var i = 0; i < 5_000; i++)
        {
            var index = random.Next(keys.Count + 1);
            keys.Insert(index, PositionKey.Between(
                index == 0 ? null : keys[index - 1],
                index == keys.Count ? null : keys[index]));
        }

        AssertAscending(keys);
    }

    [Fact]
    public void Inserting_repeatedly_in_one_place_never_runs_out_of_room()
    {
        var (low, high) = (PositionKey.Between(null, null), PositionKey.Between(PositionKey.Between(null, null), null));
        for (var i = 0; i < 500; i++)
        {
            var key = PositionKey.Between(low, high);
            AssertAscending([low, key, high]);
            (low, high) = i % 2 == 0 ? (key, high) : (low, key);
        }
    }

    /// <summary>Compares by character code, as the database does with the "C" collation.</summary>
    private static void AssertAscending(IReadOnlyList<string> keys)
    {
        for (var i = 1; i < keys.Count; i++)
        {
            Assert.True(string.CompareOrdinal(keys[i - 1], keys[i]) < 0, $"'{keys[i - 1]}' must sort before '{keys[i]}'");
        }
    }
}
