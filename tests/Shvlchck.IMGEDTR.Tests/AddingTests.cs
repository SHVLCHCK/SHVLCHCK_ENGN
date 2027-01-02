// 270101_code
// 270101_documentation
extern alias cli;

using System.Buffers.Binary;
using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Coloring;
using Shvlchck.Tests.Shared;
using CheckCommand = cli::Shvlchck.Cli.Data.CheckCommand;
using FolderPicture = Shvlchck.Cli.Tests.FolderPicture;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>Adding a picture of one's own and sorting new pictures, with the mouse and the keyboard. The library is a copy in a temporary folder.</summary>
public sealed class AddingTests : IClassFixture<NewGameTemplate>, IDisposable
{
    private readonly LibraryCopy library = new("red-house", "talking-baker", "cartoon-baker", "heroine-in-battle");
    private readonly TemporaryFolderOfPlayer player = new();
    private readonly NewGameTemplate template;
    private readonly List<IDisposable> opened = [];

    public AddingTests(NewGameTemplate template)
    {
        this.template = template;
    }

    private string Pictures => library.PathTo("");

    public void Dispose()
    {
        opened.ForEach(thing => thing.Dispose());
        player.Dispose();
        library.Dispose();
    }

    /// <summary>The whole way that a person goes: a PNG onto the window, one button, and a copy in a game.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADroppedPngBecomesAPictureAndGoesIntoAGame(bool withMouse)
    {
        TestEditor editor = Start();
        string file = WriteFile("my_little-house.png", DrawnFile.DrawHouse());

        Drop(editor, file);
        Assert.True(editor.Editor.IsAdding);
        Assert.Equal("My little house", editor.Editor.Adding.Card!.Title);
        Assert.Equal(PictureKind.House, editor.Editor.Adding.Card.Kind);
        Assert.Equal(PictureStyle.PixelArt, editor.Editor.Adding.Card.Style);
        Use(editor, "Add to the library", withMouse);
        editor.FinishReading();

        LibraryPicture added = editor.Editor.Library.FindByName("my-little-house")!;
        Assert.Equal(EditorPage.New, editor.Editor.Page);
        Assert.False(editor.Editor.IsAdding);
        Assert.Equal(added.Name, editor.Page.Chosen!.Name);
        Assert.Equal(added.Name, editor.Editor.Chosen.Picture!.Name);
        Assert.Equal(["my-little-house"], editor.Found);
        Assert.True(added.Card.IsNew);
        Assert.Null(added.Card.Recipe);
        Assert.Equal("My little house.", added.Card.About);
        Assert.Equal(new PictureSize { Width = 48, Height = 44 }, added.Card.Size);
        Assert.Equal(DrawnFile.DrawHouse(), File.ReadAllBytes(Path.Combine(Pictures, "my-little-house", "my-little-house.png")));
        Assert.Equal(DrawnFile.DrawHouse(), File.ReadAllBytes(file));
        Assert.Empty(editor.Editor.Library.DescribeProblems());

        // It has no recipe, so its colors stay.
        Assert.Null(editor.Screen.FindControl("Change colors"));
        Assert.NotNull(RecipeColors.FindReasonAgainst(added));

        string game = Path.Combine(Path.GetDirectoryName(player.PathTo("x"))!, "Game");
        CopyFolder(template.Folder, game);
        editor.Play($"answer gameFolder with {game}\nwait 2 steps");
        Use(editor, "Copy", withMouse);
        StringWriter errors = new();
        Assert.True(File.Exists(Path.Combine(game, "src/data/pictures/my-little-house/my-little-house.png")), editor.Report);
        Assert.True(new CheckCommand(TextWriter.Null, errors).Run(game) == 0, errors.ToString());

        editor.OpenTab(EditorPage.All);
        editor.Play("wait 2 steps");
        Assert.Contains("my-little-house", editor.Found);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EverythingOnTheCardCanBeChanged(bool withMouse)
    {
        TestEditor editor = Start();
        Drop(editor, WriteFile("house.png", DrawnFile.DrawHouse()));

        Write(editor, "Name", "Sea house");
        Write(editor, "It shows", "A house by the sea");
        Choose(editor, "What it is", "up");
        Choose(editor, "Style", "down");
        Choose(editor, "Seen", "down");
        Use(editor, "Farm", withMouse);
        Use(editor, "Village", withMouse);
        Use(editor, "Add to the library", withMouse);
        editor.FinishReading();

        PictureCard card = editor.Editor.Library.FindByName("cartoon-sea-house")!.Card;
        Assert.Equal("Sea house", card.Name);
        Assert.Equal("A house by the sea.", card.About);
        Assert.Equal(PictureKind.Animal, card.Kind);
        Assert.Equal(PictureStyle.Cartoon, card.Style);
        Assert.Equal(PictureView.FromTheSide, card.View);
        Assert.Equal([PictureTheme.Farm], card.Themes);
    }

    [Theory]
    [InlineData("", "Write a name")]
    [InlineData("RED house", "There is a picture called Red house already")]
    [InlineData("???", "cannot be a folder")]
    public void ANameThatDoesNotWorkGetsAMessageAndNothingIsSaved(string name, string message)
    {
        TestEditor editor = Start();
        Drop(editor, WriteFile("house.png", DrawnFile.DrawHouse()));
        FolderPicture before = new(Pictures);

        Write(editor, "Name", name);
        Use(editor, "Add to the library");
        editor.FinishReading();

        Assert.Contains(message, editor.Editor.Adding.Note);
        Assert.True(editor.Editor.IsAdding);
        before.AssertNothingChanged();
    }

    [Fact]
    public void WithoutAPlaceForItNothingIsSaved()
    {
        TestEditor editor = Start();
        Drop(editor, WriteFile("house.png", DrawnFile.DrawHouse()));
        FolderPicture before = new(Pictures);

        Use(editor, "Village");
        Use(editor, "Add to the library");

        Assert.Contains("at least one place", editor.Editor.Adding.Note);
        before.AssertNothingChanged();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CancelForgetsTheFile(bool withMouse)
    {
        TestEditor editor = Start();
        string file = WriteFile("house.png", DrawnFile.DrawHouse());
        FolderPicture before = new(Pictures);
        Drop(editor, file);

        Use(editor, "Cancel", withMouse);

        Assert.False(editor.Editor.IsAdding);
        Assert.Null(editor.Editor.Adding.Card);
        before.AssertNothingChanged();
        Assert.True(File.Exists(file));
    }

    /// <summary>The large picture of the page is freed, but not while the step of the press still draws it.</summary>
    [Fact]
    public void CancelIsDrawnWithoutAnError()
    {
        using GameData data = library.Open();
        using TestEditor editor = new(canDraw: true, data: data, player: player.Files);
        editor.FinishReading();
        Drop(editor, WriteFile("house.png", DrawnFile.DrawHouse()));
        editor.GiveKeyboardTo("Cancel");

        editor.Play("press key enter");
        editor.TakeScreenshot();
        editor.Play("wait 2 steps");
        editor.TakeScreenshot();

        Assert.False(editor.Editor.IsAdding);
    }

    public static TheoryData<string, byte[], string> WrongFiles => new()
    {
        { "notes.txt", "Only words."u8.ToArray(), "is not a PNG picture" },
        { "photo.png", [0xff, 0xd8, 0xff, 0xe0, 0, 16], "is not a PNG picture" },
        { "broken.png", DrawnFile.DrawHouse()[..40], "is a broken PNG" },
        { "empty.png", [], "is not a PNG picture" },
        { "wide.png", PretendSize(5000, 10), "is 5000 x 10 pixels" },
        { "clear.png", new Image(8, 8).ToPng(), "completely see-through" },
    };

    [Theory]
    [MemberData(nameof(WrongFiles))]
    public void AWrongFileGetsOneSentenceAndChangesNothing(string name, byte[] contents, string message)
    {
        TestEditor editor = Start();
        string file = WriteFile(name, contents);
        FolderPicture before = new(Pictures);

        Drop(editor, file);

        Assert.Contains(message, editor.Editor.Adding.Problem);
        Assert.StartsWith($"'{name}' ", editor.Editor.Adding.Problem);
        Assert.False(editor.Editor.IsAdding);
        before.AssertNothingChanged();
        Assert.Equal(contents, File.ReadAllBytes(file));
        Use(editor, "OK");
        Assert.Null(editor.Editor.Adding.Problem);
    }

    [Fact]
    public void SeveralFilesAtOnceGetOneSentence()
    {
        TestEditor editor = Start();
        string first = WriteFile("one.png", DrawnFile.DrawHouse());
        string second = WriteFile("two.png", DrawnFile.DrawHouse());
        FolderPicture before = new(Pictures);

        editor.Play($"drop file {first}\ndrop file {second}\nwait 3 steps");
        editor.FinishReading();

        Assert.Contains("2 files", editor.Editor.Adding.Problem);
        Assert.False(editor.Editor.IsAdding);
        before.AssertNothingChanged();
    }

    [Fact]
    public void AFolderGetsASentenceToo()
    {
        TestEditor editor = Start();

        Drop(editor, Path.GetDirectoryName(WriteFile("one.png", DrawnFile.DrawHouse()))!);

        Assert.NotNull(editor.Editor.Adding.Problem);
        Assert.False(editor.Editor.IsAdding);
    }

    [Fact]
    public void AFileCanBeDroppedInEveryTabAndOverTheManual()
    {
        TestEditor editor = Start();
        string file = WriteFile("house.png", DrawnFile.DrawHouse());
        editor.OpenTab(EditorPage.Reserved);
        Use(editor, "Manual");

        Drop(editor, file);

        Assert.False(editor.Editor.IsManualOpen);
        Assert.True(editor.Editor.IsAdding);
    }

    [Fact]
    public void NothingIsSavedWhileTheEditorIsOnlyTested()
    {
        TestEditor editor = Start(withPlayer: false);
        FolderPicture before = new(Pictures);
        Drop(editor, WriteFile("house.png", DrawnFile.DrawHouse()));

        Use(editor, "Add to the library");
        editor.FinishReading();

        Assert.Contains("Nothing is saved while the editor is only tested", editor.Editor.Adding.Note);
        before.AssertNothingChanged();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void KeepTakesTheMarkAway(bool withMouse)
    {
        TestEditor editor = Start();
        Add(editor, "house.png");

        Use(editor, "Keep", withMouse);
        editor.FinishReading();

        Assert.Null(editor.Editor.Library.FindByName("house")!.Card.IsNew);
        Assert.Null(editor.Editor.OpenPage);
        editor.OpenTab(EditorPage.All);
        editor.Play("wait 2 steps");
        Assert.Contains("house", editor.Found);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RedoWritesTheWordsOntoTheCard(bool withMouse)
    {
        TestEditor editor = Start();
        Add(editor, "house.png");

        Use(editor, "Redo", withMouse);
        Write(editor, "What should be different", "roof too bright");
        Use(editor, "Write it down", withMouse);
        editor.FinishReading();

        PictureCard card = editor.Editor.Library.FindByName("house")!.Card;
        Assert.Equal("roof too bright", card.Redo);
        Assert.True(card.IsNew);
        Assert.Equal(["house"], editor.Found);

        Use(editor, "Keep", withMouse);
        editor.FinishReading();
        Assert.Null(editor.Editor.Library.FindByName("house")!.Card.Redo);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RemoveAsksFirstAndCanBeTakenBack(bool withMouse)
    {
        TestEditor editor = Start();
        Add(editor, "house.png");
        FolderPicture before = new(Pictures);
        Dictionary<string, string> files = ReadFiles();

        Use(editor, "Remove", withMouse);
        Use(editor, "Keep it", withMouse);
        editor.FinishReading();
        before.AssertNothingChanged();

        Use(editor, "Remove", withMouse);
        Use(editor, "Remove it", withMouse);
        editor.FinishReading();
        Assert.False(Directory.Exists(Path.Combine(Pictures, "house")));
        Assert.Null(editor.Editor.Library.FindByName("house"));
        Assert.Equal(["house"], editor.Editor.Sorting.Removed);

        Use(editor, "Take it back", withMouse);
        editor.FinishReading();

        // The files are back with their contents. They are written again, so their times are new.
        Assert.Equal(files, ReadFiles());
        Assert.Equal("house", editor.Page.Chosen!.Name);
        Assert.Empty(editor.Editor.Sorting.Removed);
        Assert.NotNull(editor.Editor.Cards.Get(editor.Page.Chosen));
    }

    /// <summary>A mistake in another card stops the reading of the library after the files are gone.</summary>
    [Fact]
    public void WhatWasRemovedCanBeTakenBackAlsoWhenTheLibraryCannotBeRead()
    {
        TestEditor editor = Start();
        Add(editor, "house.png");
        Dictionary<string, string> files = ReadFiles();
        string otherCard = Path.Combine(Pictures, "red-house", "card.json");
        byte[] good = File.ReadAllBytes(otherCard);

        File.WriteAllText(otherCard, "{ broken");
        Use(editor, "Remove");
        Use(editor, "Remove it");
        editor.FinishReading();
        Assert.False(Directory.Exists(Path.Combine(Pictures, "house")));
        Assert.Equal(["house"], editor.Editor.Sorting.Removed);
        Assert.NotEmpty(editor.Editor.Sorting.Note);

        // It is put back, although the library still cannot be read.
        Use(editor, "Take it back");
        editor.FinishReading();
        Assert.True(Directory.Exists(Path.Combine(Pictures, "house")));
        Assert.Empty(editor.Editor.Sorting.Removed);

        File.WriteAllBytes(otherCard, good);
        Assert.Equal(files, ReadFiles());
    }

    [Fact]
    public void ThePictureAfterTheRemovedOneIsChosen()
    {
        TestEditor editor = Start();
        Add(editor, "first.png");
        Add(editor, "second.png");
        Assert.Equal(["first", "second"], editor.Found);

        Use(editor, "Remove");
        Use(editor, "Remove it");
        editor.FinishReading();

        Assert.Equal("first", editor.Page.Chosen!.Name);
    }

    [Fact]
    public void APictureThatIsNotNewHasNoSuchButtons()
    {
        TestEditor editor = Start();
        editor.Choose(editor.Editor.Library.FindByName("red-house")!);
        editor.FinishReading();

        Assert.Null(editor.Screen.FindControl("Remove"));
        Assert.Null(editor.Screen.FindControl("Keep"));
    }

    [Fact]
    public void AReservedPictureNeverShowsInNew()
    {
        string card = Path.Combine(Pictures, "heroine-in-battle", PictureCard.FileName);
        File.WriteAllText(card, File.ReadAllText(card).Replace("\"recipe\":", "\"isNew\": true, \"recipe\":"));
        TestEditor editor = Start();

        editor.OpenTab(EditorPage.New);
        Assert.Null(editor.Editor.OpenPage);
        editor.OpenTab(EditorPage.Reserved);
        editor.Choose(editor.Editor.Library.FindByName("heroine-in-battle")!);
        editor.FinishReading();

        // It is sorted in its own tab.
        Assert.NotNull(editor.Screen.FindControl("Keep"));
    }

    [Fact]
    public void TheKeyboardReachesEveryControlOfBothPages()
    {
        TestEditor editor = Start();
        Drop(editor, WriteFile("house.png", DrawnFile.DrawHouse()));
        AssertReaches(editor, "Name", "It shows", "What it is", "Style", "Seen", "Village", "Fight", "Add to the library", "Cancel");

        Use(editor, "Add to the library");
        editor.FinishReading();
        Use(editor, "Redo");

        AssertReaches(editor, "Keep", "Redo", "Remove", "What should be different", "Write it down", "Cancel##redo", "search");
    }

    private static void AssertReaches(TestEditor editor, params string[] names)
    {
        HashSet<string> reached = [];

        for (int count = 0; count < 70; count++)
        {
            editor.PressKeys("tab");
            reached.UnionWith(editor.Screen.Controls.ToArray().Where(control => editor.Screen.HasKeyboard(control)).Select(control => control.Name));
        }

        Assert.Superset(new HashSet<string>(names), reached);
    }

    /// <summary>A file that only says in its beginning how large it is, which is all that is read before it is refused.</summary>
    private static byte[] PretendSize(int width, int height)
    {
        byte[] file = DrawnFile.DrawHouse();
        BinaryPrimitives.WriteInt32BigEndian(file.AsSpan(16), width);
        BinaryPrimitives.WriteInt32BigEndian(file.AsSpan(20), height);
        return file;
    }

    private Dictionary<string, string> ReadFiles()
    {
        return Directory.GetFiles(Pictures, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToDictionary(path => Path.GetRelativePath(Pictures, path), path => Convert.ToHexString(File.ReadAllBytes(path)));
    }

    private string WriteFile(string name, byte[] contents)
    {
        string path = player.PathTo($"dropped/{name}");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, contents);
        return path;
    }

    private void Add(TestEditor editor, string name)
    {
        Drop(editor, WriteFile(name, DrawnFile.DrawHouse()));
        Use(editor, "Add to the library");
        editor.FinishReading();
        editor.Play("wait 2 steps");
    }

    private static void Drop(TestEditor editor, string path)
    {
        editor.Play($"drop file {path}\nwait 1 step");
        editor.FinishReading();
        editor.Play("wait 2 steps");
    }

    private static void Choose(TestEditor editor, string control, string way)
    {
        editor.GiveKeyboardTo(control);
        editor.PressKeys("enter", way, "enter");
    }

    private static void Write(TestEditor editor, string field, string text)
    {
        editor.GiveKeyboardTo(field);
        editor.Play($"press key a with control\n{(text.Length == 0 ? "press key delete" : $"type \"{text}\"")}\npress key enter\nwait 1 step");
    }

    private static void Use(TestEditor editor, string control, bool withMouse = false)
    {
        editor.GiveKeyboardTo(control);

        if (withMouse)
        {
            editor.Click(control);
        }
        else
        {
            editor.PressKeys("enter");
        }

        editor.Play("wait 2 steps");
    }

    private static void CopyFolder(string from, string to)
    {
        foreach (string path in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            string copy = Path.Combine(to, Path.GetRelativePath(from, path));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(path, copy);
        }
    }

    private TestEditor Start(bool withPlayer = true)
    {
        GameData data = library.Open();
        TestEditor editor = new(data: data, player: withPlayer ? player.Files : null);
        opened.Add(editor);
        opened.Add(data);
        editor.FinishReading();
        return editor;
    }
}
