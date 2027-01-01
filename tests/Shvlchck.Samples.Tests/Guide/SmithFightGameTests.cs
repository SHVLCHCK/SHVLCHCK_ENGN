// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about a picture instead of a block.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class SmithFightGameTests
{
    /// <summary>A place of Common Ground brings these files into a game.</summary>
    private static readonly string[] PlaceFiles =
    [
        BlocksLook.FileName, "fights/from-above/placeholder_moves.json", "fights/from-above/placeholder_enemies.json",
    ];

    [Fact]
    public void ThePlayerIsThePictureAndNoBlock()
    {
        using GuideGameData folder = new([]);
        folder.AddPictures("smith");
        AddPlaceFiles(folder);

        using HeadlessGame<SmithFightGame> game = HeadlessGame.Start(
            start => new SmithFightGame(start), data: folder.Data, screenSize: new(640, 384), canTakeScreenshots: true);
        game.Play("wait 2 steps");
        Image picture = game.TakeScreenshot();

        BlocksLook look = folder.Data.Read(BlocksLook.FileName, BlocksLook.Format);
        int blockPixels = CountPixels(picture, color => color == look.Player);
        int otherPixels = CountPixels(picture, color => color != look.Floor && color != look.Outside);
        Assert.Equal(0, blockPixels);
        Assert.InRange(otherPixels, 300, 6000);
    }

    private static int CountPixels(Image picture, Func<Color, bool> isWanted)
    {
        return Enumerable.Range(0, picture.Height).Sum(y => Enumerable.Range(0, picture.Width).Count(x => isWanted(picture.GetPixel(x, y))));
    }

    private static void AddPlaceFiles(GuideGameData folder)
    {
        foreach (string file in PlaceFiles)
        {
            string target = Path.Combine(folder.FolderPath, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(SavedSchema.FindRepository(), "games/Spaces/src/data", file), target);
        }
    }
}
