// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Numbers;

namespace Shvlchck.Games.ActionRoguelite.Bag;

/// <summary>Whoever holds the things that the page with the bag shows: the night in the tunnels, or her stay in the village.</summary>
internal interface IBagHolder
{
    Belongings Belongings { get; }

    /// <summary>Whether the storage chest is here.</summary>
    bool IsChestHere { get; }

    /// <summary>The files with what she has on now, for what a thing does.</summary>
    FightFiles Files { get; }

    int Health { get; }

    int MostHealth { get; }

    int BaseHearts { get; }

    int Bricks { get; }

    int KeptBricks { get; }

    /// <summary>Whether a thing can be laid on the ground.</summary>
    bool CanPutDown { get; }

    void CountWorn();

    IReadOnlyDictionary<string, NumberResult> CountNumbers(string? instead = null);

    IReadOnlyDictionary<string, NumberResult> CountNumbersWithout(string thing);

    MoveAnswer PutDown(SquarePlace square);

    /// <summary>Eats a honey cake, when she can.</summary>
    (bool Ate, CarryingNews News) TryEat();
}
