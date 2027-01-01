// 270101_code
// 270101_documentation
extern alias cli;

using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Coloring;
using Shvlchck.PictureLibrary.Pages;
using Shvlchck.Tests.Shared;
using CheckCommand = cli::Shvlchck.Cli.Data.CheckCommand;
using FolderPicture = Shvlchck.Cli.Tests.FolderPicture;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>Changing the colors of a picture and saving it as a new one, with the mouse and the keyboard. The library is a copy in a temporary folder.</summary>
public sealed class ColoringTests : IClassFixture<NewGameTemplate>, IDisposable
{
    private const string Blue = "#2f5fb0";

    private readonly LibraryCopy library = new("red-house", "talking-baker", "cartoon-baker", "cartoon-clod", "cartoon-bee", "heroine-in-battle");
    private readonly TemporaryFolderOfPlayer player = new();
    private readonly NewGameTemplate template;
    private readonly List<IDisposable> opened = [];

    public ColoringTests(NewGameTemplate template)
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

    /// <summary>The whole way that a person goes: a blue roof, a new name, and a copy in a game.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheRedHouseBecomesBlueAndGoesIntoAGame(bool withMouse)
    {
        TestEditor editor = Start();
        FolderPicture before = new(Path.Combine(Pictures, "red-house"));
        editor.Search("red");
        OpenColors(editor, "red-house", withMouse);
        Assert.NotNull(editor.Editor.Coloring.Shown.Person);

        SetColor(editor, "Roof", Blue, withMouse);
        Write(editor, "New name", "Blue house");
        Write(editor, "It shows", "A house with a blue roof");
        Use(editor, "Save as a new picture", withMouse);
        editor.FinishReading();

        LibraryPicture added = editor.Editor.Library.FindByName("blue-house")!;
        Assert.False(editor.Editor.IsColoring);
        Assert.Equal(EditorPage.All, editor.Editor.Page);
        Assert.Equal("Blue house", editor.Page.Chosen!.Card.Name);
        Assert.Equal("A house with a blue roof.", added.Card.About);
        Assert.True(added.Card.IsNew);
        Assert.Contains("blue-house", editor.Found);
        Assert.NotNull(editor.Editor.Cards.Get(added));
        Assert.Equal("blue-house", editor.Editor.Chosen.Picture!.Name);
        Assert.Empty(editor.Editor.Library.DescribeProblems());
        before.AssertNothingChanged();

        string game = Path.Combine(Path.GetDirectoryName(player.PathTo("x"))!, "Game");
        CopyFolder(template.Folder, game);
        editor.Play($"answer gameFolder with {game}\nwait 2 steps");
        Use(editor, "Copy", withMouse);
        StringWriter errors = new();
        Assert.True(File.Exists(Path.Combine(game, "src/data/pictures/blue-house/blue-house.png")), editor.Report);
        Assert.True(new CheckCommand(TextWriter.Null, errors).Run(game) == 0, errors.ToString());
    }

    [Fact]
    public void TheLargePictureGetsTheNewColorsWithAllItsTones()
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house");
        Image first = editor.Editor.Coloring.Shown.Contents!.Sheet!;

        SetColor(editor, "Roof", Blue);

