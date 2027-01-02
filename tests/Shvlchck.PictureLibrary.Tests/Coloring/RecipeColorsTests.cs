// 270101_code
// 270101_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.PictureLibrary.Tests.Coloring;

public sealed class RecipeColorsTests
{
    private static readonly Color Blue = Core.DataColorConverter.Read("#3366b3")!.Value;

    private const string House = """
        {
          "outline": "#0f0c14",
          "materials": {
            "shadow": { "line": "#0f0c1455", "dark": "#0f0c1455", "middle": "#0f0c1455", "light": "#0f0c1455" },
            "plaster": { "line": "#7e6c58", "dark": "#c3af90", "middle": "#e2d3b4", "light": "#f2e8d0" },
            "redRoof": { "line": "#4c1f1e", "dark": "#803730", "middle": "#a64f3f",   "light": "#c87358" }
          }
        }
        """;

    private const string Wall = """
        {
          "earth": { "floor": { "dark": "#5a4036", "middle": "#64483b", "light": "#6e5042", "pebbleColor": "#8a6c5a" } },
          "walls": { "stones": { "gapColor": "#241c22", "stones": ["#66575c", "#72626a", "#5c4e55"] } },
          "panels": { "boards": { "wood": "#a86b38", "rail": "#6e4022" } }
        }
        """;

    [Fact]
    public void PeopleReadPlainNamesAndTheShadowAndTheOutlineComeLast()
    {
        Assert.Equal(["Walls", "Roof", "Shadow", "Outline"], Names(Read(House)));
        Assert.Equal(["Floor", "Pebbles", "Stones", "Gaps", "Wood", "Rail"], Names(Read(Wall, "surfaces.json")));
    }

    [Theory]
    [InlineData("baker", "redCloth blueCloth skin", "Cloth 1, Cloth 2, Skin")]
    [InlineData("toad", "toad toadSkin toadThroat", "Toad, Skin, Throat")]
    [InlineData("honey-badger", "badgerFur looseEarth ink", "Fur, Loose earth, Dark lines")]
    [InlineData("berry", "red", "Red")]
    public void NamesLeaveOutTheColorAndTheAnimal(string picture, string names, string expected)
    {
        Assert.Equal(expected, string.Join(", ", ColorNames.Find(names.Split(' '), picture)));
    }

    /// <summary>Every color of the whole library has a name that no other one in its picture has.</summary>
    [Fact]
    public void EveryPictureWithARecipeHasColorsWithNames()
    {
        using GameData data = GameData.OpenFolder(RealLibrary.Folder);

        foreach (LibraryPicture picture in RealLibrary.Shelf.Pictures.Where(picture => RecipeColors.FindReasonAgainst(picture) is null))
        {
            RecipeColors colors = PictureRecolor.Read(data, picture).ReadColors();

            Assert.NotEmpty(colors.Groups);
            Assert.Equal(colors.Groups.Count, Names(colors).Distinct().Count());
            Assert.All(colors.Groups, group => Assert.Equal(group.Tones.Count, group.Tones.Select(tone => tone.Name).Distinct().Count()));
            Assert.False(colors.IsChanged);
        }
    }

    [Fact]
    public void WhatCannotBeChangedSaysWhyInOneLine()
    {
        LibraryPicture code = RealLibrary.Shelf.Pictures.First(picture => picture.Card.Recipe == PictureRecipe.Code);
        LibraryPicture finished = code with { Card = code.Card with { Recipe = null } };

        Assert.Contains("a program draws it", RecipeColors.FindReasonAgainst(code));
        Assert.Contains("only the finished picture", RecipeColors.FindReasonAgainst(finished));
    }

    [Fact]
    public void ChangingOneColorChangesItsFourTonesAndNothingElseInTheFile()
    {
        RecipeColors first = Read(House);
        ColorGroup roof = Find(first, "Roof");

        RecipeColors changed = first.With(roof.WithColor(Blue));

        string[] before = House.Split('\n');
        string[] after = changed.WriteText().Split('\n');
        Assert.True(changed.IsChanged);
        Assert.False(first.IsChanged);
        Assert.Contains("\"middle\": \"#3366b3\",   \"light\"", after[5]);
        Assert.Equal(before.Where((_, line) => line != 5), after.Where((_, line) => line != 5));
        Assert.All(Find(changed, "Roof").Tones.Zip(roof.Tones), pair => Assert.NotEqual(pair.Second.Color, pair.First.Color));
    }

