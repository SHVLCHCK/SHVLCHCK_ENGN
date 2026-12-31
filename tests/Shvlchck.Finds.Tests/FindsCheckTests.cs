// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.TileMaps;

namespace Shvlchck.Finds.Tests;

/// <summary>The walk through a game in thought, and what it finds.</summary>
public sealed class FindsCheckTests
{
    private static readonly MarkInArea Start = new("rooms.json", "start");

    private static readonly string[] Room =
    [
        "#########",
        "#S..K.G.#",
        "#.C...#E#",
        "#D.B..#.#",
        "#########",
    ];

    private static readonly FactSource Asking = new(new FactRule([], ["asked"])) { At = new MarkInArea("rooms.json", "baker") };

    private static FindsCheckResult Walk(string finds, params string[] rows)
    {
        TileMap map = Shvlchck.Tests.Shared.MarkedMaps.Read(TestFinds.Marks, rows);
        FactSource[] sources = map.Marks.Any(mark => mark.Name == "baker") ? [Asking] : [];
        return FindsCheck.Walk(TestFinds.Load(finds), new FindsWorld([new WalkArea("rooms.json", map)], Start) { Sources = sources });
    }

    private static string Simple(string chests, string doors = "", string things = "")
    {
        return $$"""
            {
              "formatVersion": 1,
              "things": {
                "gate-key": { "name": "Gate key", "about": "Gate." },
                "small-key": { "name": "Small key", "about": "Small.", "canBeSeveral": true }{{things}}
              },
              "chests": { {{chests}} },
              "doors": { {{doors}} }
            }
            """;
    }

    [Fact]
    public void EverythingCanBeReached()
    {
        FindsCheckResult result = Walk(
            Simple(
                """ "key-chest": { "holds": { "gate-key": 1 } }, "cake-chest": { "holds": { "small-key": 1 } } """,
                """ "gate": { "needsThing": "gate-key" }, "small-door": { "needsThing": "small-key", "usesItUp": true } """),
            "#########",
            "#S..K.G.#",
            "#.C...#.#",
            "#D.B..#.#",
            "#########");

        Assert.Empty(result.Mistakes);
        Assert.Contains("opened-gate", result.Facts);
    }

    [Fact]
    public void AKeyBehindItsOwnDoorIsAMistake()
    {
        FindsCheckResult result = Walk(
            Simple(""" "key-chest": { "holds": { "gate-key": 1 } } """, """ "gate": { "needsThing": "gate-key" } """),
            "#########",
            "#S....GK#",
            "#########");

        Assert.Contains(result.Mistakes, mistake => mistake.Contains("'key-chest' never opens: no way", StringComparison.Ordinal));
        Assert.Contains(result.Mistakes, mistake => mistake.Contains("'gate' never opens: it needs 'gate-key'", StringComparison.Ordinal));
        Assert.All(result.Mistakes, mistake => Assert.StartsWith("finds.json, ", mistake, StringComparison.Ordinal));
    }

    [Fact]
    public void TwoDoorsWithTheKeyOfTheOtherBehindThemAreAMistake()
    {
        FindsCheckResult result = Walk(
            Simple(
                """ "key-chest": { "holds": { "gate-key": 1 } }, "cake-chest": { "holds": { "small-key": 1 } } """,
                """ "gate": { "needsThing": "small-key" }, "small-door": { "needsThing": "gate-key" } """),
            "#########",
            "#KG.S.DC#",
            "#########");

        Assert.Equal(4, result.Mistakes.Count);
    }

    [Fact]
    public void AThingThatNothingGivesAndAFactThatNeverComesAreMistakes()
    {
        FindsCheckResult result = Walk(
            Simple(""" "key-chest": { "holds": { "gate-key": 1 }, "needsFacts": ["never"] } """), "#####", "#S.K#", "#####");

        Assert.Contains(result.Mistakes, mistake => mistake.Contains("it needs the fact 'never'", StringComparison.Ordinal));
        Assert.Contains(result.Mistakes, mistake => mistake.Contains("No chest holds 'small-key'", StringComparison.Ordinal));
    }

    [Fact]
    public void AThingThatNothingNeedsIsOnlyAHint()
    {
        FindsCheckResult result = Walk(
            Simple(""" "key-chest": { "holds": { "gate-key": 1, "small-key": 1 } } """), "#####", "#S.K#", "#####");

        Assert.Empty(result.Mistakes);
        Assert.Contains(result.Hints, hint => hint.Contains("Nothing needs 'gate-key'", StringComparison.Ordinal));
    }

