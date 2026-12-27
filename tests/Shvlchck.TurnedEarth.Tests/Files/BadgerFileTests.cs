// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Files;

/// <summary>The files of the battle against the badger.</summary>
public sealed class BadgerFileTests
{
    [Fact]
    public void TheDenHasTheBadgerAndWhoeverItCallsWaitsInBothHoles()
    {
        BattleSetup den = TestFiles.Den.Battle;
        BattlePiece badger = den.Pieces[den.Badger];

        Assert.Equal((2, 12, Side.Raiders), (badger.Kind.Size, badger.Kind.Hearts, badger.Side));
        Assert.True(den.HasHiddenAreas);
        BattlePiece[] called = [.. den.Pieces.Where(piece => piece.CalledInStage is not null)];
        Assert.Equal([1, 1], called.Select(piece => piece.CalledInStage!.Value));
        Assert.Equal(den.Holes.ToHashSet(), called.Select(piece => piece.Start).ToHashSet());
        Assert.All(called, piece => Assert.Equal("rat", piece.Kind.Key));
    }

    /// <summary>It would not be fair if it could stand where nobody can dig in its way.</summary>
    [Fact]
    public void AroundEveryPlaceOfTheBadgerInTheDenIsGroundThatCanBeDug()
    {
        BattleMap map = TestFiles.Den.Battle.Map;

        foreach (int index in Enumerable.Range(0, map.Columns * map.Rows))
        {
            GridArea area = new(new GridPlace(index % map.Columns, index / map.Columns), Size: 2);

            if (area.Place.Column + 1 < map.Columns
                && area.Place.Row + 1 < map.Rows
                && Enumerable.Range(0, area.TileCount).All(tile => !map.IsClosed(area.GetTile(tile)) && map.GetGround(area.GetTile(tile)).IsSoft))
            {
                Assert.Contains(
                    Enumerable.Range(0, area.BesideCount).Select(area.GetBeside),
                    tile => !map.IsClosed(tile) && map.GetGround(tile).IsSoft);
            }
        }
    }

    [Theory]
    [InlineData("{ \"hearts\": 8, \"chargeSteps\"", "{ \"hearts\": 12, \"chargeSteps\"", "Stage 2 of 'stages' begins at 12 hearts. It needs fewer than the one before, which has 12.")]
    [InlineData("\"burrowSteps\": 8, ", "\"burrowSteps\": 8, \"calls\": [\"rat\"], ", "The first stage of 'stages' cannot have 'calls'")]
    [InlineData("[\"rat\", \"rat\"]", "[\"rat\", \"cat\"]", "'calls': There is no piece with the name 'cat'. There are: heroine,")]
    public void AMistakeSaysWhatIsWrong(string oldText, string newText, string mistake)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("badger.json", oldText, newText);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path, TestFiles.DenMap));

        Assert.Contains($"badger.json: {mistake}", exception.Message);
    }

    [Fact]
    public void ABadgerThatCallsNeedsAHole()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(TestFiles.DenMap, "##1..............2##", "##................##");
        folder.Replace(TestFiles.DenMap, ", \"hole\": \"on the left\"", "");
        folder.Replace(TestFiles.DenMap, ", \"hole\": \"on the right\"", "");

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path, TestFiles.DenMap));

        Assert.Contains("The badger calls raiders, as badger.json says, but the map has no hole", exception.Message);
    }
}
