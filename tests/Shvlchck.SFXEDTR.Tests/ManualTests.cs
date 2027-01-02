// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The manual must say what the editor does now, so these tests compare the two.</summary>
public sealed partial class ManualTests
{
    private const string TakeAgain = "Run 'dotnet run --project editors/SFXEDTR/manual' to make the pictures and the tables again.";

    private static readonly IReadOnlyDictionary<string, string> pages = Directory.EnumerateFiles(ManualFiles.Folder, "*.md")
        .ToDictionary(file => Path.GetFileName(file), file => File.ReadAllText(file).ReplaceLineEndings("\n"));

    public static TheoryData<string> WalkthroughNames => [.. Walkthrough.All.Select(walkthrough => walkthrough.Page)];

    [Fact]
    public void EveryLinkLeadsToAHeadingThatIsThere()
    {
        foreach ((string page, string text) in pages)
        {
            foreach (Match link in Links().Matches(text))
            {
                string target = link.Groups["file"].Value is { Length: > 0 } file ? file : page;
                string path = Path.GetFullPath(Path.Combine(ManualFiles.Folder, target));
                string heading = link.Groups["heading"].Value;

                Assert.True(File.Exists(path), $"{page} has a link to {target}, which does not exist.");
                Assert.True(
                    heading.Length == 0 || ListHeadings(File.ReadAllText(path)).Contains(heading), $"{page} has a link to {target}#{heading}, and there is no such heading.");
            }
        }
    }

    [Fact]
    public void EveryPageLeadsBackToTheFirstOne()
    {
        Assert.All(pages.Where(page => page.Key != "README.md"), page => Assert.EndsWith("[Back to the manual](README.md)\n", page.Value));
    }

    [Fact]
    public void EveryPictureIsThereHasATextAndIsUsed()
    {
        string[] taken =
        [
            .. ManualPicture.All.Select(picture => picture.File),
            .. Walkthrough.All.SelectMany(walkthrough => Follow(walkthrough).Steps.Select((_, index) => walkthrough.FindPicture(index + 1))),
        ];
        string[] files = [.. Directory.EnumerateFiles(ManualFiles.Folder).Select(file => Path.GetFileName(file)).Where(file => !file.EndsWith(".md", StringComparison.Ordinal))];
        Match[] shown = [.. pages.Values.SelectMany(text => Pictures().Matches(text))];

        Assert.Equal(taken.Order(StringComparer.Ordinal), files.Order(StringComparer.Ordinal));
        Assert.Empty(files.Except(shown.Select(picture => picture.Groups["file"].Value)));
        Assert.All(shown, picture => Assert.True(picture.Groups["text"].Value.Length > 15, $"{picture.Value} needs a text that says what one sees."));
    }

    [Fact]
    public void EveryPageThatTheProgramWritesIsCurrent()
    {
        Assert.All(MadePage.All, page => Assert.True(page.Write() == pages[page.File], $"{page.File} is not current. {TakeAgain}"));
    }

    /// <summary>A bold word is a name on the screen. So a control that no longer exists, or has another name, is found here.</summary>
    [Fact]
    public void EveryBoldNameIsInTheEditor()
    {
        HashSet<string> names = ListNames();
        string[] unknown =
        [
            .. pages.SelectMany(page => BoldNames().Matches(page.Value).Select(name => name.Groups["name"].Value)
                .Where(name => !names.Contains(name))
                .Select(name => $"{page.Key}: {name}")).Distinct(),
        ];

        Assert.True(unknown.Length == 0, $"The editor does not have these names, which the manual has in bold:\n{string.Join('\n', unknown)}");
    }

    [Fact]
    public void EveryPageThemeAndKindOfTheEditorIsInTheManual()
    {
        string all = string.Concat(pages.Values);
        string[] names =
        [
            "Library", "Sounds", "Effect", "Scenes", "Simple", "Parts", "Every number", "Variations",
            .. PartKind.All.Select(kind => kind.ShownName),
            .. Enum.GetValues<EffectTheme>().Select(EffectNames.Describe),
        ];

        Assert.All(names, name => Assert.Contains($"**{name}**", all));
    }

