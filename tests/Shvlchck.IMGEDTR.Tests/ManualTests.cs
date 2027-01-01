// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;
using Shvlchck.Editors.IMGEDTR.Manual;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>The manual must say and show what the editor does now, so these tests compare the two.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed partial class ManualTests
{
    private const string TakeAgain = "Run 'dotnet run -c Release --project editors/IMGEDTR/manual' to make the pictures again, and look at them.";

    private static readonly IReadOnlyDictionary<string, string> pages = Directory.EnumerateFiles(ManualFolder.Pages, "*.md")
        .ToDictionary(file => Path.GetFileName(file), file => File.ReadAllText(file).ReplaceLineEndings("\n"));

    public static TheoryData<string> PictureNames => [.. ManualPicture.All.Select(picture => picture.File)];

    [Theory]
    [MemberData(nameof(PictureNames))]
    public void APictureIsAsMade(string name)
    {
        Image saved = ReadPicture(File.ReadAllBytes(Path.Combine(ManualFolder.Pages, name)), name);

        Image made = SavedPicture.Draw(() => ReadPicture(ManualPicture.All.Single(picture => picture.File == name).Take(), name));

        string? difference = PictureComparison.DescribeDifference(saved, made);
        Assert.True(difference is null, $"{name}: {difference} {TakeAgain}");
    }

    [Fact]
    public void EveryPictureIsThereHasATextAndIsUsed()
    {
        string[] files = [.. Directory.EnumerateFiles(ManualFolder.Pages, "*.png").Select(file => Path.GetFileName(file))];
        Match[] shown = [.. pages.Values.SelectMany(text => Pictures().Matches(text))];

        Assert.Equal(ManualPicture.All.Select(picture => picture.File).Order(), files.Order());
        Assert.Equal(files.Order(), shown.Select(picture => picture.Groups["file"].Value).Order());
        Assert.All(shown, picture => Assert.True(picture.Groups["text"].Value.Length > 15, $"{picture.Value} needs a text that says what one sees."));
    }

    [Fact]
    public void EveryPageIsInTheListAndLeadsBack()
    {
        foreach ((string file, string text) in pages.Where(page => page.Key != "README.md"))
        {
            Assert.Contains($"]({file})", pages["README.md"]);
            Assert.EndsWith("[Back to the manual](README.md)\n", text);
        }
    }

    /// <summary>A bold word in a list or a sentence is a name on the screen. So a control that has another name by now is found here.</summary>
    [Fact]
    public void EveryBoldNameIsInTheEditor()
    {
        HashSet<string> names = ListNames();
        string[] unknown =
        [
            .. pages.SelectMany(page => BoldNames().Matches(page.Value).Select(name => name.Groups["name"].Value)
                .Where(name => !name.EndsWith('.') && !names.Contains(name))
                .Select(name => $"{page.Key}: {name}")).Distinct(),
        ];

        Assert.True(unknown.Length == 0, $"The editor does not have these names, which the manual has in bold:\n{string.Join('\n', unknown)}");
    }

    private static HashSet<string> ListNames()
    {
        string panels = Path.Combine(ManualFolder.Editor, "..", "..", "src", "Shvlchck.Panels");
        HashSet<string> names = [];

        // The bar at the top and the choice of a game belong to the engine.
        foreach (string file in Directory.EnumerateFiles(Path.Combine(ManualFolder.Editor, "src"), "*.cs", SearchOption.AllDirectories)
            .Concat([Path.Combine(panels, "ToolScreen.Programs.cs"), Path.Combine(panels, "GameChoice.cs")]))
        {
            names.UnionWith(Texts().Matches(File.ReadAllText(file)).Select(text => text.Groups["text"].Value.Split("##")[0]));
        }

        // The roof is a color of the house in the picture.
        names.Add("Roof");
        return names;
    }

    private static Image ReadPicture(byte[] file, string name)
    {
        return Image.FromPng(file, name);
    }

    [GeneratedRegex(@"!\[(?<text>[^\]]*)\]\((?<file>[^)]*)\)")]
    private static partial Regex Pictures();

    [GeneratedRegex(@"\*\*(?<name>[^*\n]+)\*\*")]
    private static partial Regex BoldNames();

    [GeneratedRegex("\"(?<text>[^\"\\n]*)\"")]
    private static partial Regex Texts();
}
