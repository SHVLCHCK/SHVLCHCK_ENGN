// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A game shows a picture of each kind that the library has, without a reader of its own. The farm has the other kinds.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class PictureKindsTests : IDisposable
{
    private readonly GuideGameData folder = new("picture-kinds");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void CartoonsStandInA3DWorld()
    {
        folder.AddPictures("cartoon-baker", "cartoon-chest", "cartoon-tree", "cartoon-boards");

        SavedPicture.AssertLooksLike("PictureKinds.png", Draw(start => new PictureKindsGame(start)));
    }

    [Fact]
    public void ALevelFromTheSideHasItsGroundAndThings()
    {
        folder.AddPictures("side-ground", "side-tree", "side-vine", "side-beetle", "far-hills");
        TileShape[,] shapes = MapDrawing.ReadShapes(
        [
            "................####",
            "................####",
            "....................",
            "....................",
            "......===...........",
            "....................",
            "....................",
            "#####b........d#####",
            "######b......d######",
            "####################",
        ]);
        TileMap map = new(shapes, [new TileMark("tree", 1, 3), new TileMark("tree", 16, 3), new TileMark("vine", 18, 7), new TileMark("beetle", 9, 1)]);

        SavedPicture.AssertLooksLike("PictureSide.png", Draw(start => new PictureSideGame(start, map)));
    }

    private Image Draw<TGame>(Func<GameStart, TGame> create)
        where TGame : Game
    {
        return SavedPicture.Draw(() =>
        {
            using HeadlessGame<TGame> game = HeadlessGame.Start(create, data: folder.Data, screenSize: new(640, 320), canTakeScreenshots: true);
            game.Play("wait 10 steps");
            return game.TakeScreenshot();
        });
    }
}
