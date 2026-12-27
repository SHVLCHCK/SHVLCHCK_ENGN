// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Commanding;

/// <summary>A command that was done in the last step, for the picture.</summary>
/// <param name="Command">The command.</param>
/// <param name="Way">The way that somebody went, or an empty list.</param>
/// <param name="Blow">What a blow did, or null.</param>
internal sealed record DoneCommand(BattleCommand Command, IReadOnlyList<GridPlace> Way, BlowResult? Blow);
