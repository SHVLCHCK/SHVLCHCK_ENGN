// 270101_code
// 270101_documentation
using Shvlchck.Grids;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about what each side has seen.</summary>
public sealed class StepsSightTests
{
    private static readonly StepsMap Map = new(
    [
        "@....#....",
        ".....#....",
        ".....#....",
        "..........",
    ]);

    [Fact]
    public void ASideSeesRemembersAndKnowsNothingOfTheRest()
    {
        StepsSight game = new(Map, [new StepsPerson(Side: 0, new GridPlace(0, 3), Coins: 3)], sight: 3);
        SideView<char, StepsPiece> view = game.Views[0];
        Assert.Equal((TileKnowledge.Seen, '@'), (view.GetTile(new GridPlace(0, 3)).Sight, view.GetTile(new GridPlace(0, 3)).Tile));
        Assert.Equal(new SeenTile<char>(TileKnowledge.Hidden, default), view.GetTile(new GridPlace(9, 3)));

        game.Move(0, new GridPlace(5, 0));

        Assert.Equal(new SeenTile<char>(TileKnowledge.Remembered, '@'), view.GetTile(new GridPlace(0, 3)));
    }

    [Fact]
    public void WhoeverIsBehindAWallIsInNoViewAndTheirCoinsNeverAre()
    {
        StepsSight game = new(
            Map, [new StepsPerson(Side: 0, new GridPlace(4, 2), Coins: 3), new StepsPerson(Side: 1, new GridPlace(6, 2), Coins: 5)], sight: 4);
        Assert.Null(game.Views[0].FindPiece(1));
        Assert.Equal(5, game.Views[1].FindPiece(1)!.Value.What.Coins);

        game.Move(1, new GridPlace(4, 0));

        Assert.Equal(new GridPlace(4, 0), game.Views[0].FindPiece(1)!.Value.Area.Place);
        Assert.Null(game.Views[0].FindPiece(1)!.Value.What.Coins);
    }
}
