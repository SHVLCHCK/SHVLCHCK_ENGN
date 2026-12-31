// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>What commands would do, or why they are not allowed.</summary>
public sealed class BattleForecast
{
    internal BattleForecast(BattleRefusal refusal, IReadOnlyList<BattleEvent> events, IReadOnlyList<BattleEffect> effects)
    {
        Refusal = refusal;
        Events = events;
        Effects = effects;
    }

    /// <summary>Gets why it is not allowed, or <see cref="BattleRefusal.None"/>.</summary>
    public BattleRefusal Refusal { get; }

    /// <summary>Gets whether it is allowed.</summary>
    public bool IsAllowed => Refusal == BattleRefusal.None;

    /// <summary>Gets what would happen, in its order. It is empty when it is not allowed.</summary>
    public IReadOnlyList<BattleEvent> Events { get; }

    /// <summary>Gets what would be different afterwards, for each fighter to whom something happens.</summary>
    public IReadOnlyList<BattleEffect> Effects { get; }
}

/// <summary>What would be different for a fighter.</summary>
/// <param name="Fighter">The number of the fighter.</param>
/// <param name="HealthBefore">How much health the fighter has now.</param>
/// <param name="HealthAfter">How much it would be. With 0, the fighter would be out.</param>
/// <param name="From">Where the fighter stands now.</param>
/// <param name="To">Where the fighter would stand.</param>
/// <param name="NewConditions">The names of the conditions that would begin or last longer.</param>
public sealed record BattleEffect(
    int Fighter, int HealthBefore, int HealthAfter, GridPlace From, GridPlace To, IReadOnlyList<string> NewConditions)
{
    /// <summary>Gets whether the fighter would be out.</summary>
    public bool IsOut => HealthAfter == 0;

    /// <summary>Compares two situations.</summary>
    internal static IReadOnlyList<BattleEffect> FindAll(BattleState before, BattleState after)
    {
        List<BattleEffect> effects = [];

        for (int fighter = 0; fighter < before.FighterCount; fighter++)
        {
            FighterState old = before[fighter];
            FighterState changed = after[fighter];
            string[] conditions =
            [
                .. before.Setup.ConditionNames.Where((_, index) => after.GetTurnsLeft(fighter, index) > before.GetTurnsLeft(fighter, index)),
            ];

            if (old.IsHere && (old.Health != changed.Health || old.Place != changed.Place || conditions.Length > 0))
            {
                effects.Add(new BattleEffect(fighter, old.Health, changed.Health, old.Place, changed.Place, conditions));
            }
        }

        return effects;
    }
}
