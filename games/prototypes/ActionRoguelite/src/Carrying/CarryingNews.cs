// 261231_code
// 261231_documentation
namespace Shvlchck.Games.ActionRoguelite.Carrying;

/// <summary>What has just happened with her things, for a line on the screen and a sound.</summary>
internal enum CarryingNewsKind
{
    None,

    /// <summary>She picked something up.</summary>
    Took,

    /// <summary>The bag has no room for something.</summary>
    BagIsFull,

    /// <summary>She ate a honey cake.</summary>
    Ate,

    /// <summary>She wanted to eat, but there is no honey cake in the bag.</summary>
    NoCake,

    /// <summary>She wanted to eat, but has all her hearts.</summary>
    NotHungry,

    /// <summary>She wanted another tool, but there is none in the bag.</summary>
    NoOtherTool,

    /// <summary>She wanted another jar, but there is none in the bag.</summary>
    NoOtherJar,

    /// <summary>The player wanted to open the bag, but the room is not quiet.</summary>
    FightGoesOn,
}

/// <summary>One piece of news.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Thing">The thing that she took, or null.</param>
/// <param name="Count">How many of it.</param>
internal readonly record struct CarryingNews(CarryingNewsKind Kind, string? Thing = null, int Count = 0);
