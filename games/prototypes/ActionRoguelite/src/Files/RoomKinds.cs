// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Halls;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The kinds of rooms, by their names in the files. Each is also a promise on the sign at the way there.</summary>
internal static class RoomKinds
{
    public const string Fight = "fight";
    public const string Treasure = "treasure";
    public const string Lost = "lost";
    public const string Visitor = "visitor";
    public const string Rest = "rest";
    public const string Hall = "hall";

    /// <summary>The mark of the rope that leads up into the village.</summary>
    public const string RopeMark = "rope";

    /// <summary>The mark of the bell in the hall.</summary>
    public const string BellMark = "bell";

    /// <summary>The marks with which a kind keeps its promise. A room needs exactly one tile with each of them.</summary>
    private static readonly Dictionary<string, string[]> Promises = new()
    {
        [Fight] = [],
        [Treasure] = [Treasure],
        [Lost] = [Lost],
        [Visitor] = [Visitor],
        [Rest] = [RopeMark],
        [Hall] = [RopeMark, BellMark, LandlordFight.LandlordName],
    };

    public static IReadOnlyCollection<string> All => Promises.Keys;

    /// <summary>All marks that keep a promise.</summary>
    public static IReadOnlyCollection<string> PromisedMarks { get; } = [.. Promises.Values.SelectMany(marks => marks).Distinct()];

    /// <summary>Gives the marks that a room of a kind needs.</summary>
    public static IReadOnlyList<string> GetPromise(string kind)
    {
        return Promises[kind];
    }

    /// <summary>Says whether enemies come in the rooms of a kind.</summary>
    public static bool HasEnemies(string kind)
    {
        return kind is Fight or Treasure or Lost;
    }
}