    [Fact]
    public void OneToneCanBeSetAloneAndStaysInTheNextColor()
    {
        ColorGroup roof = Find(Read(House), "Roof");

        ColorGroup changed = roof.WithTone(3, new Color(1f, 1f, 0.9f));

        Assert.Equal(roof.Tones.Take(3), changed.Tones.Take(3));
        Assert.Equal(changed.Tones, changed.WithColor(Blue).WithColor(roof.Color).Tones);
    }

    /// <summary>While somebody drags through the colors, each place is worked out from the first tones and not from the last ones.</summary>
    [Fact]
    public void BlackOnTheWayDoesNotTakeTheShadingAway()
    {
        RecipeColors first = Read(House);
        ColorGroup roof = Find(first, "Roof");

        RecipeColors back = first.With(roof.WithColor(Color.Black).WithColor(Color.White).WithColor(roof.Color));

        Assert.Equal(first, back);
        Assert.Equal(House, back.WriteText());
    }

    [Fact]
    public void AShadowStaysSeeThrough()
    {
        RecipeColors first = Read(House);

        string text = first.With(Find(first, "Shadow").WithColor(Blue)).WriteText();

        Assert.Equal(4, text.Split("#3366b355").Length - 1);
    }

    [Fact]
    public void StonesKeepTheirDifferencesAndASingleColorIsJustTheNewOne()
    {
        RecipeColors first = Read(Wall, "surfaces.json");

        RecipeColors changed = first.With(Find(first, "Stones").WithColor(Blue)).With(Find(first, "Gaps").WithColor(Color.White));

        Assert.Contains("\"stones\": [\"#3366b3\", \"#", changed.WriteText());
        Assert.Contains("\"gapColor\": \"#ffffff\"", changed.WriteText());
        Assert.Equal(3, Find(changed, "Stones").Tones.Select(tone => tone.Color).Distinct().Count());
    }

    [Fact]
    public void WhatCoversMostOfThePictureComesFirstAndWhatNobodySeesIsLeftOut()
    {
        Image picture = new(3, 1);
        picture.SetPixel(0, 0, Find(Read(House), "Roof").Color);
        picture.SetPixel(1, 0, Find(Read(House), "Roof").Color);
        picture.SetPixel(2, 0, Find(Read(House), "Outline").Color);

        Assert.Equal(["Roof", "Outline"], Names(Read(House).SortBy([picture])));
    }

    [Fact]
    public void ARecipeWithoutColorsIsNamed()
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => RecipeColors.Read(new Dictionary<string, byte[]>(), "oak"));

        Assert.Contains("'oak' has no colors.json", exception.Message);
    }

    [Fact]
    public void ColorsInOtherFilesAreFixed()
    {
        Dictionary<string, byte[]> recipe = new()
        {
            ["colors.json"] = Encoding.UTF8.GetBytes("""{ "colors": { "wood": { "middle": "#a86b38" } } }"""),
            ["things.json"] = Encoding.UTF8.GetBytes("""{ "lines": { "color": "#1a0f14" }, "size": 3 }"""),
        };

        RecipeColors colors = RecipeColors.Read(recipe, "rope");

        Assert.Equal([DataColorConverter.Read("#1a0f14")!.Value], colors.FixedColors);
        Assert.Equal(colors.FixedColors, colors.With(colors.Groups[0].WithColor(Color.White)).FixedColors);
        Assert.Equal([1, 0], colors.ListAll().Select(color => color.Material));
    }

    private static RecipeColors Read(string text, string fileName = "colors.json")
    {
        return RecipeColors.Read(new Dictionary<string, byte[]> { [fileName] = Encoding.UTF8.GetBytes(text) }, "red-house");
    }

    private static ColorGroup Find(RecipeColors colors, string name)
    {
        return colors.Groups.Single(group => group.Name == name);
    }

    private static IEnumerable<string> Names(RecipeColors colors)
    {
        return colors.Groups.Select(group => group.Name);
    }
}
