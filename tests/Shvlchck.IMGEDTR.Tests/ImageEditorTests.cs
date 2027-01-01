// 270101_code
// 270101_documentation
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Coloring;
using Shvlchck.Tests.Shared;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>The buttons of the editor with the mouse and the keyboard, its look, and how fast it is.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class ImageEditorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheCommandOfTheChosenPictureCanBeCopied(bool withMouse)
    {
        using TestEditor editor = new();
        editor.Choose(editor.Editor.Library.FindByName("red-house")!);
        editor.FinishReading();
        Use(editor, "Copy the command", withMouse);

        Assert.Equal("dotnet run --project tools/Shvlchck.Cli -- pictures red-house games/MyGame", editor.CopiedText);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheFolderOfTheChosenPictureCanBeOpened(bool withMouse)
    {
        using TestEditor editor = new();
        editor.Choose(editor.Editor.Library.FindByName("red-house")!);
        editor.FinishReading();
        Use(editor, "Open its folder", withMouse);

        string folder = Assert.Single(editor.OpenedFolders);
        Assert.Equal("red-house", Path.GetFileName(folder));
        Assert.True(File.Exists(Path.Combine(folder, "card.json")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACardCanBeChosen(bool withMouse)
    {
        using TestEditor editor = new();
        Use(editor, "Beekeeper", withMouse);

        Assert.Equal("beekeeper", editor.Editor.Chosen.Picture!.Name);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheManualOpensAndClosesAgain(bool withMouse)
    {
        using TestEditor editor = new();
        Use(editor, "Manual", withMouse);
        Assert.True(editor.Editor.IsManualOpen);

        editor.Play("press manual\nwait 1 step");
        Assert.False(editor.Editor.IsManualOpen);
        Assert.NotEmpty(editor.Found);
    }

    [Theory]
    [InlineData(null, "IMGEDTR")]
    [InlineData("Change colors", "Change the colors of a picture")]
    [InlineData("Try it on a map", "Try it on a map")]
    public void TheManualOpensAtThePageAboutWhatIsOnTheScreen(string? button, string title)
    {
        using TestEditor editor = new();
        editor.Choose(editor.Editor.Library.FindByName("wooden-fence")!);
        editor.FinishReading();

        if (button is not null)
        {
            Use(editor, button, withMouse: true);
        }

        editor.Play("press manual\nwait 1 step");

        Assert.Equal(title, GetManualPage(editor));
    }

    [Fact]
    public void TheTabNewOpensTheManualAtItsOwnPage()
    {
        using TestEditor editor = new();
        editor.OpenTab(EditorPage.New);
        editor.Play("press manual\nwait 1 step");

        Assert.Equal("Sort new pictures", GetManualPage(editor));
    }

    [Fact]
    public void TheKeyboardAloneReachesEveryControl()
    {
        using TestEditor editor = new();
        editor.Search("fence");
        editor.Choose(editor.Editor.Library.FindByName("wooden-fence")!);
        editor.FinishReading();
        HashSet<string> reached = [];

        for (int count = 0; count < 60; count++)
        {
            editor.PressKeys("tab");
            reached.UnionWith(editor.Screen.Controls.ToArray().Where(control => editor.Screen.HasKeyboard(control)).Select(control => control.Name));
        }

        Assert.Superset(
            new HashSet<string>
            {
                "pages", "Size##zoom", "Manual", "Licenses", "kinds", "Style", "Seen", "Fits into", "Take the filters away", "search",
                "Wooden fence", "parts", "Copy the command", "Open its folder",
            },
            reached);
    }

    [Fact]
    public void AMovementAndASideCanBeChosen()
    {
        using TestEditor editor = new();
        editor.Choose(editor.Editor.Library.FindByName("baker")!);
        editor.FinishReading();
        ChosenPicture chosen = editor.Editor.Chosen;
        string first = chosen.Part!;

        editor.GiveKeyboardTo("Side");
        editor.PressKeys("enter", "down", "enter");
        editor.FinishReading();
        string side = chosen.Part!;
        Assert.Equal(MovementName.Read(first).Movement, MovementName.Read(side).Movement);
        Assert.NotEqual(first, side);

        editor.GiveKeyboardTo("parts");
        editor.PressKeys("home");
        editor.FinishReading();
        Assert.NotEqual(MovementName.Read(side).Movement, MovementName.Read(chosen.Part!).Movement);
        Assert.NotNull(chosen.Shown);
    }

    [Fact]
    public void APieceCanBeChosen()
    {
        using TestEditor editor = new();
        editor.Choose(editor.Editor.Library.FindByName("wooden-fence")!);
        editor.FinishReading();
        Assert.Null(editor.Editor.Chosen.Part);

        editor.GiveKeyboardTo("parts");
        editor.PressKeys("down");
        editor.FinishReading();
        Assert.Equal(editor.Editor.Chosen.Parts[0], editor.Editor.Chosen.Part);

        editor.PressKeys("up");
        editor.FinishReading();
        Assert.Null(editor.Editor.Chosen.Part);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(400, 300)]
    [InlineData(3840, 2160)]
    public void EverySizeOfTheWindowWorks(int width, int height)
    {
        using TestEditor editor = new(width: width, height: height);
        editor.FinishReading();
        editor.Play("wait 2 steps");

        Assert.NotNull(editor.Editor.Chosen.Picture);
    }

    [Theory]
    [InlineData("library-100.png", 1280, 720, 1f, "baker")]
    [InlineData("library-200.png", 2560, 1440, 2f, "red-house")]
    public void ThePageLooksAsSaved(string fileName, int width, int height, float displayScale, string chosen)
    {
        using TestEditor editor = new(canDraw: true, width, height, displayScale);
        Image page = SavedPicture.Draw(() =>
        {
            editor.FinishReading();
            editor.Choose(editor.Editor.Library.FindByName(chosen)!);
            editor.FinishReading();
            editor.Play("wait 10 steps");
            return editor.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike(fileName, page);
    }

    /// <summary>The roof of the red house is blue, and the tones of its walls are open.</summary>
    [Theory]
    [InlineData("colors-100.png", 1280, 720, 1f)]
    [InlineData("colors-200.png", 2560, 1440, 2f)]
    public void TheColorsLookAsSaved(string fileName, int width, int height, float displayScale)
    {
        using TestEditor editor = new(canDraw: true, width, height, displayScale);
        Image page = SavedPicture.Draw(() =>
        {
            editor.Choose(editor.Editor.Library.FindByName("red-house")!);
            editor.FinishReading();
            Use(editor, "Change colors", withMouse: false);
            editor.FinishReading();
            ColorDraft draft = editor.Editor.Coloring.Draft!;
            ColorGroup roof = draft.Colors.Groups.Single(group => group.Name == "Roof");
            draft.History.Change("Roof", draft.Colors.With(roof.WithColor(new Color(0.18f, 0.37f, 0.69f))));
            draft.OpenGroups.Add(draft.Colors.Groups.Single(group => group.Name == "Walls").Path);
            draft.Title = "House by the sea";
            editor.Play("wait 1 step");
            editor.FinishReading();
            editor.Play("wait 10 steps");
            return editor.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike(fileName, page);
    }

    /// <summary>A small house was dragged onto the window. Nothing of it is saved, because there is no player.</summary>
    [Theory]
    [InlineData("adding-100.png", 1280, 720, 1f)]
    [InlineData("adding-200.png", 2560, 1440, 2f)]
    public void TheAddedPictureLooksAsSaved(string fileName, int width, int height, float displayScale)
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-imgedtr-");

        try
        {
            string file = Path.Combine(folder.FullName, "my_little-house.png");
            File.WriteAllBytes(file, DrawnFile.DrawHouse());
            using TestEditor editor = new(canDraw: true, width, height, displayScale);
            Image page = SavedPicture.Draw(() =>
            {
                editor.Play($"drop file {file}\nwait 1 step");
                editor.FinishReading();
                editor.Play("wait 10 steps");
                return editor.TakeScreenshot();
            });

            SavedPicture.AssertLooksLike(fileName, page);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>
    /// A window shows every step, also the one in which a picture takes the place of the one before. Then the page must not show the old one, whose
    /// texture is gone.
    /// </summary>
    [Fact]
    public void EveryStepCanBeDrawnWhilePicturesAreExchanged()
    {
        using TestEditor editor = new(canDraw: true);
        DrawUntilRead(editor);

        foreach (string picture in new[] { "red-house", "wooden-fence", "cartoon-toad", "beekeeper" })
        {
            editor.Choose(editor.Editor.Library.FindByName(picture)!);
            DrawUntilRead(editor);
        }

        editor.Editor.Chosen.ShowPart(editor.Editor.Chosen.Parts[0]);
        DrawUntilRead(editor);
        editor.OpenTab(EditorPage.Reserved);
        DrawUntilRead(editor);
        Assert.Null(editor.Editor.Chosen.Problem);

        editor.OpenTab(EditorPage.All);
        editor.Choose(editor.Editor.Library.FindByName("red-house")!);
        DrawUntilRead(editor);
        Use(editor, "Change colors", withMouse: false);
        DrawUntilRead(editor);
        ColorDraft draft = editor.Editor.Coloring.Draft!;

        foreach (ColorGroup group in draft.First.Groups.Take(3))
        {
            draft.History.Change(group.Name, draft.Colors.With(group.WithColor(Color.White)));
            editor.Play("wait 1 step");
            DrawUntilRead(editor);
        }

        Use(editor, "Back to the library", withMouse: false);
        DrawUntilRead(editor);
        Assert.Null(editor.Editor.Coloring.Shown.Problem);
    }

    /// <summary>Scrolls through the whole library while its pictures are still read. The longest step says whether that would stop the program.</summary>
    [Fact]
    public void ScrollingNeverStops()
    {
        long opening = Stopwatch.GetTimestamp();
        using TestEditor editor = new(canDraw: true);
        SavedPicture.Draw(editor.TakeScreenshot);
        double openingSeconds = Stopwatch.GetElapsedTime(opening).TotalSeconds;
        editor.PointAt("Baker");
        List<double> milliseconds = [];

        for (int step = 0; step < 400; step++)
        {
            long start = Stopwatch.GetTimestamp();
            editor.Play(step % 4 == 0 ? "turn wheel down 1" : "wait 1 step");
            milliseconds.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }

        milliseconds.Sort();
        TestContext.Current.TestOutputHelper!.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Open after {openingSeconds:0.00} s. Half of all steps take less than {milliseconds[200]:0.00} ms, 99 of 100 less than {milliseconds[395]:0.00} ms, the longest {milliseconds[^1]:0.00} ms."));

        Assert.True(openingSeconds < 5d, $"It opens only after {openingSeconds:0.0} s.");

        // A computer with much to do can need longer for one step, so only many slow steps are a mistake.
        Assert.True(milliseconds[380] < 16d, $"20 of 400 steps need more than {milliseconds[380]:0.0} ms.");
    }

    private static void DrawUntilRead(TestEditor editor)
    {
        SavedPicture.Draw(editor.TakeScreenshot);

        while (editor.Editor.Chosen.IsReading || editor.Editor.Coloring.IsReading)
        {
            editor.Editor.Chosen.Wait();
            editor.Editor.Coloring.Wait();
            editor.Play("wait 1 step");
            SavedPicture.Draw(editor.TakeScreenshot);
        }
    }

    private static string? GetManualPage(TestEditor editor)
    {
        using JsonDocument report = JsonDocument.Parse(editor.Report);
        return report.RootElement.GetProperty("manual").GetProperty("manualPage").GetString();
    }

    private static void Use(TestEditor editor, string control, bool withMouse)
    {
        if (withMouse)
        {
            // What is further down a side is scrolled into sight first, as the wheel would.
            editor.GiveKeyboardTo(control);
            editor.Click(control);
        }
        else
        {
            editor.GiveKeyboardTo(control);
            editor.PressKeys("enter");
        }
    }
}
