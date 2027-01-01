// 270101_code
// 270101_documentation
using Shvlchck.Animation;
using Shvlchck.CartoonArt;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Tests;

/// <summary>Cartoons whose movements are one picture after the other, with the bee as the example.</summary>
public sealed class CartoonMotionsTests
{
    private const string Bee = "cartoon-bee";
    private const int FramesOfABeat = 8;

    [Fact]
    public void AMovementBeginsWithTheThingAsItsFileHasIt()
    {
        using GameData recipe = OpenRecipe();
        Image still = CartoonThings.Draw(recipe, "things.json").Values.Single();

        CartoonPicture first = Draw(recipe, 4, Swing(["near-wing"], turned: [-120f, 0f, 0f]))[0];

        Assert.Equal(still.ToPng(), first.Image.ToPng());
    }

    [Fact]
    public void WhatSwingsIsFarthestInTheMiddleAndComesBackTheSameWay()
    {
        using GameData recipe = OpenRecipe();
        IReadOnlyList<CartoonPicture> pictures = Draw(recipe, 4, Swing(null, moved: [0f, 2f, 0f]));

        // Two units are ten pixels. Halfway there, it is half as high.
        Assert.Equal([0, 5, 10, 5], pictures.Select(picture => picture.HangsY - pictures[0].HangsY));
        Assert.All(pictures, picture => Assert.Equal(pictures[0].HangsX, picture.HangsX));
    }

    [Fact]
    public void OnlyTheNamedPartsMove()
    {
        using GameData recipe = OpenRecipe();
        IReadOnlyList<CartoonPicture> pictures = Draw(recipe, 2, Swing(["near-wing", "far-wing"], moved: [0f, 5f, 0f]));

        Assert.True(pictures[1].HangsY > pictures[0].HangsY);
        Assert.Equal(pictures[0].Image.Height - pictures[0].HangsY, pictures[1].Image.Height - pictures[1].HangsY);
    }

    [Fact]
    public void AMistakeInAMovementIsExplained()
    {
        using GameData recipe = OpenRecipe();

        Assert.Contains("'wing', which is not in the picture", Assert.Throws<ShvlchckException>(() => Draw(recipe, 2, Swing(["wing"]))).Message);
        Assert.Contains("need three numbers", Assert.Throws<ShvlchckException>(() => Draw(recipe, 2, Swing(null, moved: [1f]))).Message);
    }

    [Fact]
    public void TheBeeBeatsItsWingsAndHoversInEveryRoundWithoutAJump()
    {
        using GameData data = GameData.OpenFolder(RealLibrary.Folder);
        AnimationSheet sheet = AnimationSheet.Load(data, LibraryPictures.GetPath(Bee, $"{Bee}.json"), "fly");
        SpriteAnimation fly = sheet["fly"];
        int[] tops = [.. Enumerable.Range(0, fly.FrameCount).Select(frame => FindTop(sheet, fly.GetCell(frame)))];

        Assert.True(fly.Repeats);
        Assert.Equal(0, fly.FrameCount % FramesOfABeat);

        for (int beat = 0; beat < fly.FrameCount; beat += FramesOfABeat)
        {
            // With its wings down, it is much lower than with its wings up.
            Assert.True(tops[beat + (FramesOfABeat / 2)] > tops[beat] + 15, $"The wings are not down in frame {beat + (FramesOfABeat / 2)}.");
        }

        // It is highest in the middle, by about the five pixels of its file.
        Assert.InRange(tops[0] - tops[fly.FrameCount / 2], 4, 6);
    }

    private static int FindTop(AnimationSheet sheet, int cell)
    {
        PixelRegion frame = sheet.GetFrame(cell);
        return Enumerable.Range(0, frame.Height).First(
            y => Enumerable.Range(0, frame.Width).Any(x => sheet.Picture.GetPixel(frame.X + x, frame.Y + y).Alpha > 0.5f));
    }

    private static CartoonSwing Swing(IReadOnlyList<string>? parts, IReadOnlyList<float>? turned = null, IReadOnlyList<float>? moved = null)
    {
        return new CartoonSwing { Parts = parts, Times = 1, Turned = turned, Moved = moved };
    }

    private static IReadOnlyList<CartoonPicture> Draw(GameData recipe, int frames, CartoonSwing swing)
    {
        CartoonColorsFile colors = recipe.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        CartoonMotions motions = new(CartoonFigure.Load(recipe, "things.json", colors));
        return motions.Draw("test", new CartoonMotion { Frames = frames, FramesPerSecond = 60, Repeats = true, Swings = [swing] });
    }

    private static GameData OpenRecipe()
    {
        return GameData.OpenFolder(Path.Combine(RealLibrary.Folder, LibraryPictures.GetPath(Bee, LibraryPictures.RecipeFolder)));
    }
}
