// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary;
using Shvlchck.Tests.Shared;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>Every picture of the library on its card and large, and how large each one is drawn.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class PictureTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryPictureShowsOnItsCardAndLarge(bool isReserved)
    {
        using TestEditor editor = new();
        editor.OpenTab(isReserved ? EditorPage.Reserved : EditorPage.All);
        editor.FinishReading();
        ChosenPicture chosen = editor.Editor.Chosen;
        Assert.NotEmpty(editor.Page.Found);

        foreach (LibraryPicture picture in editor.Page.Found)
        {
            Assert.True(editor.Editor.Cards.Get(picture) is not null, $"{picture.Name} has an empty card.");

            editor.Choose(picture);
            editor.FinishReading();
            Assert.Equal(picture, chosen.Picture);
            Assert.True(chosen.Shown is not null, $"{picture.Name}: {chosen.Problem}");
            Assert.Null(chosen.Problem);
        }
    }

    [Fact]
    public void EveryMovementAndEveryPieceCanBeShownLarge()
    {
        using GameData data = EditorDataTests.OpenData();
        PictureMaker maker = new(data.Read(EditorFile.FileName, EditorFile.Format), stepsPerSecond: 60);

        foreach (LibraryPicture picture in LibraryPictures.Load(data).Pictures)
        {
            PictureContents contents = PictureContents.Read(data, picture);

            foreach (string part in PictureMaker.FindParts(contents))
            {
                Assert.NotNull(maker.PrepareChosen(contents, part));
            }
        }
    }

    /// <summary>A texture goes on at its other side. Without empty pixels around it, the top of a wall would show faintly below the wall.</summary>
    [Theory]
    [InlineData("cartoon-high-wall")]
    [InlineData("red-house")]
    public void AStillPictureHasEmptyPixelsAroundIt(string name)
    {
        using TestEditor editor = new();
        editor.FinishReading();
        editor.Choose(editor.Page.Found.Single(picture => picture.Name == name));
        editor.FinishReading();

        ShownPicture shown = editor.Editor.Chosen.Shown!;
        Sprite sprite = shown.GetSprite(scale: 0.3f);

        PixelRegion region = Assert.NotNull(sprite.Region);
        Assert.Equal(shown.Size, new Vector2(region.Width, region.Height));
        Assert.Equal((8, 8), (region.X, region.Y));
        Assert.Equal((region.Width + 16, region.Height + 16), (sprite.Sheet.Texture.Width, sprite.Sheet.Texture.Height));
    }

    [Theory]
    [InlineData("baker", "walk-down")]
    [InlineData("side-frog", null)]
    [InlineData("cartoon-bee", "fly")]
    [InlineData("red-house", null)]
    public void TheMovementThatSaysMostIsFound(string name, string? expected)
    {
        using GameData data = EditorDataTests.OpenData();
        string? found = PictureMaker.FindMovement(PictureContents.Read(data, LibraryPictures.Load(data).FindByName(name)!));

        // The frog has movements with names of its own, so only one that exists can be asked for.
        Assert.Equal(name == "side-frog" || expected is not null, found is not null);
        Assert.Equal(expected ?? found, found);
    }

    [Theory]
    [InlineData("walk-down", "walk", "down")]
    [InlineData("attack-down-2", "attack", "down-2")]
    [InlineData("sit", "sit", "")]
    [InlineData("lie-down-left", "lie-down", "left")]
    public void TheNameOfAMovementHasTwoParts(string name, string movement, string side)
    {
        MovementName read = MovementName.Read(name);

        Assert.Equal(new MovementName(movement, side), read);
        Assert.Equal(name, read.Write());
    }

    [Theory]
    [InlineData(32, 32, 100, 100, true, 4, 3f)]
    [InlineData(32, 32, 1000, 1000, true, 4, 4f)]
    [InlineData(200, 100, 100, 100, true, 4, 0.5f)]
    [InlineData(100, 100, 150, 400, false, 4, 1.5f)]
    public void PixelArtIsEnlargedOnlyByWholeNumbers(int width, int height, int roomWidth, int roomHeight, bool isPixelArt, float most, float expected)
    {
        Assert.Equal(expected, PicturePainter.FindScale(new Vector2(width, height), new Vector2(roomWidth, roomHeight), isPixelArt, most));
    }

    [Fact]
    public void APersonStandsOnlyBesideWhatHasASize()
    {
        using TestEditor editor = new();

        foreach ((string name, bool hasPerson) in new[] { ("red-house", true), ("side-tree", true), ("baker", true), ("talking-baker", false), ("cartoon-chest", false), ("cartoon-bee", false), ("cartoon-baker", false) })
        {
            editor.Choose(editor.Editor.Library.FindByName(name)!);
            editor.FinishReading();
            Assert.Equal((name, hasPerson), (name, editor.Editor.Chosen.Person is not null));
        }
    }

    [Theory]
    [InlineData("Baker")]
    [InlineData("Cartoon baker")]
    [InlineData("Cartoon bee")]
    public void ACardMovesOnlyWhileTheMouseIsOnIt(string name)
    {
        using TestEditor editor = new();
        editor.FinishReading();
        editor.Choose(editor.Editor.Library.FindByName("red-house")!);
        ShownPicture shown = editor.Editor.Cards.Get(editor.Page.Found.Single(picture => picture.Card.Name == name))!;
        editor.GiveKeyboardTo(name);
        editor.GiveKeyboardTo("search");
        object still = Look();

        editor.Play("wait 30 steps");
        Assert.Equal(still, Look());

        editor.PointAt(name, y: 0.3f);
        Assert.Contains(Enumerable.Range(0, 60), _ =>
        {
            editor.Play("wait 1 step");
            return !Equals(still, Look());
        });

        editor.MoveTo(new Vector2(2f, 2f));
        editor.Play("wait 2 steps");
        Assert.Equal(still, Look());

        object Look()
        {
            return shown is MovingPicture moving ? moving.Frame : ((FigurePicture)shown).IsStill;
        }
    }

    /// <summary>A picture that is drawn again in other colors must not begin its movement anew.</summary>
    [Theory]
    [InlineData("talking-baker")]
    [InlineData("cartoon-baker")]
    public void AnotherDrawingGoesOnWhereTheOneBeforeWas(string name)
    {
        using TestEditor editor = new();
        using GameData data = EditorDataTests.OpenData();
        LibraryPicture picture = editor.Editor.Library.FindByName(name)!;
        ChosenPicture chosen = editor.Editor.Chosen;
        editor.Choose(picture);
        editor.FinishReading();
        object first = Look(chosen.Shown!);
        editor.Play("wait 25 steps");
        ShownPicture before = chosen.Shown!;
        Assert.NotEqual(first, Look(before));

        chosen.ShowAgain(PictureContents.Read(data, picture), recolor: null);
        chosen.Wait();
        chosen.TakeOver();

        Assert.NotSame(before, chosen.Shown);
        Assert.Equal(Look(before), Look(chosen.Shown!));

        static object Look(ShownPicture shown)
        {
            return shown is MovingPicture moving ? moving.Frame : ((FigurePicture)shown).Moment;
        }
    }

    /// <summary>The toad hops high, and its picture has to have room for that.</summary>
    [Fact]
    public void AFigureStaysInItsPictureWhenItJumps()
    {
        using TestEditor editor = new(canDraw: true);
        SavedPicture.Draw(editor.TakeScreenshot);
        editor.Choose(editor.Editor.Library.FindByName("cartoon-toad")!);
        editor.FinishReading();
        ScreenArea area = editor.Get("large picture").Area;
        HashSet<Color> edge = [];

        for (int moment = 0; moment < 15; moment++)
        {
            editor.Play("wait 4 steps");
            Image page = editor.TakeScreenshot();
            edge.UnionWith(Enumerable.Range((int)area.Left + 2, (int)area.Width - 4).Select(x => page.GetPixel(x, (int)area.Top + 2)));
        }

        Assert.Single(edge);
    }

    [Fact]
    public void AFileWithAMistakeSaysSoAndTheRestStillWorks()
    {
        using LibraryCopy copy = new("red-house", "blue-house", "talking-baker", "cartoon-baker");
        File.WriteAllText(copy.PathTo("blue-house/blue-house.png"), "This is no picture.");
        using GameData data = copy.Open();
        using TestEditor editor = new(data: data);
        editor.FinishReading();

        editor.Choose(editor.Editor.Library.FindByName("blue-house")!);
        editor.FinishReading();
        Assert.Null(editor.Editor.Chosen.Shown);
        Assert.NotNull(editor.Editor.Chosen.Problem);

        editor.Choose(editor.Editor.Library.FindByName("red-house")!);
        editor.FinishReading();
        Assert.NotNull(editor.Editor.Chosen.Shown);
        Assert.Null(editor.Editor.Chosen.Problem);
    }

    [Fact]
    public void ANewPictureInTheLibraryNeedsNothingElse()
    {
        using LibraryCopy copy = new("red-house", "talking-baker", "cartoon-baker");
        copy.AddAs("red-house", "my-house", card => card["name"] = "My own house");
        using GameData data = copy.Open();
        using TestEditor editor = new(data: data);
        Assert.Contains("my-house", editor.Found);

        editor.Choose(editor.Editor.Library.FindByName("my-house")!);
        editor.FinishReading();
        Assert.NotNull(editor.Editor.Chosen.Shown);
        Assert.Contains("pictures my-house ", editor.Editor.ChosenPanel.Command);
    }
}