        Image changed = editor.Editor.Coloring.Shown.Contents!.Sheet!;
        ColorGroup roof = Find(editor, "Roof");
        Assert.Equal(4, roof.Tones.Count);
        Assert.All(roof.Tones, tone => Assert.False(Contains(first, tone.Color)));
        Assert.All(roof.Tones, tone => Assert.True(Contains(changed, tone.Color)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneToneCanBeChangedAlone(bool withMouse)
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house", withMouse);
        ColorGroup before = Find(editor, "Roof");
        int index = Colors(editor).Groups.ToList().FindIndex(group => group.Name == "Roof");

        // Every color has such a button, so the first ones have to be passed.
        editor.GiveKeyboardTo("Roof");
        editor.PressKeys("tab");
        editor.PressKeys("enter");
        Assert.Contains("materials/redRoof", editor.Editor.Coloring.Draft!.OpenGroups);
        SetColor(editor, "Light", "#ffeecc", withMouse);

        ColorGroup after = Colors(editor).Groups[index];
        Assert.Equal(before.Tones.Take(3), after.Tones.Take(3));
        Assert.Equal("#ffeecc", Core.DataColorConverter.Write(after.Tones[3].Color));

        editor.GiveKeyboardTo("Roof");
        editor.PressKeys("tab");
        editor.PressKeys("enter");
        Assert.Null(editor.Screen.FindControl("Light"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChangesCanBeTakenBackAndDoneAgain(bool withMouse)
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house", withMouse);
        RecipeColors first = Colors(editor);
        SetColor(editor, "Roof", Blue);
        SetColor(editor, "Walls", "#ffffff");
        RecipeColors both = Colors(editor);

        Use(editor, "Undo", withMouse);
        Assert.NotEqual(both, Colors(editor));
        Use(editor, "Redo", withMouse);
        Assert.Equal(both, Colors(editor));
        Use(editor, "Back to the first colors", withMouse);
        Assert.Equal(first, Colors(editor));
        editor.FinishReading();
        Assert.False(editor.Editor.Coloring.Draft!.Colors.IsChanged);
        Use(editor, "Undo", withMouse);
        Assert.Equal(both, Colors(editor));
    }

    [Fact]
    public void TheUsualKeysTakeBackAndDoAgain()
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house");
        RecipeColors first = Colors(editor);
        SetColor(editor, "Roof", Blue);
        RecipeColors changed = Colors(editor);

        editor.Play("press key z with control\nwait 1 step");
        Assert.Equal(first, Colors(editor));
        editor.Play("press key y with control\nwait 1 step");
        Assert.Equal(changed, Colors(editor));
        editor.Play("press key z with control\nwait 1 step\npress key z with control and shift\nwait 1 step");
        Assert.Equal(changed, Colors(editor));
    }

    /// <summary>While somebody drags through the colors, everything counts as one change.</summary>
    [Fact]
    public void DraggingIsOneChange()
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house");
        RecipeColors first = Colors(editor);
        editor.Click("Roof");
        ScreenArea square = editor.Get("square").Area;
        editor.PointAt("square", 0.2f, 0.2f);
        string second = string.Create(CultureInfo.InvariantCulture, $"{square.Left + (square.Width * 0.8f):0} {square.Center.Y:0}");
        string last = string.Create(CultureInfo.InvariantCulture, $"{square.Center.X:0} {square.Top + 9f:0}");
        editor.Play($"hold press for 2 steps\nmove mouse to {second}\nhold press for 2 steps\nmove mouse to {last}\nhold press for 2 steps\nwait 2 steps");
        editor.PressKeys("escape");
        Assert.NotEqual(first, Colors(editor));

        Use(editor, "Undo");

        Assert.Equal(first, Colors(editor));
        Assert.False(editor.Editor.Coloring.Draft!.History.CanUndo);
    }

    /// <summary>Nobody waits for the drawing, which can take many seconds. It follows when the mouse is let go.</summary>
    [Theory]
    [InlineData("red-house")]
    [InlineData("talking-baker")]
    [InlineData("cartoon-clod")]
    [InlineData("cartoon-bee")]
    public void NewColorsShowWhileSomebodyStillDrags(string name)
    {
        TestEditor editor = Start();
        OpenColors(editor, name);
        ColoringPage page = editor.Editor.Coloring;
        ShownPicture before = page.Shown.Shown!;
        editor.Click(Colors(editor).Groups[0].Name);
        ScreenArea square = editor.Get("square").Area;
        editor.PointAt("square", 0.2f, 0.2f);
        string place = string.Create(CultureInfo.InvariantCulture, $"{square.Left + (square.Width * 0.8f):0} {square.Center.Y:0}");

        editor.Play($"hold press for 400 steps\nmove mouse to {place}\nwait 2 steps");
        page.Shown.Wait();
        editor.Play("wait 2 steps");
        page.Shown.Wait();
        editor.Play("wait 1 step");

        Assert.True(Colors(editor).IsChanged);
        Assert.False(page.IsExact);
        Assert.True(Contains(page.Shown.ChangedImage!, Colors(editor).Groups[0].Color));
        Assert.Same(before, page.Shown.Shown);

        // With another size, the picture would be stretched.
        if (before is StillPicture)
        {
            Assert.Equal(before.Size, new System.Numerics.Vector2(page.Shown.ChangedImage!.Width, page.Shown.ChangedImage.Height));
        }

        editor.Play("wait 400 steps");
        editor.FinishReading();
        Assert.True(page.IsExact);
        Assert.Null(page.Shown.ChangedImage);
        Assert.Null(page.Shown.Problem);
    }

    /// <summary>An exact drawing can have its parts at other places, so it must never lend only its image to the one before.</summary>
    [Fact]
    public void AnExactDrawingBringsItsOwnPlacesAndTheMovementGoesOn()
    {
        TestEditor editor = Start();
        OpenColors(editor, "cartoon-clod");
        ChosenPicture shown = editor.Editor.Coloring.Shown;
        editor.Play("wait 20 steps");
        FigurePicture quick = (FigurePicture)shown.Shown!;
        PictureContents library = shown.Contents!;

        SetColor(editor, Colors(editor).Groups[0].Name, Blue);

        FigurePicture exact = (FigurePicture)shown.Shown!;
        Assert.NotSame(library, shown.Contents);
        Assert.NotSame(quick, exact);
        Assert.Null(shown.ChangedImage);
        Assert.False(exact.IsStill);

        editor.GiveKeyboardTo("Undo");
        editor.PressKeys("enter");
        editor.FinishReading();
        Assert.Same(library, shown.Contents);
        Assert.NotSame(exact, shown.Shown);
    }

    [Theory]
    [InlineData("", "Write a name")]
    [InlineData("RED house", "There is a picture called Red house already")]
    [InlineData("???", "cannot be a folder")]
    public void ANameThatDoesNotWorkGetsAMessageAndNothingIsSaved(string name, string message)
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house");
        SetColor(editor, "Roof", Blue);
        FolderPicture before = new(Pictures);

        Write(editor, "New name", name);
        Use(editor, "Save as a new picture");
        editor.FinishReading();

        Assert.Contains(message, editor.Editor.Coloring.Note);
        Assert.True(editor.Editor.IsColoring);
        before.AssertNothingChanged();
    }

