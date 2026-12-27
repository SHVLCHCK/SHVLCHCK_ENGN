// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Rules;

/// <summary>Why the rules do not allow a command.</summary>
internal enum Refusal
{
    /// <summary>It is allowed.</summary>
    None,

    /// <summary>One side has won.</summary>
    BattleIsOver,

    /// <summary>Nobody in the battle has this number.</summary>
    NobodyThere,

    /// <summary>Whoever should do it is out.</summary>
    IsOut,

    /// <summary>The other side has its turn.</summary>
    NotTheirTurn,

    /// <summary>Whoever should do it has already done something in this turn.</summary>
    IsFinished,

    /// <summary>They have already gone in this turn.</summary>
    HasGone,

    /// <summary>They stand there already.</summary>
    StandsThere,

    /// <summary>There is no way to the place, or it takes too many steps.</summary>
    OutOfReach,

    /// <summary>Somebody stands there. One can go through friends, but not stop on them.</summary>
    PlaceIsTaken,

    /// <summary>Nobody strikes their own side.</summary>
    TargetIsFriend,

    /// <summary>The one to strike is already out.</summary>
    TargetIsOut,

    /// <summary>The one to strike is not right beside them.</summary>
    TargetIsNotBeside,

    /// <summary>They have not gone in this turn.</summary>
    HasNotGone,
}
