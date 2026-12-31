// 261230_code
// 261230_documentation
namespace Shvlchck.Finds;

/// <summary>Writes a list of things for the player, such as <c>2 x Apple, Key</c>.</summary>
public static class ThingWords
{
    /// <summary>Writes which things came or went.</summary>
    /// <param name="changes">What came or went.</param>
    /// <returns>The list, which is empty when nothing did.</returns>
    public static string Write(IEnumerable<ThingChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);

        return string.Join(", ", changes.Select(change => Write(change.Thing.Name, change.Count)));
    }

    /// <summary>Writes which things are carried.</summary>
    /// <param name="things">The things, such as from <see cref="CarriedThings.List"/>.</param>
    /// <returns>The list, which is empty when there are none.</returns>
    public static string Write(IEnumerable<CarriedThing> things)
    {
        ArgumentNullException.ThrowIfNull(things);

        return string.Join(", ", things.Select(thing => Write(thing.Thing.Name, thing.Count)));
    }

    /// <summary>Writes a thing with how many there are.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="count">How many there are. For things that went, it can be below 0.</param>
    /// <returns>Only the name for a single one.</returns>
    public static string Write(string name, int count)
    {
        return Math.Abs(count) > 1 ? $"{Math.Abs(count)} x {name}" : name;
    }
}
