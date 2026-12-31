// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Battles;

/// <summary>Something that a fighter can do to somebody in a battle, for data files.</summary>
public sealed record BattleAction
{
    /// <summary>Gets how it gets to its target.</summary>
    [DataValue(
        "How it gets to its target. 'beside' needs a target on the next tile, 'throw' a free line to it, and 'charge' runs straight at it. "
            + "'self' is for whoever does it.")]
    public required ActionWay Way { get; init; }

    /// <summary>Gets who it is for, or null for the others.</summary>
    [DataValue("Who it is for. Leave it out for the other side. With 'self' it is always left out.")]
    public ActionTarget? For { get; init; }

    /// <summary>Gets how many tiles a throw or a charge reaches, or null when it needs none.</summary>
    [DataValue(
        "How many tiles a throw or a charge reaches, counted like steps. 1 is the next tile. Only for 'throw' and 'charge', which need it.",
        Minimum = 1,
        Maximum = 100)]
    public int? Reach { get; init; }

    /// <summary>Gets how much health it takes, or null for none.</summary>
    [DataValue("How much health it takes.", Minimum = 1, Maximum = 9999)]
    public int? Damage { get; init; }

    /// <summary>Gets how much more it takes when another one of the same kind is beside the target, or null for no more.</summary>
    [DataValue(
        "How much more health it takes when another one of the same kind and side is beside the target too. More than one more makes no "
            + "difference.",
        Minimum = 1,
        Maximum = 9999)]
    public int? MoreDamageTogether { get; init; }

    /// <summary>Gets how much health it gives, or null for none.</summary>
    [DataValue("How much health it gives, but never more than the target had at the beginning.", Minimum = 1, Maximum = 9999)]
    public int? Heals { get; init; }

    /// <summary>Gets how far it pushes the target away, or null when it does not push.</summary>
    [DataValue(
        "How many tiles it pushes the target straight away. A wall or somebody in the way ends it sooner. A throw that comes slanting does "
            + "not push.",
        Minimum = 1,
        Maximum = 100)]
    public int? PushTiles { get; init; }

    /// <summary>Gets how much more health it takes when the target is pushed against something, or null for none.</summary>
    [DataValue("How much more health it takes when the target is pushed against a wall or somebody. Only with 'pushTiles'.", Minimum = 1, Maximum = 9999)]
    public int? DamageWhenPushedAgainst { get; init; }

    /// <summary>Gets the name of the condition that the target gets, or null for none.</summary>
    [DataValue("The condition that the target gets, with a name from 'conditions'.")]
    public string? Condition { get; init; }

    /// <summary>Gets the name of the condition that a charge against a wall brings, or null when nobody charges against one.</summary>
    [DataValue(
        "What happens to whoever charges when a wall is in the way, with a name from 'conditions'. Without it, a charge that would end at a "
            + "wall is not allowed. Only for 'charge'.")]
    public string? ConditionAtWall { get; init; }

    /// <summary>Gets how often each fighter can do it in a battle, or null for always.</summary>
    [DataValue("How often each fighter can do it in one battle. Leave it out for always.", Minimum = 1, Maximum = 99)]
    public int? Uses { get; init; }

    internal bool IsForFriends => For == ActionTarget.Friends;

    /// <summary>How far away the target can be: 1 for the next tile.</summary>
    internal int ReachOrOne => Reach ?? 1;
}

/// <summary>How an action gets to its target, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<ActionWay>))]
public enum ActionWay
{
    /// <summary>The target is on the next tile, and not slanting.</summary>
    Beside,

    /// <summary>It flies along a free line.</summary>
    Throw,

    /// <summary>Whoever does it runs straight at the target, and stays there.</summary>
    Charge,

    /// <summary>It is for whoever does it.</summary>
    Self,
}

/// <summary>Who an action is for, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<ActionTarget>))]
public enum ActionTarget
{
    /// <summary>The other side.</summary>
    Others,

    /// <summary>The own side, but not whoever does it.</summary>
    Friends,
}

/// <summary>Something that lasts for some turns, such as being dazed, for data files.</summary>
/// <remarks>
/// A turn counts for a fighter who could still do something in it. So whoever is dazed by the other side misses the next turn, and whoever
/// does something for themselves has it until the end of their next turn. Getting the same condition again does not add up: the longer one
/// counts.
/// </remarks>
public sealed record BattleCondition
{
    /// <summary>Gets for how many turns of the fighter it lasts.</summary>
    [DataValue("For how many turns of the fighter it lasts. 1 is the turn that comes next.", Minimum = 1, Maximum = 99)]
    public required int Turns { get; init; }

    /// <summary>Gets whether the fighter can do nothing at all.</summary>
    [DataValue("Put true when the fighter can do nothing at all.")]
    public bool? MissesTurn { get; init; }

    /// <summary>Gets whether the fighter cannot go.</summary>
    [DataValue("Put true when the fighter cannot go, but can still do something from where they are. A charge is going too.")]
    public bool? CannotGo { get; init; }

    /// <summary>Gets how many more steps the fighter has, or null for no change.</summary>
    [DataValue("How many more steps the fighter has. A number below 0 makes them slower.", Minimum = -100, Maximum = 100)]
    public int? MoreSteps { get; init; }

    /// <summary>Gets how much more health the fighter takes with each action, or null for no change.</summary>
    [DataValue(
        "How much more health the fighter takes with an action that has 'damage'. A number below 0 makes them weaker.",
        Minimum = -9999,
        Maximum = 9999)]
    public int? MoreDamage { get; init; }

    /// <summary>Gets how much more health the fighter loses by each action, or null for no change.</summary>
    [DataValue(
        "How much more health the fighter loses by an action that has 'damage'. A number below 0 protects them.",
        Minimum = -9999,
        Maximum = 9999)]
    public int? MoreDamageTaken { get; init; }
}
