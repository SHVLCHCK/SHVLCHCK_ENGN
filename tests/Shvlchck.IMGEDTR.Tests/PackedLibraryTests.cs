// 270101_code
// 270101_documentation
extern alias cli;

using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.Tests.Shared;
using CheckCommand = cli::Shvlchck.Cli.Data.CheckCommand;
using FolderPicture = Shvlchck.Cli.Tests.FolderPicture;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>The editor as a download has it, with the library packed in one file. What needs the source says so, and nothing changes.</summary>
public sealed class PackedLibraryTests : IClassFixture<NewGameTemplate>, IDisposable
{
    private const string SourceIsNeeded = "start IMGEDTR from the engine's source";

    private readonly LibraryCopy library = new("red-house", "blue-house", "smith", "wooden-fence", "village-ground", "talking-baker", "cartoon-baker");
    private readonly TemporaryFolderOfPlayer player = new();
    private readonly NewGameTemplate template;
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-packed-");
    private readonly List<IDisposable> opened = [];

    public PackedLibraryTests(NewGameTemplate template)
    {
        this.template = template;
    }

    public void Dispose()
    {
        opened.ForEach(thing => thing.Dispose());
        player.Dispose();
        library.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public void LookingSearchingAndTheMapWork()
    {
        TestEditor editor = Start();
        editor.Search("fence");
        Assert.Equal("wooden-fence", editor.Found[0]);

        Choose(editor, "wooden-fence");
        Assert.NotNull(editor.Editor.Chosen.Shown);
        Press(editor, "Try it on a map");

        Assert.True(editor.Editor.IsMapOpen);
        Assert.NotNull(editor.Editor.Map.Map.Files);
    }

    [Fact]
    public void APictureIsCopiedAndTakesThePlaceOfAStandIn()
    {
        TestEditor editor = Start();
        string game = CopyGame();
        editor.Play($"answer gameFolder with {game}\nwait 2 steps");
        Choose(editor, "red-house");
        Press(editor, "Copy");
        Assert.True(File.Exists(Path.Combine(game, "src/data/pictures/red-house/red-house.png")), editor.Report);

        // The game says with which engine it is built, so the lines that draw blocks are found too.
        Choose(editor, "smith");
        Assert.NotEmpty(editor.Editor.ChosenPanel.Swapping.DrawingLines);
        Press(editor, "Swap it in");

        Assert.True(File.Exists(Path.Combine(game, "src/data/pictures/smith/smith.png")), editor.Report);
        StringWriter errors = new();
        Assert.True(new CheckCommand(TextWriter.Null, errors).Run(game) == 0, errors.ToString());
    }

    [Fact]
    public void OtherColorsAreShownButNotSaved()
    {
        TestEditor editor = Start();
        Choose(editor, "red-house");
        Press(editor, "Change colors");
        Assert.True(editor.Editor.IsColoring);
        Assert.NotNull(editor.Editor.Coloring.Shown.Shown);
        Assert.NotNull(editor.Screen.FindControl("Roof"));

        AssertSaysThatTheSourceIsNeeded(editor);
        Assert.Null(editor.Screen.FindControl("New name"));
        Assert.Null(editor.Screen.FindControl("It shows"));
        Assert.Null(editor.Screen.FindControl("Save as a new picture"));
    }

    [Fact]
    public void ADroppedPngIsNotTaken()
    {
        TestEditor editor = Start();
        string file = Path.Combine(folder.FullName, "my-house.png");
        File.WriteAllBytes(file, DrawnFile.DrawHouse());

        editor.Play($"drop file {file}\nwait 2 steps");

        Assert.False(editor.Editor.IsAdding);
        Assert.Contains(SourceIsNeeded, editor.Editor.Adding.Problem);
        editor.PressKeys("escape");
        Assert.Null(editor.Editor.Adding.Problem);
    }

    [Fact]
    public void ANewPictureCannotBeSorted()
    {
        library.AddAs("red-house", "my-house", card =>
        {
            card["name"] = "My house";
            card["isNew"] = true;
        });
        TestEditor editor = Start();
        editor.OpenTab(EditorPage.New);
        Choose(editor, "my-house");

        AssertSaysThatTheSourceIsNeeded(editor);
        Assert.All(new[] { "Keep", "Redo", "Remove" }, name => Assert.Null(editor.Screen.FindControl(name)));
    }

    [Fact]
    public void TheTabWithoutNewPicturesSaysWhy()
    {
        TestEditor editor = Start();
        editor.OpenTab(EditorPage.New);

        AssertSaysThatTheSourceIsNeeded(editor);
    }

    [Fact]
    public void ThereIsNoCommandAndNoFolder()
    {
        TestEditor editor = Start();
        Choose(editor, "red-house");

        Assert.Equal("", editor.Editor.ChosenPanel.Command);
        Assert.Null(editor.Screen.FindControl("Copy the command"));
        Assert.Null(editor.Screen.FindControl("Open its folder"));
        AssertSaysThatTheSourceIsNeeded(editor);
        Assert.Equal("", editor.Editor.PageCheck.Command);
    }

    /// <summary>The same editor with a folder has all of these buttons, so the tests above look for the right names.</summary>
    [Fact]
    public void WithAFolderNothingAsksForTheSource()
    {
        TestEditor editor = Start(isPacked: false);
        Choose(editor, "red-house");
        Assert.NotNull(editor.Screen.FindControl("Copy the command"));
        Assert.NotNull(editor.Screen.FindControl("Open its folder"));
        Assert.DoesNotContain(SourceIsNeeded, editor.Report);

        Press(editor, "Change colors");
        Assert.NotNull(editor.Screen.FindControl("New name"));
        Assert.NotNull(editor.Screen.FindControl("It shows"));
        Assert.DoesNotContain(SourceIsNeeded, editor.Report);
    }

    private static void AssertSaysThatTheSourceIsNeeded(TestEditor editor)
    {
        Assert.Contains("\"refusal\": \"To ", editor.Report);
        Assert.Contains(SourceIsNeeded, editor.Report);
    }

    private static void Choose(TestEditor editor, string name)
    {
        editor.Choose(editor.Editor.Library.FindByName(name)!);
        editor.FinishReading();
        editor.Play("wait 2 steps");
    }

    private static void Press(TestEditor editor, string control)
    {
        editor.GiveKeyboardTo(control);
        editor.PressKeys("enter");
        editor.FinishReading();
        editor.Play("wait 2 steps");
    }

    private TestEditor Start(bool isPacked = true)
    {
        GameData data = isPacked ? library.OpenPacked() : library.Open();
        opened.Insert(0, data);
        TestEditor editor = new(data: data, player: player.Files);
        opened.Insert(0, editor);
        editor.FinishReading();
        return editor;
    }

    private string CopyGame()
    {
        string game = Path.Combine(folder.FullName, "Game");

        foreach (string path in Directory.EnumerateFiles(template.Folder, "*", SearchOption.AllDirectories))
        {
            string copy = Path.Combine(game, Path.GetRelativePath(template.Folder, path));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(path, copy);
        }

        return game;
    }
}
