// 270101_code
// 270101_documentation
extern alias cli;

using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.PictureLibrary;
using Shvlchck.Tests.Shared;
using AddCommand = cli::Shvlchck.Cli.Places.AddCommand;
using CheckCommand = cli::Shvlchck.Cli.Data.CheckCommand;
using FolderPicture = Shvlchck.Cli.Tests.FolderPicture;
using NewCommand = cli::Shvlchck.Cli.New.NewCommand;
using PicturesCommand = cli::Shvlchck.Cli.Pictures.PicturesCommand;
using StandInsCommand = cli::Shvlchck.Cli.StandIns.StandInsCommand;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>A new game with one place of Common Ground in a temporary folder, which the tests copy. No test touches a game of the repository.</summary>
public sealed class NewGameTemplate : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-template-");

    public NewGameTemplate()
    {
        StringWriter errors = new();
        Assert.True(new NewCommand(TextWriter.Null, errors).Run(SavedSchema.FindRepository(), "SpaceRocks", Folder) == 0, errors.ToString());
        Assert.True(new AddCommand(TextWriter.Null, errors).Add("figures/finished-pictures", Folder, canReplace: false) == 0, errors.ToString());
    }

    public string Folder => Path.Combine(folder.FullName, "SpaceRocks");

    public void Dispose()
    {
        folder.Delete(recursive: true);
    }
}

/// <summary>The button "Copy" and the swap of a stand-in.</summary>
public sealed class CopyingTests : IClassFixture<NewGameTemplate>, IDisposable
{
    private const string Figure = "src/data/figures/finished-pictures/placeholder_figure.json";
    private const string StandInName = "placeholder_figure (figures/finished-pictures)";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-copy-");
    private readonly TemporaryFolderOfPlayer player = new();
    private readonly NewGameTemplate template;
    private readonly List<TestEditor> editors = [];

    public CopyingTests(NewGameTemplate template)
    {
        this.template = template;
        Copy(template.Folder, Game);
    }

    private string Game => Path.Combine(folder.FullName, "Game");