    [Fact]
    public void NothingIsSavedWithoutANewColor()
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house");

        Assert.True(editor.Screen.FindControl("Save as a new picture") is null, "The button is not pale.");
    }

    [Fact]
    public void NothingIsSavedWhileTheEditorIsOnlyTested()
    {
        TestEditor editor = Start(withPlayer: false);
        FolderPicture before = new(Pictures);
        OpenColors(editor, "red-house");
        SetColor(editor, "Roof", Blue);
        Write(editor, "New name", "Blue house");

        Use(editor, "Save as a new picture");
        editor.FinishReading();

        Assert.Contains("Nothing is saved while the editor is only tested", editor.Editor.Coloring.Note);
        Assert.Contains("pictures/blue-house", editor.Editor.Coloring.Note);
        before.AssertNothingChanged();
    }

    [Fact]
    public void AnErrorInTheMiddleLeavesTheLibraryAndTheColors()
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house");
        SetColor(editor, "Roof", Blue);
        Write(editor, "New name", "Blue house");
        RecipeColors colors = Colors(editor);

        // The card is read last, when everything else is written already.
        File.Delete(Path.Combine(Pictures, "red-house", PictureCard.FileName));
        FolderPicture before = new(Pictures);
        Use(editor, "Save as a new picture");
        editor.FinishReading();

        Assert.NotEmpty(editor.Editor.Coloring.Note);
        before.AssertNothingChanged();
        Assert.False(Directory.Exists(Path.Combine(Pictures, "blue-house")));
        Assert.True(editor.Editor.IsColoring);
        Assert.Equal(colors, Colors(editor));
        Assert.Null(editor.Editor.Library.FindByName("blue-house"));
    }

    [Fact]
    public void AMainCharacterStaysInItsTab()
    {
        TestEditor editor = Start();
        editor.OpenTab(EditorPage.Reserved);
        OpenColors(editor, "heroine-in-battle");
        SetColor(editor, Colors(editor).Groups[0].Name, Blue);
        Write(editor, "New name", "Heroine in blue");
        Use(editor, "Save as a new picture");
        editor.FinishReading();

        Assert.Equal(EditorPage.Reserved, editor.Editor.Page);
        Assert.Equal("heroine-in-blue", editor.Page.Chosen!.Name);
        Assert.True(editor.Page.Chosen.IsReserved);
        Assert.Empty(editor.Editor.Library.DescribeProblems());
    }

    [Fact]
    public void TheMovementStaysWhileTheColorsChangeAndAnotherOneCanBeChosen()
    {
        TestEditor editor = Start();
        OpenColors(editor, "cartoon-clod");
        ChosenPicture shown = editor.Editor.Coloring.Shown;
        editor.GiveKeyboardTo("parts");
        editor.PressKeys("end");
        editor.FinishReading();
        string part = shown.Part!;

        SetColor(editor, Colors(editor).Groups[0].Name, Blue);

        Assert.Equal(part, shown.Part);
        Assert.NotNull(shown.Shown);
        Assert.Null(shown.Problem);
        editor.GiveKeyboardTo("parts");
        editor.PressKeys("home");
        editor.FinishReading();
        Assert.NotEqual(part, shown.Part);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheColorsStayWhenSomebodyGoesBackToTheLibrary(bool withMouse)
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house", withMouse);
        SetColor(editor, "Roof", Blue);
        RecipeColors colors = Colors(editor);

        Use(editor, "Back to the library", withMouse);
        Assert.False(editor.Editor.IsColoring);
        OpenColors(editor, "red-house", withMouse);

        Assert.Equal(colors, Colors(editor));
        Assert.True(Contains(editor.Editor.Coloring.Shown.Contents!.Sheet!, Find(editor, "Roof").Color));
    }

    [Fact]
    public void AnotherTabShowsItsCardsMeanwhile()
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house");

        editor.OpenTab(EditorPage.Reserved);
        Assert.False(editor.Editor.IsColoring);
        Assert.NotEmpty(editor.Found);
        editor.OpenTab(EditorPage.All);

        Assert.True(editor.Editor.IsColoring);
    }

    [Fact]
    public void APictureWithoutARecipeSaysWhyInsteadOfAButton()
    {
        string card = Path.Combine(Pictures, "red-house", PictureCard.FileName);
        File.WriteAllText(card, File.ReadAllText(card).Replace("\"recipe\": \"things\"", "\"recipe\": \"code\""));
        TestEditor editor = Start();
        editor.Choose(editor.Editor.Library.FindByName("red-house")!);
        editor.FinishReading();

        Assert.Null(editor.Screen.FindControl("Change colors"));
        Assert.NotNull(RecipeColors.FindReasonAgainst(editor.Editor.Chosen.Picture!));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void TheKeyboardReachesEveryControlAtEverySize(float displayScale)
    {
        TestEditor editor = Start(displayScale: displayScale);
        OpenColors(editor, "red-house");
        SetColor(editor, "Roof", Blue);
        SetColor(editor, "Walls", Blue);
        Use(editor, "Undo");
        HashSet<string> reached = [];

        for (int count = 0; count < 40; count++)
        {
            editor.PressKeys("tab");
            reached.UnionWith(editor.Screen.Controls.ToArray().Where(control => editor.Screen.HasKeyboard(control)).Select(control => control.Name));
        }

        Assert.Superset(
            new HashSet<string>
            {
                "Back to the library", "Roof", "Walls", "Tones", "Undo", "Redo", "Back to the first colors", "New name", "It shows",
                "Save as a new picture",
            },
            reached);
    }

    [Fact]
    public void ThePictureTheColorsAndTheButtonAreInSightTogether()
    {
        TestEditor editor = Start();
        OpenColors(editor, "red-house");
        SetColor(editor, "Roof", Blue);

        Assert.All(
            (string[])["large picture", "Roof", "Undo", "New name", "It shows", "Save as a new picture"],
            name => Assert.Equal((name, editor.Get(name).Area), (name, editor.Get(name).Visible)));
    }

    [Fact]
    public void ThePageIsOldAfterANewPictureUntilItIsMadeAgain()
    {
        string engine = Path.GetDirectoryName(player.PathTo("x"))!;
        using GameData data = library.Open();
        LibraryPictures pictures = LibraryPictures.Load(data);
        player.Write(PicturePage.Path, PicturePage.Write(pictures).ReplaceLineEndings("\r\n"));

        foreach (string name in pictures.Pictures.Select(picture => picture.Name).Except(["red-house"]))
        {
            player.Write(PicturePage.GetImagePath(name), "");
        }

        Assert.Equal("", Check(engine, pictures));
        player.Write(PicturePage.Path, "something else");
        Assert.EndsWith("--project editors/IMGEDTR/art -- . red-house", Check(engine, pictures));
        Assert.Equal("", Check("", pictures));
    }

    private static string Check(string engineFolder, LibraryPictures pictures)
    {
        PageCheck check = new(engineFolder);
        check.Start(pictures);
        check.Wait();
        check.Step();
        return check.Command;
    }

    private static RecipeColors Colors(TestEditor editor)
    {
        return editor.Editor.Coloring.Draft!.Colors;
    }

    private static ColorGroup Find(TestEditor editor, string name)
    {
        return Colors(editor).Groups.Single(group => group.Name == name);
    }

    private static bool Contains(Image picture, Color color)
    {
        string wanted = Core.DataColorConverter.Write(color);

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (Core.DataColorConverter.Write(picture.GetPixel(x, y)) == wanted)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void OpenColors(TestEditor editor, string name, bool withMouse = false)
    {
        editor.Choose(editor.Editor.Library.FindByName(name)!);
        editor.FinishReading();
        Use(editor, "Change colors", withMouse);
        editor.FinishReading();
        Assert.True(editor.Editor.IsColoring);
        editor.Play("wait 2 steps");
    }

    /// <summary>Opens a color, writes another one into its field and closes it again.</summary>
    private static void SetColor(TestEditor editor, string name, string color, bool withMouse = false)
    {
        Use(editor, name, withMouse);
        editor.GiveKeyboardTo("Value");
        editor.Play($"press key a with control\ntype \"{color}\"\npress key enter\nwait 1 step");
        editor.PressKeys("escape");
        editor.Play("wait 2 steps");
        editor.FinishReading();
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

    private TestEditor Start(bool withPlayer = true, float displayScale = 1f)
    {
        GameData data = library.Open();
        TestEditor editor = new(data: data, displayScale: displayScale, player: withPlayer ? player.Files : null);
        opened.Add(editor);
        opened.Add(data);
        editor.FinishReading();
        return editor;
    }
}
