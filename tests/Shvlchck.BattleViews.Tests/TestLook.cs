// 261230_code
// 261230_documentation
using Shvlchck.Battles.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapViews;

namespace Shvlchck.BattleViews.Tests;

/// <summary>The look and the texts of the small battles, with round times.</summary>
internal static class TestLook
{
    public const string FileName = "look.json";

    public static BattleLook Look { get; } = new()
    {
        ViewTilesWide = 10f,
        ViewTilesHigh = 10f,
        MapTilesUp = 0f,
        Things = new Dictionary<string, string>(),
        Figures = TestBattle.Fighters.Fighters.Keys.ToDictionary(name => name, CreateFigure),
        Conditions = TestBattle.Fighters.Conditions!.Keys.ToDictionary(
            name => name, name => new BattleConditionLook { Color = Color.White, Text = $"is {name}" }),
        Seconds = new BattleTimes { Tile = 0.1f, FastTile = 0.1f, Act = 0.5f, ToHit = 0.2f, Change = 0.3f, Leave = 0.4f, Turn = 0.5f },
        Colors = new BattleColors
        {
            Place = Color.White, Way = Color.White, Pointer = Color.White, Chosen = Color.White, Target = Color.White, Foreseen = Color.White,
            HeroHealth = Color.White, EnemyHealth = Color.White, LostHealth = Color.White,
        },
    };

    public static BattleTexts Texts { get; } = new()
    {
        Welcome = "Welcome.",
        Ends = new Dictionary<string, string> { ["enemiesAreOut"] = "Won." },
        Choice = "Level: {level}",
        Levels = new Dictionary<string, string> { ["normal"] = "Normal" },
        Top = "Round {round} of {last}. {turn}",
        OwnTurn = "Yours",
        OtherTurn = "Theirs",
        Help = "Help.",
        Actions = new Dictionary<string, string> { ["hammer"] = "hammer", ["pan"] = "pan" },
        UsesLeft = " ({count} left)",
        Foreseen = new Dictionary<string, string>
        {
            ["go"] = "Go here.", ["finish"] = "Rest.", ["choose"] = "Choose {name}.", ["nobody"] = "Nobody.", ["loses"] = "{name} loses {count}.",
            ["gets"] = "{name} gets {count}.", ["out"] = "{name} is out.", ["pushed"] = "{name} is pushed.", ["nothing"] = "Nothing.",
        },
        Refusals = new Dictionary<string, string>(),
    };

    private static BattleFigureLook CreateFigure(string name)
    {
        return new BattleFigureLook
        {
            Name = name.ToUpperInvariant(),
            Look = new MapFigureLook { Animations = ["figure.json"], ShadowTilesWide = 1f, ShadowTilesDown = 0f },
            SignsTilesUp = 1f,
            Act = "act",
            Hurt = "hurt",
            Out = "out",
        };
    }
}
