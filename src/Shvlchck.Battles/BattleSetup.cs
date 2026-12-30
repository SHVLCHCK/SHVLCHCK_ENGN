// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>Everything about a battle that never changes: the map, who takes part on this level, and what they can do.</summary>
internal sealed class BattleSetup
{
    public BattleSetup(FightersFile fighters, BattleFile battle, BattleLevel level)
    {
        FightersFile = fighters;
        Level = level;
        Aim = battle.Aim;
        Map = new BattleMap(battle);
        ConditionNames = [.. fighters.Conditions?.Keys ?? []];
        Conditions = [.. ConditionNames.Select(name => fighters.Conditions![name])];
        List<FighterSetup> all = [];

        foreach ((GridPlace place, BattleTile tile) in Map.ListTiles())
        {
            if (tile.Fighter is string name)
            {
                all.Add(CreateFighter(name, tile.Side ?? BattleSide.Heroes, round: 1, [place]));
            }
        }

        foreach (BattleArrival arrival in battle.Arrivals ?? [])
        {
            if (arrival.Levels?.Contains(level) != false)
            {
                all.Add(CreateFighter(arrival.Fighter, arrival.Side ?? BattleSide.Enemies, arrival.Round, Map.FindMarks(arrival.Mark)));
            }
        }

        Fighters = [.. all];
        MostActions = Fighters.Length == 0 ? 0 : Fighters.Max(fighter => fighter.Actions.Length);
    }

    public FightersFile FightersFile { get; }

    public BattleLevel Level { get; }

    public BattleAim Aim { get; }

    public BattleMap Map { get; }

    public FighterSetup[] Fighters { get; }

    /// <summary>The most actions that anybody has.</summary>
    public int MostActions { get; }

    public string[] ConditionNames { get; }

    public BattleCondition[] Conditions { get; }

    private FighterSetup CreateFighter(string name, BattleSide side, int round, IReadOnlyList<GridPlace> places)
    {
        BattleFighterKind kind = FightersFile.Fighters[name];
        return new FighterSetup(name, kind, side, round, [.. places], [.. kind.Actions.Select(CreateAction)]);
    }

    private ActionSetup CreateAction(string name)
    {
        BattleAction action = FightersFile.Actions[name];
        return new ActionSetup(name, action, FindCondition(action.Condition), FindCondition(action.ConditionAtWall));
    }

    private int FindCondition(string? name)
    {
        return name is null ? ActionSetup.NoCondition : Array.IndexOf(ConditionNames, name);
    }
}

/// <summary>Somebody who takes part in a battle, without anything that changes.</summary>
/// <param name="Name">The name of the kind.</param>
/// <param name="Kind">The settings of the kind.</param>
/// <param name="Side">The side.</param>
/// <param name="Round">The round at whose beginning they come. 1 is the beginning of the battle.</param>
/// <param name="Places">Where they begin. They take the first one that is free.</param>
/// <param name="Actions">What they can do.</param>
internal sealed record FighterSetup(
    string Name, BattleFighterKind Kind, BattleSide Side, int Round, GridPlace[] Places, ActionSetup[] Actions)
{
    public int Size { get; } = Kind.SizeOrOne;
}

/// <summary>Something that somebody can do, with numbers in place of names.</summary>
internal sealed record ActionSetup(string Name, BattleAction Action, int Condition, int ConditionAtWall)
{
    public const int NoCondition = -1;
}
