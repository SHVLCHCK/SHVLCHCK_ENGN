// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Battles.Tests;

/// <summary>Makes small battles from a drawing, and reads the files on trial.</summary>
internal static class TestBattle
{
    public static readonly string ReadyFolder = Path.Combine(AppContext.BaseDirectory, "Trials", "ready");

    /// <summary>Fighters for every rule. The first letter of each is its letter in a drawing, a capital one for the heroes.</summary>
    public static readonly FightersFile Fighters = new()
    {
        Fighters = new Dictionary<string, BattleFighterKind>
        {
            ["smith"] = new() { Health = 6, Steps = 3, Actions = ["hammer", "guard"] },
            ["cook"] = new() { Health = 5, Steps = 4, RunSteps = 6, Actions = ["pan", "cake", "cheer"] },
            ["archer"] = new() { Health = 4, Steps = 2, Actions = ["bow", "net"] },
            ["rat"] = new() { Health = 2, Steps = 5, Actions = ["bite"] },
            ["boar"] = new() { Health = 4, Steps = 3, Actions = ["tusks"] },
            ["giant"] = new() { Health = 20, Steps = 2, Size = 2, Actions = ["kick", "roll"] },
        },
        Actions = new Dictionary<string, BattleAction>
        {
            ["hammer"] = new() { Way = ActionWay.Beside, Damage = 2, PushTiles = 1, DamageWhenPushedAgainst = 1 },
            ["guard"] = new() { Way = ActionWay.Self, Condition = "guarded" },
            ["pan"] = new() { Way = ActionWay.Beside, Damage = 1, Condition = "dazed", Uses = 2 },
            ["cake"] = new() { Way = ActionWay.Beside, For = ActionTarget.Friends, Heals = 2, Uses = 3 },
            ["cheer"] = new() { Way = ActionWay.Throw, Reach = 4, For = ActionTarget.Friends, Condition = "stronger" },
            ["bow"] = new() { Way = ActionWay.Throw, Reach = 4, Damage = 1, Condition = "slower" },
            ["net"] = new() { Way = ActionWay.Throw, Reach = 3, Condition = "held", Uses = 1 },
            ["bite"] = new() { Way = ActionWay.Beside, Damage = 1, MoreDamageTogether = 1 },
            ["tusks"] = new() { Way = ActionWay.Charge, Reach = 5, Damage = 2, PushTiles = 1, DamageWhenPushedAgainst = 1, ConditionAtWall = "dazed" },
            ["kick"] = new() { Way = ActionWay.Beside, Damage = 1, PushTiles = 3, DamageWhenPushedAgainst = 2 },
            ["roll"] = new() { Way = ActionWay.Charge, Reach = 4, Damage = 3 },
        },
        Conditions = new Dictionary<string, BattleCondition>
        {
            ["dazed"] = new() { Turns = 1, MissesTurn = true, MoreDamageTaken = 1 },
            ["held"] = new() { Turns = 2, CannotGo = true },
            ["stronger"] = new() { Turns = 1, MoreDamage = 1 },
            ["slower"] = new() { Turns = 1, MoreSteps = -2 },
            ["guarded"] = new() { Turns = 1, MoreDamageTaken = -1 },
        },
    };

    /// <summary>What the characters of a drawing are.</summary>
    public static readonly IReadOnlyDictionary<string, BattleTile> Legend = CreateLegend();

    public static readonly BattleAim DriveOff = new() { Kind = AimKind.DriveOff, LastRound = 10 };

    /// <summary>Begins a battle on a drawing, which has one line for each row.</summary>
    public static Battle Draw(string drawing, BattleAim? aim = null, params BattleArrival[] arrivals)
    {
        BattleFile file = new()
        {
            Aim = aim ?? DriveOff, Legend = Legend, Rows = drawing.ReplaceLineEndings("\n").Split('\n'), Arrivals = arrivals,
        };
        return new Battle(Fighters, file);
    }

    /// <summary>Reads a battle on trial.</summary>
    public static (FightersFile Fighters, BattleFile Battle) Read(string name)
    {
        using GameData data = GameData.OpenFolder(ReadyFolder);
        FightersFile fighters = FightersFile.Load(data, $"{name}.fighters.json");
        return (fighters, BattleFile.Load(data, $"{name}.battle.json", fighters));
    }

    /// <summary>Finds the first fighter with a name.</summary>
    public static BattleFighter Find(this Battle battle, string name)
    {
        return battle.Fighters.First(fighter => fighter.Name == name);
    }

    /// <summary>Lets somebody do an action to somebody, with names.</summary>
    public static IReadOnlyList<BattleEvent> Act(this Battle battle, string fighter, string action, string target)
    {
        return battle.Do(BattleCommand.Act(battle.Find(fighter).Number, action, battle.Find(target).Number));
    }

    public static BattleRefusal CheckAct(this Battle battle, string fighter, string action, string target)
    {
        return battle.Check(BattleCommand.Act(battle.Find(fighter).Number, action, battle.Find(target).Number));
    }

    public static BattleRefusal CheckGo(this Battle battle, string fighter, int column, int row)
    {
        return battle.Check(BattleCommand.Go(battle.Find(fighter).Number, new GridPlace(column, row)));
    }

    /// <summary>Writes a whole situation down as text, so that two can be compared.</summary>
    public static string Describe(this Battle battle)
    {
        GameState state = new();
        battle.ReportState(state);
        return state.ToJson();
    }

    private static Dictionary<string, BattleTile> CreateLegend()
    {
        Dictionary<string, BattleTile> legend = new()
        {
            ["."] = new BattleTile(),
            [","] = new BattleTile { Steps = 2 },
            ["#"] = new BattleTile { IsClosed = true, StopsThrows = true },
            ["~"] = new BattleTile { IsClosed = true },
            ["1"] = new BattleTile { Mark = "north" },
            ["2"] = new BattleTile { Mark = "south" },
        };

        foreach (string name in Fighters.Fighters.Keys)
        {
            legend[name[..1].ToUpperInvariant()] = new BattleTile { Fighter = name };
            legend[name[..1]] = new BattleTile { Fighter = name, Side = BattleSide.Enemies };
        }

        return legend;
    }
}
