// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Commanding;

/// <summary>A command that was done, for the picture and the texts, with what the side that watches saw of it.</summary>
/// <param name="Command">The command.</param>
/// <param name="Way">
/// The way that somebody went or charged, with the first and the last place, or an empty list. Whoever is taken back has only these two.
/// </param>
/// <param name="Blow">What a blow did, or null.</param>
internal sealed record DoneCommand(BattleCommand Command, IReadOnlyList<GridPlace> Way, BlowResult? Blow)
{
    /// <summary>True for each place of the way that nobody of the watching side saw. It is empty when they saw all of it.</summary>
    public IReadOnlyList<bool> HiddenOnWay { get; init; } = [];

    /// <summary>Whoever did it, as they were before, or null when the watching side did not see them.</summary>
    public SeenPiece? Actor { get; init; }

    /// <summary>Whoever was struck, fed or whistled for, as they were before, or null when the watching side did not see them.</summary>
    public SeenPiece? Target { get; init; }

    /// <summary>False when the watching side saw nothing of it. Then nothing may tell that it happened.</summary>
    public bool IsSeen { get; init; } = true;

    /// <summary>Says whether the watching side did not see a place of the way.</summary>
    /// <param name="index">The number of the place in <see cref="Way"/>.</param>
    public bool IsHidden(int index)
    {
        return HiddenOnWay.Count > 0 && HiddenOnWay[index];
    }
}
