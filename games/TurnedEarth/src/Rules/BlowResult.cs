// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.Games.TurnedEarth.Rules;

/// <summary>Exactly what a blow does. The rules use the same answer for showing it before and for doing it.</summary>
/// <param name="HeartsFromBlow">How many hearts the blow itself takes away.</param>
/// <param name="HeartsFromPush">How many more are lost, because whoever is struck is pushed against something.</param>
/// <param name="IsOut">True when no hearts are left. Nobody who is out is pushed.</param>
/// <param name="PushedTo">Where whoever is struck stands afterwards, or null when they stay where they are.</param>
internal readonly record struct BlowResult(int HeartsFromBlow, int HeartsFromPush, bool IsOut, GridPlace? PushedTo)
{
    public int Hearts => HeartsFromBlow + HeartsFromPush;
}
