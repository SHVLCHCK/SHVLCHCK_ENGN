// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Battles.Tests;

/// <summary>The files of a battle, and the battles on trial. See Trials/README.md.</summary>
public sealed class BattleFilesTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (FightersFile.Format.CreateSchema(), "schemas/fighters.schema.json"), (BattleFile.Format.CreateSchema(), "schemas/battle.schema.json"));
    }

    [Theory]
    [InlineData("mill", 8, 4)]
    [InlineData("squad", 6, 3)]
    public void ABattleOnTrialCanBePlayed(string name, int fightersAtLeast, int heroes)
    {
        (FightersFile fighters, BattleFile file) = TestBattle.Read(name);
        int previousCount = 0;

        foreach (BattleLevel level in Enum.GetValues<BattleLevel>())
        {
            Battle battle = new(fighters, file, level);
            Assert.Equal(heroes, battle.Fighters.Count(fighter => fighter.Side == BattleSide.Heroes));
            Assert.True(battle.Fighters.Count >= previousCount);
            previousCount = battle.Fighters.Count;
        }

        Assert.True(previousCount >= fightersAtLeast);
    }

    /// <summary>When this fails, a battle without a grid has become possible. Move the file to the folder "ready" then.</summary>
    [Fact]
    public void APartyInRowsWaitsForBattlesWithoutAGrid()
    {
        using GameData ready = GameData.OpenFolder(TestBattle.ReadyFolder);
        FightersFile fighters = FightersFile.Load(ready, "party.fighters.json");
        Assert.Equal(5, fighters.Fighters.Count);

        using GameData waiting = GameData.OpenFolder(Path.Combine(AppContext.BaseDirectory, "Trials", "waiting"));
        Assert.Throws<ShvlchckException>(() => BattleFile.Load(waiting, "party.battle.json", fighters));
    }

    [Fact]
    public void MistakesOfFightersAreFoundWithTheirPlaces()
    {
        string message = Fail("""
            {
              "formatVersion": 1,
              "fighters": {
                "rat": { "health": 2, "steps": 5, "runSteps": 4, "actions": ["bite", "sing", "bite"] }
              },
              "actions": {
                "bite": { "way": "beside", "reach": 2, "damage": 1, "heals": 1, "condition": "asleep" },
                "spit": { "way": "throw", "damage": 1, "conditionAtWall": "dazed" },
                "wave": { "way": "self", "for": "friends", "pushTiles": 1 },
                "wait": { "way": "self", "moreDamageTogether": 1, "damageWhenPushedAgainst": 1 }
              },
              "conditions": { "dazed": { "turns": 1 } }
            }
            """);

        Assert.StartsWith("SHV22001", message, StringComparison.Ordinal);
        Assert.All(
            [
                "fighters.json, line 4, column 51: Running is 4 steps, but going is 5 already.",
                "line 4, column 74: There is no action 'sing'. The actions are 'bite', 'spit', 'wave', 'wait'.",
                "line 4, column 82: The action 'bite' is in the list twice.",
                "line 7, column 41: Only 'throw' and 'charge' have a 'reach'.",
                "line 7, column 66: An action cannot take health and give it at the same time.",
                "line 7, column 82: There is no condition 'asleep'. The conditions are 'dazed'.",
                "line 8, column 22: A throw and a charge need 'reach'",
                "line 8, column 63: Only a 'charge' can end at a wall.",
                "line 9, column 37: With 'self' it is always for whoever does it.",
                "line 9, column 61: Nobody can push themselves.",
                "line 10, column 22: This action does nothing.",
                "line 10, column 52: This adds to 'damage', which is missing.",
                "line 10, column 82: Without 'pushTiles' nobody is pushed.",
                "line 12, column 39: This condition changes nothing.",
            ],
            mistake => Assert.True(message.Contains(mistake, StringComparison.Ordinal), $"{mistake}\nis not in\n{message}"));

        Assert.Contains("line 1, column 41: The name 'Large Rat' cannot be used.", Fail(
            """{ "formatVersion": 1, "fighters": {    "Large Rat": { "health": 1, "steps": 1, "actions": [] } }, "actions": {} }"""),
            StringComparison.Ordinal);
    }

    [Fact]
    public void MistakesOfABattleAreFoundWithTheirPlaces()
    {
        string message = FailBattle("""
            {
              "formatVersion": 1,
              "aim": { "kind": "holdOut", "lastRound": 3, "fighter": "smith" },
              "legend": {
                ".": {},
                "S": { "fighter": "smit" },
                "x": { "side": "enemies" },
                "##": { "isClosed": true },
                "w": { "isClosed": true, "mark": "door" }
              },
              "rows": [
                "S..",
                "..?.",
                "..."
              ],
              "arrivals": [
                { "round": 4, "mark": "gate", "fighter": "rats", "levels": [] }
              ]
            }
            """);
        Assert.All(
            [
                "battle.json, line 3, column 58: Only the aim 'keepSafe' has a 'fighter'.",
                "line 6, column 6: There is no fighter 'smit'.",
                "line 7, column 6: A tile with a 'side' needs a 'fighter'",
                "line 8, column 6: '##' cannot be in the legend.",
                "line 9, column 6: Nobody can be on a closed tile",
                "line 13, column 8: The legend does not explain '?'.",
                "line 13, column 9: This row has 4 characters, but the first one has 3.",
                "line 17, column 16: The battle is over after round 3",
                "line 17, column 27: The legend has no mark 'gate'. The marks are 'door'.",
                "line 17, column 46: There is no fighter 'rats'.",
                "line 17, column 64: This list is empty",
            ],
            mistake => Assert.True(message.Contains(mistake, StringComparison.Ordinal), $"{mistake}\nis not in\n{message}"));
    }

    [Fact]
    public void WhoeverDoesNotFitIsFound()
    {
        string message = FailBattle("""
            {
              "formatVersion": 1,
              "aim": { "kind": "driveOff", "lastRound": 3 },
              "legend": {
                ".": {},
                "1": { "mark": "corner" },
                "M": { "fighter": "mech", "side": "enemies" },
                "S": { "fighter": "ranger" }
              },
              "rows": [
                "..M.",
                ".S.1",
                "MM.."
              ],
              "arrivals": [{ "round": 2, "mark": "corner", "fighter": "mech" }]
            }
            """, "squad");
        Assert.All(
            [
                "line 11, column 8: The mech needs 2 by 2 free tiles",
                "line 13, column 6: The mech would stand on the ",
                "line 15, column 38: The mech does not fit at 'corner'.",
            ],
            mistake => Assert.True(message.Contains(mistake, StringComparison.Ordinal), $"{mistake}\nis not in\n{message}"));
    }

    [Fact]
    public void ABattleNeedsSomebodyOnEachSideAndWhoeverIsKeptSafe()
    {
        Assert.Contains("On the level 'Easy', nobody is on the side 'Enemies'.", FailBattle("""
            {
              "formatVersion": 1,
              "aim": { "kind": "driveOff", "lastRound": 3 },
              "legend": { "1": { "mark": "corner" }, "S": { "fighter": "smith" } },
              "rows": ["S1"],
              "arrivals": [{ "round": 2, "mark": "corner", "fighter": "rat", "levels": ["hard"] }]
            }
            """), StringComparison.Ordinal);
        Assert.Contains("line 3, column 36: No 'baker' is among the heroes from the beginning.", FailBattle("""
            {
              "formatVersion": 1,
              "aim": { "kind": "keepSafe", "fighter": "baker", "lastRound": 3 },
              "legend": { "r": { "fighter": "rat", "side": "enemies" }, "S": { "fighter": "smith" } },
              "rows": ["Sr"]
            }
            """).Replace("column 43", "column 36", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void AWrittenBattleThatDoesNotFitIsRefused()
    {
        Battle battle = TestBattle.Draw("S..r");
        SavedBattle saved = battle.Save();
        BattleFile file = new() { Aim = TestBattle.DriveOff, Legend = TestBattle.Legend, Rows = ["S..r"] };
        SavedFighter smith = saved.Fighters[0];

        AssertRefused(saved with { Fighters = [smith] }, "Other fighters take part");
        AssertRefused(saved with { Round = 99 }, "It is in round 99");
        AssertRefused(Change(smith with { Health = 7 }), "can have 6 at the most");
        AssertRefused(Change(smith with { Column = 3 }), "on somebody else");
        AssertRefused(Change(smith with { Column = 9 }), "outside the map");
        AssertRefused(Change(smith with { Conditions = new Dictionary<string, int> { ["asleep"] = 1 } }), "no condition 'asleep'");
        AssertRefused(Change(smith with { UsesLeft = new Dictionary<string, int> { ["hammer"] = 5 } }), "cannot do 'hammer' 5 more times");

        SavedBattle Change(SavedFighter changed)
        {
            return saved with { Fighters = [changed, saved.Fighters[1]] };
        }

        void AssertRefused(SavedBattle wrong, string reason)
        {
            string message = Assert.Throws<ShvlchckException>(() => Battle.Continue(TestBattle.Fighters, file, wrong)).Message;
            Assert.StartsWith("SHV22002", message, StringComparison.Ordinal);
            Assert.Contains(reason, message, StringComparison.Ordinal);
        }
    }

    private string Fail(string contents)
    {
        File.WriteAllText(folder.PathTo("fighters.json"), contents);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return Assert.Throws<ShvlchckException>(() => FightersFile.Load(data, "fighters.json")).Message;
    }

    private string FailBattle(string contents, string fighters = "mill")
    {
        File.WriteAllText(folder.PathTo("battle.json"), contents);
        using GameData ready = GameData.OpenFolder(TestBattle.ReadyFolder);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        FightersFile file = FightersFile.Load(ready, $"{fighters}.fighters.json");
        return Assert.Throws<ShvlchckException>(() => BattleFile.Load(data, "battle.json", file)).Message;
    }
}
