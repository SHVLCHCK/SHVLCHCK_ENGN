// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Files;

/// <summary>What makes a battle with a goal impossible to win, and who is there on which level.</summary>
public sealed class BattleChecksTests
{
    private const string FileName = "battles/check.json";

    private const string Drive = "{ \"kind\": \"driveOffRaiders\", \"lastRound\": 5, \"text\": \"Drive them off.\" }";

    private const string Keep = "{ \"kind\": \"keepTheGrain\", \"lastRound\": 5, \"sacks\": 3, \"text\": \"Keep it.\" }";

    [Theory]
    [InlineData(Drive, "\"H.#r\"", "no way leads from Heroine to Rat")]
    [InlineData(Keep, "\"H..r..\", \"....##\", \"..1.#g\", \"....##\"", "No way leads to the grain on line 3, character 6 of 'rows'.")]
    [InlineData(Keep, "\"H.gr====\", \"=====1==\", \"========\"", "cannot be filled")]
    [InlineData(Keep, "\"H..r\"", "needs 'sacks', tiles of grain on the map and holes")]
    [InlineData(Drive, "\"===1\", \"=D==\", \"H===\"", "The badger has no ground that can be dug")]
    public void ABattleThatCannotBeWonSaysWhy(string goal, string rows, string mistake)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Read(goal, rows, ComputerLevel.Normal));

        Assert.Contains(mistake, exception.Message);
    }

    [Fact]
    public void AGoalThatProtectsSomebodyUnknownIsAMistake()
    {
        string goal = Drive.Replace("\"text\"", "\"protects\": \"cook\", \"text\"", StringComparison.Ordinal);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Read(goal, "\"H..r\"", ComputerLevel.Normal));

        Assert.Contains("'goal' protects somebody unknown", exception.Message);
    }

    [Fact]
    public void AMoundOutsideTheMapIsAMistake()
    {
        string goal = Drive + ", \"moundLeaves\": { \"fromLine\": 1, \"fromCharacter\": 1, \"toLine\": 1, \"toCharacter\": 9, \"seconds\": 1 }";

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Read(goal, "\"H..r\"", ComputerLevel.Normal));

        Assert.Contains("'moundLeaves' is outside the map.", exception.Message);
    }

    [Fact]
    public void SomebodyWithLevelsIsThereOnlyOnThose()
    {
        const string Rows = "\"H..ra\"";

        Assert.Equal(2, Read(Drive, Rows, ComputerLevel.Normal).Pieces.Count);
        Assert.Equal(3, Read(Drive, Rows, ComputerLevel.Hard).Pieces.Count);
    }

    [Theory]
    [InlineData("battles/orchard.json")]
    [InlineData("battles/mill.json")]
    [InlineData("battles/burrow.json")]
    public void EveryBattleHasMoreRaidersOnHardThanOnEasy(string battleName)
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);

        int easy = CountRaiders(GameFiles.Read(data, battleName, ComputerLevel.Easy).Battle);
        int normal = CountRaiders(GameFiles.Read(data, battleName, ComputerLevel.Normal).Battle);
        int hard = CountRaiders(GameFiles.Read(data, battleName, ComputerLevel.Hard).Battle);

        Assert.True(easy < normal && normal < hard, $"{easy}, {normal} and {hard} raiders.");
    }

    private static int CountRaiders(BattleSetup setup)
    {
        return setup.Pieces.Count(piece => piece.Side == Side.Raiders);
    }

    /// <summary>Writes a battle with a drawing of its own into a copy of the data, and reads it.</summary>
    private static BattleSetup Read(string goal, string rows, ComputerLevel level)
    {
        string hole = rows.Contains('1') ? ", \"1\": { \"ground\": \"road\", \"hole\": \"one\" }" : "";
        string legend = string.Join(
            ", ",
            "\".\": { \"ground\": \"grass\" }",
            "\"=\": { \"ground\": \"road\" }",
            "\"#\": { \"ground\": \"wall\" }",
            "\"g\": { \"ground\": \"grain\" }",
            "\"H\": { \"ground\": \"road\", \"piece\": \"heroine\", \"side\": \"villagers\" }",
            "\"r\": { \"ground\": \"road\", \"piece\": \"rat\", \"side\": \"raiders\" }",
            "\"a\": { \"ground\": \"road\", \"piece\": \"rat\", \"side\": \"raiders\", \"levels\": [\"hard\"] }") + hole;

        // A badger needs a hole on its map, so it is in the legend only when it is on it.
        legend += rows.Contains('D') ? ", \"D\": { \"ground\": \"road\", \"piece\": \"badger\", \"side\": \"raiders\" }" : "";
        using TemporaryGameFolder folder = new();
        File.WriteAllText(
            Path.Combine(folder.Path, FileName),
            $"{{ \"formatVersion\": 2, \"title\": \"Check\", \"hidesAreas\": false, \"goal\": {goal}, \"legend\": {{ {legend} }}, \"rows\": [ {rows} ] }}");
        using GameData data = GameData.OpenFolder(folder.Path);

        return GameFiles.Read(data, FileName, level).Battle;
    }
}