    public void Dispose()
    {
        editors.ForEach(editor => editor.Dispose());
        player.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public void APictureOfEveryKindCanBeCopiedAndTheGameStaysCorrect()
    {
        TestEditor editor = Start();
        using GameData data = EditorDataTests.OpenData();
        PictureFiles files = new(data);
        LibraryPicture[] all = [.. editor.Editor.Library.Pictures.Where(picture => !picture.IsReserved)];
        LibraryPicture[] chosen =
        [
            .. all.GroupBy(picture => picture.Card.Kind).Select(kind => kind.First())
                .Concat(all.GroupBy(files.FindParts).Select(parts => parts.First()))
                .Append(editor.Editor.Library.FindByName("cartoon-bee")!)
                .Distinct(),
        ];
        Assert.Equal(Enum.GetValues<PictureParts>().Length, chosen.Select(files.FindParts).Distinct().Count());

        foreach (LibraryPicture picture in chosen)
        {
            Choose(editor, picture.Name);
            Press(editor, "Copy");

            Assert.Contains("Copied to ", Notes(editor));
            Assert.NotNull(editor.Editor.ChosenPanel.Copying.Line);
            Assert.All(picture.FileNames, name => Assert.True(File.Exists(PathTo($"src/data/{name}")), name));
        }

        AssertCheckFindsNothing();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheButtonCopiesAndASecondTimeChangesNothing(bool withMouse)
    {
        TestEditor editor = Start();
        Choose(editor, "red-house");

        Use(editor, "Copy", withMouse);
        Assert.True(File.Exists(PathTo("src/data/pictures/red-house/red-house.png")));
        FolderPicture after = new(Game);
        Use(editor, "Copy", withMouse);

        after.AssertNothingChanged();
        Assert.Contains("has this picture already", Notes(editor));
    }

    [Fact]
    public void TheCommandNamesTheChosenGameAndTheLineCanBeCopied()
    {
        TestEditor editor = Start();
        Choose(editor, "wooden-fence");
        Press(editor, "Copy");
        string line = editor.Editor.ChosenPanel.Copying.Line!;

        Press(editor, "Copy the line");
        Assert.Equal(line, editor.CopiedText);
        Assert.Contains("\"pieces\"", line);
        Assert.Contains($"pictures wooden-fence {Game.Replace('\\', '/')}", editor.Editor.ChosenPanel.Command);
    }

    [Fact]
    public void OtherFilesAreReplacedOnlyAfterTheQuestion()
    {
        TestEditor editor = Start();
        Write("src/data/pictures/red-house/red-house.png", "mine");
        Choose(editor, "red-house");
        FolderPicture before = new(Game);

        Press(editor, "Copy");
        Assert.True(editor.Editor.ChosenPanel.Copying.IsAsking);
        Assert.Contains("red-house.png", editor.Report);
        editor.PressKeys("escape");
        Assert.False(editor.Editor.ChosenPanel.Copying.IsAsking);
        before.AssertNothingChanged();

        Press(editor, "Copy");
        Press(editor, "Replace them");

        Assert.NotEqual("mine", File.ReadAllText(PathTo("src/data/pictures/red-house/red-house.png")));
        AssertCheckFindsNothing();
    }

    [Fact]
    public void AnErrorInTheMiddleLeavesTheGameAsItWas()
    {
        TestEditor editor = Start();
        Choose(editor, "red-house");

        // A folder where the picture belongs, so that it cannot be written after the other file was.
        Directory.CreateDirectory(PathTo("src/data/pictures/red-house/red-house.png"));
        string[] before = Directory.GetFiles(Game, "*", SearchOption.AllDirectories);

        Press(editor, "Copy");

        Assert.Contains("Could not write", Notes(editor));
        Assert.Equal(before, Directory.GetFiles(Game, "*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData("red-house")]
    [InlineData("baker")]
    [InlineData("cartoon-baker")]
    public void TheButtonAndTheCommandCopyTheSameFiles(string name)
    {
        string other = Path.Combine(folder.FullName, "Other");
        Copy(template.Folder, other);
        StringWriter errors = new();
        Assert.True(new PicturesCommand(TextWriter.Null, errors).Copy(SavedSchema.FindRepository(), name, other, []) == 0, errors.ToString());

        TestEditor editor = Start();
        Choose(editor, name);
        Press(editor, "Copy");

        AssertSameFiles(other, Game);
    }

    [Fact]
    public void AFolderWithoutAGameGetsAMessageAndNoFiles()
    {
        string empty = Directory.CreateDirectory(Path.Combine(folder.FullName, "Empty")).FullName;
        TestEditor editor = Start(chooseGame: false);

        editor.Play($"answer gameFolder with {empty}\nwait 2 steps");

        Assert.Contains("There is no game in", Notes(editor));
        Assert.Empty(Directory.EnumerateFileSystemEntries(empty));
        Assert.Null(editor.Editor.ChosenPanel.Copying.Game);
        Assert.Null(editor.Screen.FindControl("Copy"));
    }

    [Fact]
    public void AnotherFolderIsRemembered()
    {
        Start();

        TestEditor again = Start(chooseGame: false);

        JsonNode memory = JsonNode.Parse(File.ReadAllText(player.PathTo(ImageMemory.FileName)))!;
        Assert.Equal([Path.Combine(Game, "src", "data")], memory["gameFolders"]!.AsArray().Select(found => found!.GetValue<string>()));
        Assert.Null(again.Editor.ChosenPanel.Copying.Game);
    }

    [Fact]
    public void NothingIsWrittenWhileTheEditorIsOnlyTested()
    {
        TestEditor editor = Start(withPlayer: false);
        Choose(editor, "red-house");
        FolderPicture before = new(Game);

        Press(editor, "Copy");
        Press(editor, "Swap it in");

        before.AssertNothingChanged();
        Assert.Contains("Nothing is copied", Notes(editor));
        Assert.Contains("Nothing is swapped", editor.Report);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMainCharacterIsCopiedOnlyAfterAQuestion(bool withMouse)
    {
        TestEditor editor = Start();
        editor.OpenTab(EditorPage.Reserved);
        Choose(editor, "honey-badger");
        FolderPicture before = new(Game);

        Use(editor, "Copy", withMouse);
        Assert.True(editor.Editor.ChosenPanel.Copying.IsAsking);
        before.AssertNothingChanged();
        editor.PressKeys("escape");
        before.AssertNothingChanged();

        Use(editor, "Copy", withMouse);
        Use(editor, "Copy it", withMouse);

        Assert.True(File.Exists(PathTo("src/data/pictures/honey-badger/honey-badger.png")));

        // The button to swap is pale, so nobody can use it.
        Assert.Null(editor.Screen.FindControl("Swap it in"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ABlockOfANewGameBecomesAPictureOfTheLibrary(bool withMouse)
    {
        TestEditor editor = Start();
        Choose(editor, "smith");
        Assert.Equal([StandInName], editor.Editor.ChosenPanel.Swapping.StandInNames);
        Assert.NotEmpty(editor.Editor.ChosenPanel.Swapping.DrawingLines);

        Use(editor, "Swap it in", withMouse);

        Assert.False(File.Exists(PathTo(Figure)));
        Assert.True(File.Exists(PathTo("src/data/pictures/smith/smith.png")));
        Assert.Contains("does not have these movements, which the old one had: wave", editor.Report);
        Assert.Empty(editor.Editor.ChosenPanel.Swapping.StandInNames);
        AssertCheckFindsNothing();
    }

    [Fact]
    public void TheButtonAndTheCommandSwapTheSameWay()
    {
        string other = Path.Combine(folder.FullName, "Other");
        Copy(template.Folder, other);
        StringWriter errors = new();
        Assert.True(
            new StandInsCommand(TextWriter.Null, errors).Swap("placeholder_figure", "smith", other, canReplace: false) == 0, errors.ToString());

        TestEditor editor = Start();
        Choose(editor, "smith");
        Press(editor, "Swap it in");

        AssertSameFiles(other, Game);
    }

    [Fact]
    public void WhatCannotBeSwappedSaysWhyAndChangesNothing()
    {
        TestEditor editor = Start();
        Choose(editor, "red-house");
        FolderPicture before = new(Game);

        Press(editor, "Swap it in");

        Assert.Contains("Nothing was swapped", editor.Report);
        before.AssertNothingChanged();
    }

    [Fact]
    public void ASwapReplacesOtherFilesOnlyAfterTheQuestion()
    {
        TestEditor editor = Start();
        Write("src/data/pictures/smith/smith.png", "mine");
        Choose(editor, "smith");
        FolderPicture before = new(Game);

        Press(editor, "Swap it in");
        Assert.True(editor.Editor.ChosenPanel.Swapping.IsAsking);
        editor.PressKeys("escape");
        before.AssertNothingChanged();

        Press(editor, "Swap it in");
        Press(editor, "Replace them");

        Assert.NotEqual("mine", File.ReadAllText(PathTo("src/data/pictures/smith/smith.png")));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void TheKeyboardReachesTheButtonAtEverySize(float displayScale)
    {
        TestEditor editor = Start(displayScale: displayScale);
        Choose(editor, "red-house");

        Press(editor, "Copy");

        Assert.True(File.Exists(PathTo("src/data/pictures/red-house/red-house.png")));
    }

    [Fact]
    public void ThePictureAndTheButtonAreInSightTogether()
    {
        TestEditor editor = Start();
        Choose(editor, "red-house");

        AssertInSight(editor, "large picture", "Copy");
        Press(editor, "Copy");

        // What to do next is in sight too, without scrolling.
        AssertInSight(editor, "large picture", "Copy the line");
    }

    private static void AssertInSight(TestEditor editor, params string[] controls)
    {
        Assert.All(controls, name => Assert.Equal((name, editor.Get(name).Area), (name, editor.Get(name).Visible)));
    }

    private static void Copy(string from, string to)
    {
        foreach (string path in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            string copy = Path.Combine(to, Path.GetRelativePath(from, path));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(path, copy);
        }
    }

    private static void AssertSameFiles(string expected, string actual)
    {
        static IEnumerable<string> List(string folder)
        {
            return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(folder, path)).Order();
        }

        Assert.Equal(List(expected), List(actual));
        Assert.All(List(expected), path => Assert.Equal(File.ReadAllBytes(Path.Combine(expected, path)), File.ReadAllBytes(Path.Combine(actual, path))));
    }

    private static string Notes(TestEditor editor)
    {
        return string.Join('\n', editor.Editor.ChosenPanel.Copying.Notes);
    }

    private static void Choose(TestEditor editor, string name)
    {
        editor.Choose(editor.Editor.Library.FindByName(name)!);
        editor.Play("wait 2 steps");
    }

    private static void Press(TestEditor editor, string control)
    {
        editor.GiveKeyboardTo(control);
        editor.PressKeys("enter");
        editor.Play("wait 2 steps");
    }

    private static void Use(TestEditor editor, string control, bool withMouse)
    {
        if (!withMouse)
        {
            Press(editor, control);
            return;
        }

        // The keyboard only scrolls it into sight.
        editor.GiveKeyboardTo(control);
        editor.Click(control);
        editor.Play("wait 2 steps");
    }

    /// <summary>Starts the editor, and chooses the temporary game with the window of the system.</summary>
    private TestEditor Start(bool chooseGame = true, bool withPlayer = true, float displayScale = 1f)
    {
        TestEditor editor = new(displayScale: displayScale, player: withPlayer ? player.Files : null);
        editors.Add(editor);

        if (chooseGame)
        {
            editor.Play($"answer gameFolder with {Game}\nwait 2 steps");
            Assert.NotNull(editor.Editor.ChosenPanel.Copying.Game);
        }

        return editor;
    }

    private void AssertCheckFindsNothing()
    {
        StringWriter errors = new();
        Assert.True(new CheckCommand(TextWriter.Null, errors).Run(Game) == 0, errors.ToString());
    }

    private void Write(string path, string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathTo(path))!);
        File.WriteAllText(PathTo(path), contents);
    }

    private string PathTo(string path)
    {
        return Path.Combine(Game, path);
    }
}
