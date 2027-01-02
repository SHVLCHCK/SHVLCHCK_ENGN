// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>A target as one number, so that a list of targets makes no garbage: a card has its own number, and a player one below all cards.</summary>
internal static class TargetNumber
{
    public const int None = MatchState.NoCard;

    public static int OfPlayer(int side)
    {
        return None - 1 - side;
    }

    public static bool IsPlayer(int target)
    {
        return target < None;
    }

    public static int GetPlayer(int target)
    {
        return None - 1 - target;
    }

    /// <summary>The number of what somebody chose. Something that cannot be a target becomes one that is never allowed.</summary>
    public static int Read(MatchTarget? target)
    {
        return target switch
        {
            null => None,
            { Card: int card and >= 0, Player: null } => card,
            { Card: null, Player: int side and >= 0 and < MatchPlaces.SideCount } => OfPlayer(side),
            _ => int.MaxValue,
        };
    }

    public static MatchTarget? Show(int target)
    {
        return target == None ? null : IsPlayer(target) ? MatchTarget.OfPlayer(GetPlayer(target)) : MatchTarget.OfCard(target);
    }
}