    [Fact]
    public void EveryKeyOfTheEditorIsInTheTable()
    {
        JsonNode input = JsonNode.Parse(File.ReadAllText(Path.Combine(ManualFiles.EditorFolder, "src", "data", "input.json")))!;
        IEnumerable<string> keys = input["actions"]!.AsObject().SelectMany(action => action.Value!.AsArray())
            .Select(key => key!.GetValue<string>())
            .Where(key => key.StartsWith("key", StringComparison.Ordinal));

        Assert.All(keys, key => Assert.Contains($"| {key[3..]} |", pages["Keys.md"]));
    }

    /// <summary>What the editor can say must be explained. Hints are left out, because each one explains itself.</summary>
    [Theory]
    [InlineData("Editing/EffectPage.cs", "At most ")]
    [InlineData("Editing/EffectControls.cs", "How ")]
    [InlineData("Editing/GameCopies.cs")]
    [InlineData("Editing/PartDetails.cs", "… Everything with the same name", "Add … to …", "Remove … from …")]
    [InlineData("Editing/PartsList.cs", "Draws it ", "…   ……")]
    [InlineData("Library/EffectLibrary.cs")]
    [InlineData("Library/NewEffect.cs")]
    [InlineData("Library/LibraryPage.cs", "… … with ", "Rest the mouse", "Click one")]
    [InlineData("EffectsEditor.cs", "The editor has not", "The program stopped", ", ")]
    [InlineData("../../../src/Shvlchck.Core/Data/GameFolder.cs")]
    [InlineData("../../../src/Shvlchck.Panels/GameChoice.cs")]
    public void EveryMessageIsExplained(string file, params string[] leftOut)
    {
        string code = File.ReadAllText(Path.Combine(ManualFiles.EditorFolder, "src", file));
        string withoutHints = Hints().Replace(code, "");
        string known = Simplify(pages["Problems.md"]);

        Assert.All(
            SentenceFinder.Find(withoutHints).Where(message => !leftOut.Any(start => message.StartsWith(start, StringComparison.Ordinal))),
            message => Assert.True(known.Contains(Simplify(message.Trim()), StringComparison.Ordinal), $"Problems.md does not explain \"{message}\""));
    }

    [Theory]
    [MemberData(nameof(WalkthroughNames))]
    public void AWalkthroughStillGivesTheEffectOfTheManual(string page)
    {
        Walkthrough walkthrough = Walkthrough.All.Single(found => found.Page == page);

        (_, string result) = Follow(walkthrough);

        // Git can give the saved file the line endings of Windows.
        Assert.True(File.ReadAllText(walkthrough.ResultFile).ReplaceLineEndings("\n") == result.ReplaceLineEndings("\n"), $"{page} gives another effect than before. {TakeAgain} Then check its text.");
    }

    [Theory]
    [MemberData(nameof(WalkthroughNames))]
    public void TheTextOfAWalkthroughHasEverythingThatIsDone(string page)
    {
        Walkthrough walkthrough = Walkthrough.All.Single(found => found.Page == page);
        string[] sections = [.. pages[$"{page}.md"].Split("\n## Step ").Skip(1).Select(section => section.Split("\n## ")[0])];

        (IReadOnlyList<WalkStep> steps, _) = Follow(walkthrough);

        Assert.Equal(steps.Count, sections.Length);
        Assert.All(steps.Index(), step =>
        {
            string section = sections[step.Index];
            Assert.Contains($"]({walkthrough.FindPicture(step.Index + 1)})", section);
            Assert.All(step.Item.Words, word =>
                Assert.True(section.Contains($"**{word}**") || section.Contains($"`{word}`"), $"Step {step.Index + 1} of {page} does not say \"{word}\"."));
        });
    }

    private static (IReadOnlyList<WalkStep> Steps, string Result) Follow(Walkthrough walkthrough)
    {
        using Studio studio = new(canLook: false);
        Walk walk = new(studio);
        walkthrough.Follow(walk);
        return (walk.Steps, studio.Hand.Document.History.Current);
    }

