// 261230_code
// 261230_documentation
using Shvlchck.TileMaps;

namespace Shvlchck.Finds;

/// <summary>A chest or a door on a map.</summary>
/// <param name="Name">Its name in <c>finds.json</c>, which is also the mark of its tiles.</param>
/// <param name="IsDoor">Whether it is a door.</param>
/// <param name="Lock">What the file says about what it asks for. It is a <see cref="ChestEntry"/> or a <see cref="DoorEntry"/>.</param>
/// <param name="Tiles">The tiles that have the mark, in reading order. A chest has one.</param>
public sealed record ChestOrDoor(string Name, bool IsDoor, LockEntry Lock, IReadOnlyList<TileMark> Tiles);

/// <summary>What happened when something was asked to open.</summary>
public enum OpeningOutcome
{
    /// <summary>It is open now, and a chest gave what it held.</summary>
    Opened,

    /// <summary>It stays shut, because a thing or a fact is missing.</summary>
    Locked,

    /// <summary>It was open before, so a chest is empty.</summary>
    AlreadyOpen,
}

/// <summary>What happened at a chest or a door.</summary>
/// <param name="Opened">The chest or the door.</param>
/// <param name="Outcome">What happened.</param>
/// <param name="Things">What came and went: what a chest held, and a key that was used up.</param>
/// <param name="MissingThing">The thing that is needed and not carried, or null.</param>
/// <param name="MissingFact">The first fact that is needed and not set, or null.</param>
public sealed record Opening(
    ChestOrDoor Opened, OpeningOutcome Outcome, IReadOnlyList<ThingChange> Things, string? MissingThing = null, string? MissingFact = null);