    [Fact]
    public void AChestOrDoorOnNoMapIsAMistake()
    {
        FindsCheckResult result = Walk(
            Simple(""" "key-chest": { "holds": { "gate-key": 1, "small-key": 1 } } """), "####", "#S.#", "####");

        Assert.Contains(result.Mistakes, mistake => mistake.Contains("is on no map", StringComparison.Ordinal));
    }

    [Fact]
    public void AnExitLeadsIntoAnotherArea()
    {
        TileMap home = Shvlchck.Tests.Shared.MarkedMaps.Read(TestFinds.Marks, "####", "#SE#", "####");
        TileMap cellar = Shvlchck.Tests.Shared.MarkedMaps.Read(TestFinds.Marks, "####", "#BK#", "####");
        FindsRules rules = TestFinds.Load(Simple(""" "key-chest": { "holds": { "gate-key": 1, "small-key": 1 } } """));
        WalkArea upstairs = new("home.json", home)
        {
            Exits = new Dictionary<string, MarkInArea> { ["end"] = new("cellar.json", "baker") },
        };

        FindsCheckResult result = FindsCheck.Walk(
            rules, new FindsWorld([upstairs, new WalkArea("cellar.json", cellar)], new MarkInArea("home.json", "start")));

        Assert.Empty(result.Mistakes);
        Assert.Contains("opened-key-chest", result.Facts);
    }

    [Fact]
    public void WhatANewGameBeginsWithAndWhatSourcesSetCount()
    {
        TileMap map = Shvlchck.Tests.Shared.MarkedMaps.Read(TestFinds.Marks, Room);
        FindsRules rules = TestFinds.Load();
        FindsWorld world = new([new WalkArea("rooms.json", map)], Start)
        {
            Sources = [Asking, new FactSource(new FactRule(["asked"], ["was-asked-for-cake"]))],
            StartFacts = ["was-kind"],
        };

        FindsCheckResult result = FindsCheck.Walk(rules, world);

        Assert.Contains("found-cake", result.Facts);
        Assert.Contains("was-asked-for-cake", result.Facts);
    }

    [Fact]
    public void KeysThatCanRunOutAreAMistake()
    {
        // Two doors, one small key and no second key: whoever opens the empty room first cannot get the large key.
        FindsCheckResult result = Walk(
            Simple(
                """ "cake-chest": { "holds": { "small-key": 1 } }, "key-chest": { "holds": { "gate-key": 1 } } """,
                """ "gate": { "needsThing": "small-key", "usesItUp": true }, "small-door": { "needsThing": "small-key", "usesItUp": true } """),
            "########",
            "#.DS.GK#",
            "###C####",
            "########");

        string mistake = Assert.Single(result.Mistakes);
        Assert.Contains("can get stuck who opens 'small-door'", mistake, StringComparison.Ordinal);
        Assert.Contains("no 'small-key' is left for 'gate'", mistake, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoKeysForTwoDoorsDoNotRunOut()
    {
        FindsCheckResult result = Walk(
            Simple(
                """ "cake-chest": { "holds": { "small-key": 2 } }, "key-chest": { "holds": { "gate-key": 1 } } """,
                """ "gate": { "needsThing": "small-key", "usesItUp": true }, "small-door": { "needsThing": "small-key", "usesItUp": true } """),
            "########",
            "#.DS.GK#",
            "###C####",
            "########");

        Assert.Empty(result.Mistakes);
    }

    [Fact]
    public void ADoorForWhichThereAreNeverEnoughKeysIsAMistake()
    {
        FindsCheckResult result = Walk(
            Simple(
                """ "cake-chest": { "holds": { "small-key": 1 } }, "key-chest": { "holds": { "gate-key": 1 } } """,
                """ "gate": { "needsThing": "small-key", "usesItUp": true }, "small-door": { "needsThing": "small-key", "usesItUp": true } """),
            "########",
            "#GDSC.K#",
            "########");

        Assert.NotEmpty(result.Mistakes);
    }

    [Fact]
    public void ThrowIfWrongSaysAllMistakes()
    {
        FindsCheckResult result = Walk(Simple(""" "key-chest": { "holds": { "gate-key": 1 } } """), "####", "#S.#", "####");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(result.ThrowIfWrong);

        Assert.Equal("SHV24001", mistake.Code);
    }
}