    private static HashSet<string> ListNames()
    {
        using HeadlessGame<EffectsEditor> editor = HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1280, 720));
        EffectLibrary library = editor.Game.Library;
        HashSet<string> names = [];

        foreach (string file in Directory.EnumerateFiles(Path.Combine(ManualFiles.EditorFolder, "src"), "*.cs", SearchOption.AllDirectories))
        {
            // What is after ## only tells controls with the same name apart.
            names.UnionWith(Texts().Matches(File.ReadAllText(file)).Select(text => text.Groups["text"].Value.Split("##")[0]));
        }

        // The themes and styles of the library get their names from the engine.
        names.UnionWith(Enum.GetValues<EffectTheme>().Select(EffectNames.Describe));
        names.UnionWith(Enum.GetValues<ArtStyleName>().Select(EffectNames.Describe));

        // The field of a color, the bar at the top and the choice of a game belong to the engine.
        foreach (string file in new[] { "ToolScreen.Colors.cs", "ToolScreen.Programs.cs", "GameChoice.cs" })
        {
            string code = File.ReadAllText(Path.Combine(ManualFiles.EditorFolder, "..", "..", "src", "Shvlchck.Panels", file));
            names.UnionWith(Texts().Matches(code).Select(text => text.Groups["text"].Value.Split("##")[0]));
        }

        foreach (EffectFile effect in library.Effects.Select(effect => effect.File))
        {
            names.UnionWith([effect.Name, effect.Group, .. effect.Colors.Keys.Select(ValueNames.MakeReadable)]);
            names.UnionWith(effect.Controls?.Select(control => control.Name) ?? []);
            names.UnionWith(effect.Parts?.Select(part => ValueNames.MakeReadable(part.Id)) ?? []);
        }

        names.UnionWith(ValuesPage.ListShownNames());
        names.UnionWith(library.ReadyParts.Select(part => part.Name));
        names.UnionWith(LibraryValues.UsualCurves.Keys.Select(ValueNames.MakeReadable));
        names.UnionWith(Enum.GetNames<SoundGround>());
        names.UnionWith(Walkthrough.All.SelectMany(walkthrough => Follow(walkthrough).Steps).SelectMany(step => step.Words));
        return names;
    }

    private static HashSet<string> ListHeadings(string text)
    {
        // GitHub makes these names out of the headings.
        return [.. Headings().Matches(text).Select(heading =>
            OtherThanWords().Replace(heading.Groups["text"].Value.Trim().ToLowerInvariant(), "").Replace(' ', '-'))];
    }

    /// <summary>A number in the manual stands for one that the code puts into the message.</summary>
    private static string Simplify(string text)
    {
        return Unknowns().Replace(text, "#");
    }

    [GeneratedRegex(@"(?<!!)\[[^\]]*\]\((?!https?:)(?<file>[^)#]*)(#(?<heading>[^)]*))?\)")]
    private static partial Regex Links();

    [GeneratedRegex(@"!\[(?<text>[^\]]*)\]\((?<file>[^)]*)\)")]
    private static partial Regex Pictures();

    [GeneratedRegex(@"\*\*(?<name>[^*\n]+)\*\*")]
    private static partial Regex BoldNames();

    [GeneratedRegex("\"(?<text>[^\"\\n]*)\"")]
    private static partial Regex Texts();

    [GeneratedRegex(@"^#+ (?<text>.*)$", RegexOptions.Multiline)]
    private static partial Regex Headings();

    [GeneratedRegex(@"[^\w\- ]")]
    private static partial Regex OtherThanWords();

    [GeneratedRegex(@"screen\.Hint\([^\n]*\);|\[DataValue\([^\n]*\)\]|\bLogError\([^\n]*\);")]
    private static partial Regex Hints();

    [GeneratedRegex(@"…|\d+|game\.json|effect\.schema\.json")]
    private static partial Regex Unknowns();
}
