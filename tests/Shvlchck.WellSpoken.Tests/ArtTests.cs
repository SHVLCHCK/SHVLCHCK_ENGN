// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Games.WellSpoken.Art;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>The pictures come from code, so a change by hand would be lost the next time.</summary>
public sealed class ArtTests
{
    private const string HowToDrawThem =
        "Run this from the repository folder:\ndotnet run --project games/prototypes/WellSpoken/art -- games/prototypes/WellSpoken/src/data";

    /// <summary>Many graphics cards take no picture that is wider or higher.</summary>
    private const int LargestSide = 8192;

    public static TheoryData<string> People => [.. AllArt.People.Select(person => person.Name)];

    [Theory]
    [MemberData(nameof(People))]
    public void ThePicturesMatchTheCodeThatDrawsThem(string name)
    {
        using GameData data = GameData.Open(typeof(WellSpokenGame).Assembly);
        FigureSheet sheet = FigureSheet.Create(AllArt.People.Single(person => person.Name == name));
        Image saved = Image.Load(data, sheet.PictureName);

        Assert.InRange(saved.Width, 1, LargestSide);
        Assert.InRange(saved.Height, 1, LargestSide);
        string? difference = PictureComparison.DescribeDifference(saved, sheet.CreateImage());
        Assert.True(difference is null, $"{sheet.PictureName}: {difference} {HowToDrawThem}");
        string text = File.ReadAllText(Path.Combine(TestFiles.GameFolder, sheet.TextName)).ReplaceLineEndings("\n");
        Assert.True(text == sheet.CreateText().ReplaceLineEndings("\n"), $"{sheet.TextName} is not what the code writes. {HowToDrawThem}");
        Assert.Empty(TestFiles.Game.Figures[name].FindMistakes(saved.Width, saved.Height));
    }

    [Fact]
    public void ThePlacesTheThingsAndTheJarsMatchTheCodeThatDrawsThem()
    {
        using GameData data = GameData.Open(typeof(WellSpokenGame).Assembly);
        ScenerySheet sheet = ScenerySheet.Create();

        Assert.All(sheet.CreateImages(), picture =>
        {
            string? difference = PictureComparison.DescribeDifference(Image.Load(data, picture.Name), picture.Image);
            Assert.True(difference is null, $"{picture.Name}: {difference} {HowToDrawThem}");
            Assert.InRange(Math.Max(picture.Image.Width, picture.Image.Height), 1, LargestSide);
        });
        string text = File.ReadAllText(Path.Combine(TestFiles.GameFolder, ScenerySheet.TextName)).ReplaceLineEndings("\n");
        Assert.True(text == sheet.CreateText().ReplaceLineEndings("\n"), $"{ScenerySheet.TextName} is not what the code writes. {HowToDrawThem}");
    }

    /// <summary>The export command makes the icon of the program from this picture, and needs exactly this size.</summary>
    [Fact]
    public void TheGameHasItsIcon()
    {
        using GameData data = GameData.Open(typeof(WellSpokenGame).Assembly);
        Image icon = IconArt.Draw();

        Assert.Equal(IconArt.PictureName, data.ReadGameFile().Icon);
        Assert.Equal((1024, 1024), (icon.Width, icon.Height));
        Assert.Equal(0f, icon.GetPixel(0, 0).Alpha);
        string? difference = PictureComparison.DescribeDifference(Image.Load(data, IconArt.PictureName), icon);
        Assert.True(difference is null, $"{IconArt.PictureName}: {difference} {HowToDrawThem}");
    }

    [Fact]
    public void EverybodyInTheCastWhoIsNoJarIsDrawn()
    {
        Assert.Equal(AllArt.People.Select(person => person.Name).Order(), TestFiles.Game.Figures.Keys.Order());
    }
}
