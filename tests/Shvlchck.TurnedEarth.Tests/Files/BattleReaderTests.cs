// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Files;

public sealed class BattleReaderTests
{
    private const string TestMap = "battles/test-map.json";

    [Fact]
    public void TheTestMapHasEverybodyWhereItsDrawingSays()
    {
        BattleSetup setup = TestFiles.Game.Battle;

        Assert.Equal((24, 15), (setup.Map.Columns, setup.Map.Rows));
        Assert.Equal(
            [
                ("Heroine", Side.Villagers, new GridPlace(4, 7)),
                ("Smith", Side.Villagers, new GridPlace(3, 6)),
                ("Rat", Side.Raiders, new GridPlace(12, 8)),
                ("Boar", Side.Raiders, new GridPlace(18, 7)),
            ],
            setup.Pieces.Select(piece => (piece.Name, piece.Side, piece.Start)));
        Assert.Equal("water", setup.Map.GetGround(new GridPlace(16, 5)).Key);
        Assert.True(setup.Map.IsClosed(new GridPlace(16, 5)));
    }

    [Fact]
    public void SeveralOfAKindGetNumbers()
    {
        BattleSetup setup = ReadWith("TTTTT....TTTTTT....TTTTT", "TTTTT..r.TTTTTT....TTTTT");

        Assert.Equal(["Heroine", "Smith", "Rat 1", "Boar", "Rat 2"], setup.Pieces.Select(piece => piece.Name));
    }

    [Theory]
    [InlineData("T.....::...............T", "T.....::....", "Line 14 of 'rows' has 12 characters, but the first one has 24.")]
    [InlineData("TTTTT....TTTTTT....TTTTT", "TTTTT.?..TTTTTT....TTTTT", "Line 15, character 7 of 'rows' is '?', which 'legend' does not explain.")]
    [InlineData("\"~\": {", "\"~~\": {", "The name '~~' in 'legend' must be exactly one character.")]
    [InlineData("\"ground\": \"wall\"", "\"ground\": \"wal\"", "'#' in 'legend': There is no ground with the name 'wal'. There are: road,")]
    [InlineData("\"piece\": \"rat\"", "\"piece\": \"cat\"", "'r' in 'legend': There is no piece with the name 'cat'. There are: heroine,")]
    [InlineData("\"piece\": \"rat\", ", "", "'r' in 'legend' needs both 'piece' and 'side', or neither of them.")]
    [InlineData("\"ground\": \"road\", \"piece\": \"boar\"", "\"ground\": \"wall\", \"piece\": \"boar\"", "Boar needs a tile, but nobody can stand on line 8, character 19 of 'rows'.")]
    [InlineData("\"side\": \"raiders\"", "\"side\": \"villagers\"", "The raiders have nobody on the map.")]
    public void AMistakeInTheDrawingSaysWhereItIs(string oldText, string newText, string mistake)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => ReadWith(oldText, newText));

        Assert.Equal("TURNEDEARTH1", exception.Code);
        Assert.Contains($"{TestMap}: {mistake}", exception.Message);
    }

    [Theory]
    [InlineData("\"rat\": \"#", "\"cat\": \"#", "'pieces' has no color for 'rat' of pieces.json.")]
    [InlineData("\"water\": \"#", "\"lava\": \"#", "'grounds' has no color for 'water' of ground.json.")]
    public void EverythingOnAMapNeedsAColor(string oldText, string newText, string mistake)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("look.json", oldText, newText);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path));

        Assert.Contains($"look.json: {mistake}", exception.Message);
    }

    private static BattleSetup ReadWith(string oldText, string newText)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(TestMap, oldText, newText);
        return TestFiles.Read(folder.Path).Battle;
    }
}
