// 261230_code
// 261230_documentation
namespace Shvlchck.Battles;

/// <summary>Why something is not allowed in a battle. The game shows its own words for it.</summary>
public enum BattleRefusal
{
    /// <summary>It is allowed.</summary>
    None,

    /// <summary>The battle is over.</summary>
    BattleIsOver,

    /// <summary>There is no fighter with this number.</summary>
    NobodyThere,

    /// <summary>The other side has the turn.</summary>
    NotTheirTurn,

    /// <summary>The fighter, or the target, is out.</summary>
    IsOut,

    /// <summary>The fighter, or the target, comes later.</summary>
    IsNotHereYet,

    /// <summary>A condition such as being dazed lets the fighter do nothing.</summary>
    MissesTurn,

    /// <summary>The fighter has done everything in this turn.</summary>
    IsFinished,

    /// <summary>The fighter went already in this turn.</summary>
    HasGone,

    /// <summary>The fighter did not go in this turn, so there is nothing to take back.</summary>
    HasNotGone,

    /// <summary>The fighter ran, and can do nothing else in this turn.</summary>
    HasRun,

    /// <summary>A condition such as being held lets the fighter not go.</summary>
    CannotGo,

    /// <summary>The fighter stands there already.</summary>
    StandsThere,

    /// <summary>The place is too far away, or no way leads there.</summary>
    OutOfReach,

    /// <summary>Somebody else is there.</summary>
    PlaceIsTaken,

    /// <summary>The fighter does not have this action.</summary>
    DoesNotHaveAction,

    /// <summary>The action was used as often as it can be.</summary>
    NoUsesLeft,

    /// <summary>The action is not for whoever does it.</summary>
    TargetIsSelf,

    /// <summary>The action is only for whoever does it.</summary>
    TargetIsNotSelf,

    /// <summary>The action is for the other side.</summary>
    TargetIsFriend,

    /// <summary>The action is for friends.</summary>
    TargetIsNoFriend,

    /// <summary>The action would change nothing, such as healing somebody who has all of their health.</summary>
    TargetNeedsNothing,

    /// <summary>The target is not on the next tile.</summary>
    TargetIsNotBeside,

    /// <summary>The target is beyond the reach of the action.</summary>
    TargetIsTooFar,

    /// <summary>A charge goes only straight ahead.</summary>
    TargetIsNotStraightAhead,

    /// <summary>A wall stops the throw, or somebody or a wall is in the way of the charge.</summary>
    SomethingIsInTheWay,
}
