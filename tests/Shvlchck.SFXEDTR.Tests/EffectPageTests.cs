// 270101_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Finds, changes, saves and copies effects, in a copy of the library so that the real one stays as it is.</summary>
public sealed class EffectPageTests : IDisposable
{
    private const string TorchName = "effects/light-and-moods/torch.json";

    private readonly TemporaryGames games = new();
    private readonly TemporaryFolderOfPlayer player = new();
    private readonly string dataFolder;
    private HeadlessGame<EffectsEditor> editor;

    public EffectPageTests()
    {
        dataFolder = games.AddCopy(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"), "editors/SFXEDTR/src/data");

        // The editor opens its manual at the start. These tests need only that it is there.
        string manual = Path.Combine(games.Folder, "editors/SFXEDTR/docs/man");
        Directory.CreateDirectory(manual);
        File.WriteAllText(Path.Combine(manual, "README.md"), "# SFXEDTR\n");

        games.AddGame("First");
        editor = Start();
        editor.Play("wait 2 steps");
    }

    private EffectPage Page => editor.Game.EffectPage;

    private EffectDocument Document => Page.Document!;

    /// <summary>The folders with effects. One editor saves all files of one, because starting an editor for each file takes long.</summary>
    public static TheoryData<string> Folders =>
        [.. Directory.EnumerateDirectories(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data/effects")).Select(path => Path.GetFileName(path))];

    public void Dispose()
    {
        editor.Dispose();
        player.Dispose();
        games.Dispose();
    }

    [Theory]
    [InlineData("boom", "Shaking and flashes")]
    [InlineData("blue night", "Moods")]
    [InlineData("rocket", "Fireworks")]
    [InlineData("chimney", "Smoke")]
    public void WordsFindEffects(string words, string group)
    {
        GiveKeyboardTo("search");
        editor.Play($"type \"{words}\"\nwait 2 steps");

        Assert.Contains(editor.Game.LibraryPage.Cards, card => card.Group == group);
        Assert.True(editor.Game.LibraryPage.Cards.Count < 6);
    }

    [Fact]
    public void AThemeShowsOnlyItsCards()
    {
        GiveKeyboardTo("themes");
        editor.Play("press key down\nwait 1 step");

        string[] groups = [.. editor.Game.LibraryPage.Cards.Select(card => card.Group).Distinct().Order()];
        Assert.Equal(["Bending", "Embers and ash", "Explosions", "Fire", "Fireworks", "Smoke"], groups);
    }

    [Theory]
    [InlineData("effects/nature-and-ground/metal-sparks.json")]
    [InlineData("effects/hits/heavy-hit.json")]
    public void ThePictureOfABurstShowsItAfterItHasFlownApart(string name)
    {
        editor.Game.Open(editor.Game.Library.Find(name)!);

        Page.Stage.GoToStill();

        Assert.InRange(Page.Stage.Seconds, 0.15f, 1f);
        Assert.True(Page.Stage.ThingCount > 0);
    }

    [Fact]
    public void ACardOpensItsEffect()
    {
        GiveKeyboardTo("Lamps and glow");
        editor.Play("press key enter\nwait 30 steps");

        Assert.Equal(EditorPage.Effect, editor.Game.Page);
        Assert.Equal(TorchName, Document.Name);
        Assert.True(Page.Stage.ThingCount > 0);
    }

    [Fact]
    public void TheNumberOfPicturesChangesOnlyTheView()
    {
        Open(TorchName);
        Choose("Style", (int)ArtStyleName.PixelArt);
        Assert.Equal(ArtStyle.PixelArt, Page.Look);

        Choose("Redraw", 1);
        Assert.Equal(6f, Page.Look.PicturesPerSecond);
        Assert.Contains("6 a second", editor.GetState().ToJson());

        Choose("Redraw", GameData.OpenFolder(dataFolder).Read("editor.json", EditorFile.Format).PicturesPerSecond.Count + 1);
        Assert.Null(Page.Look.PicturesPerSecond);
        Assert.Equal(ArtStyle.PixelArt.PixelsPerUnit, Page.Look.PixelsPerUnit);
        Assert.False(Document.History.HasUnsavedChanges);

        // It stays while somebody looks through the library.
        Open("effects/fire-and-blasts/shock-wave.json");
        Assert.Null(Page.Look.PicturesPerSecond);
    }

    [Fact]
    public void ALampIsDraggedOverTheStreet()
    {
        OpenStreetLamp();
        Vector2 before = FindLamp();

        Drag(before, before + new Vector2(80f, -30f));

        Vector2 after = FindLamp();
        Assert.InRange(after.X - before.X, 50f, 110f);
        Assert.True(after.Y != before.Y);
        Assert.False(Document.History.HasUnsavedChanges);
        Assert.False(Page.Stage.IsCameraHeld);

        // It stays there when a value changes or the effect begins again.
        Page.Stage.Restart();
        Assert.Equal(after, FindLamp());

        // Another backdrop is another place.
        Choose("Backdrop", 0);
        Choose("Backdrop", 1);
        Assert.NotEqual(after, FindLamp());
    }

    [Fact]
    public void TheHandleAboveALampRaisesIt()
    {
        OpenStreetLamp();
        Vector2 before = FindLamp();
        Vector2 ground = Page.Stage.FindInView(StagePoint.Place, View, isOnGround: true)!.Value;
        Vector2 handle = before - new Vector2(0f, 46f);

        Drag(handle, handle + new Vector2(0f, 60f));

        Assert.Equal(before.X, FindLamp().X, 1f);
        Assert.Equal(before.Y + 60f, FindLamp().Y, 8f);
        Assert.Equal(ground, Page.Stage.FindInView(StagePoint.Place, View, isOnGround: true));
    }

    [Fact]
    public void NothingMovesWhenTheMouseIsBesideTheHandles()
    {
        OpenStreetLamp();
        Vector2 before = FindLamp();

        Drag(before + new Vector2(60f, 60f), before + new Vector2(160f, 60f));

        Assert.Equal(before, FindLamp());
    }

    [Fact]
    public void ALampIsMovedWithTheKeyboardAndPutBack()
    {
        OpenStreetLamp();
        Vector2 before = FindLamp();

        GiveKeyboardTo("lamp");
        editor.Play("press key right\npress key right\npress key pageDown");
        Assert.True(FindLamp().X > before.X + 5f);
        Assert.True(FindLamp().Y > before.Y + 5f);

        editor.Play("press key home");
        Assert.Equal(before, FindLamp());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void ALampOfAFlatWorldFollowsTheMouse(int backdrop)
    {
        Open(TorchName);
        Choose("Backdrop", backdrop);
        Vector2 before = FindLamp();

        Drag(before, before + new Vector2(90f, 40f));

        Assert.Equal(before.X + 90f, FindLamp().X, 1f);
        Assert.Equal(before.Y + 40f, FindLamp().Y, 1f);
    }

    [Fact]
    public void AMoodIsEverywhereAndHasNoHandles()
    {
        Open("effects/light-and-moods/blue-night.json");

        Assert.False(Page.Stage.CanMove);
        Assert.False(editor.Game.Screen.GiveKeyboardTo("lamp"));
        Assert.False(editor.Game.Screen.GiveKeyboardTo("place"));
    }

    [Fact]
    public void AnEffectWithoutColorsCanBeChanged()
    {
        Open("effects/light-and-moods/sun-glare.json");
        string text = Document.History.Current;

        GiveKeyboardTo("Glare");
        editor.Play("press key right\nwait 2 steps");

        Assert.NotEqual(text, Document.History.Current);
    }

    [Fact]
    public void ASliderChangesTheEffectAndUndoBringsItBack()
    {
        Open(TorchName);
        string before = Document.History.Current;
        GiveKeyboardTo("Size");
        editor.Play("press key right\nwait 60 steps");
        Assert.NotEqual(before, Document.History.Current);

        editor.Play("press key z with control\nwait 1 step");

        Assert.Equal(before, Document.History.Current);
    }

    [Fact]
    public void AKeyJumpsBetweenSavedAndCurrent()
    {
        Open(TorchName);
        editor.Play("press compare\nwait 1 step");
        Assert.False(Document.ShowsSaved);
        ChangeSize();
        string changed = Document.History.Current;

        editor.Play("press compare\nwait 1 step");
        Assert.Equal(Document.SavedText, Document.ShownText);

        editor.Play("press compare\nwait 1 step");
        Assert.Equal(changed, Document.ShownText);
    }

    [Fact]
    public void SavingChangesOnlyWhatWasChanged()
    {
        string[] before = File.ReadAllLines(PathTo(TorchName));
        Open(TorchName);
        ChangeSize();
        editor.Play("press key s with control\nwait 1 step");

        string[] after = File.ReadAllLines(PathTo(TorchName));
        Assert.Single(after.Except(before));
        Assert.Empty(before.Except(after));
        Assert.False(Document.History.HasUnsavedChanges);
        Assert.Equal(EffectEdits.ToText(File.ReadAllBytes(PathTo(TorchName))), Document.SavedText);
    }

    [Theory]
    [MemberData(nameof(Folders))]
    public void SavingWithoutAChangeLeavesTheFilesTheSame(string folder)
    {
        string[] names = [.. editor.Game.Library.Effects.Select(effect => effect.Name).Where(name => name.StartsWith($"effects/{folder}/", StringComparison.Ordinal))];
        Assert.NotEmpty(names);

        foreach (string name in names)
        {
            byte[] before = File.ReadAllBytes(PathTo(name));

            editor.Game.Library.Save(name, new EffectDocument(editor.Game.Library.Find(name)!).History.Current);

            Assert.True(before.AsSpan().SequenceEqual(File.ReadAllBytes(PathTo(name))), $"{name} is different after it was saved.");
        }
    }

    [Fact]
    public void AFileWithAMistakeIsNeverWritten()
    {
        byte[] before = File.ReadAllBytes(PathTo(TorchName));
        string broken = Encoding.UTF8.GetString(before).Replace("\"particles\"", "\"unknown\"");

        Assert.Throws<ShvlchckException>(() => editor.Game.Library.Save(TorchName, broken));

        Assert.Equal(before, File.ReadAllBytes(PathTo(TorchName)));
    }

    [Fact]
    public void ANewEffectGetsItsOwnFile()
    {
        byte[] before = File.ReadAllBytes(PathTo(TorchName));
        Open(TorchName);
        ChangeSize();
        SaveAs("Blue torch");

        Assert.Equal("effects/light-and-moods/blue-torch.json", Document.Name);
        Assert.Equal(before, File.ReadAllBytes(PathTo(TorchName)));
        Assert.True(File.Exists(PathTo(Document.Name)));
        Assert.Equal([Document.Name], editor.Game.Library.Memory.Own);
        Assert.False(Page.HasUnsavedChanges);
    }

    [Fact]
    public void ANameThatExistsIsRefused()
    {
        byte[] before = File.ReadAllBytes(PathTo("effects/light-and-moods/lantern.json"));
        Open(TorchName);
        SaveAs("Lantern");

        Assert.Equal(TorchName, Document.Name);
        Assert.Contains("already an effect with this name", editor.GetState().ToJson());
        Assert.Equal(before, File.ReadAllBytes(PathTo("effects/light-and-moods/lantern.json")));
    }

    [Fact]
    public void ACopyGoesIntoTheChosenGame()
    {
        Open(TorchName);
        CopyToFirstGame();
        string copy = Path.Combine(games.Folder, "games/First/src/data/effects/torch.json");
        Assert.Equal("Torch light (2D)", Effect.Load(GameData.OpenFolder(Path.Combine(games.Folder, "games/First/src/data")), "effects/torch.json").Name);

        File.WriteAllText(copy, File.ReadAllText(copy).Replace("\"Torch light (2D)\"", "\"Other torch\""));
        editor.Play("press reload\nwait 1 step");
        CopyToFirstGame();
        Assert.True(Page.Copies.IsAsking);
        Assert.Contains("Other torch", File.ReadAllText(copy));

        editor.Play("press key enter\nwait 2 steps");
        Assert.DoesNotContain("Other torch", File.ReadAllText(copy));
    }

    [Fact]
    public void ThePrototypesAreOfferedBesideTheOtherGames()
    {
        games.AddPrototype("Second");
        editor.Dispose();

        editor = Start();

        Assert.Equal(["First", "Second"], editor.Game.Library.Games.Select(game => game.Title));
    }

    [Fact]
    public void AnotherFolderIsRemembered()
    {
        string outside = games.AddGameOutside("Far");
        Open(TorchName);
        editor.Play($"answer gameFolder with {outside}\nwait 1 step");
        Assert.Contains("Far", Page.Copies.LastNote);

        editor.Dispose();
        editor = Start();

        Assert.Contains(editor.Game.Library.Games, game => game.Title == "Far");
    }

    [Fact]
    public void ReadingAgainShowsWhatSomebodyElseWrote()
    {
        Open(TorchName);
        ChangeSize();
        string mine = Document.History.Current;
        string theirs = File.ReadAllText(PathTo(TorchName)).Replace("\"Torch light (2D)\"", "\"Wild torch\"");
        File.WriteAllText(PathTo(TorchName), theirs);

        editor.Play("press reload\nwait 1 step");

        Assert.Equal("Wild torch", editor.Game.Library.Find(TorchName)!.File.Name);
        Assert.Equal(mine, Document.History.Current);
        editor.Play("press key z with control\nwait 1 step");
        Assert.Contains("Wild torch", Document.History.Current);
    }

    [Fact]
    public void ABrokenFileIsNamedAndTheOthersStay()
    {
        File.WriteAllText(PathTo(TorchName), "{ broken");

        editor.Play("press reload\nwait 1 step");

        Assert.Contains(editor.Game.Library.Problems, problem => problem.Contains("torch.json", StringComparison.Ordinal));
        Assert.True(editor.Game.Library.Effects.Count > 10);
    }

    [Fact]
    public void ItAsksBeforeUnsavedEffectsAreLost()
    {
        Open(TorchName);
        ChangeSize();

        editor.Play("ask to close\nwait 2 steps");

        Assert.False(editor.IsClosed);
        Assert.True(editor.Game.Screen.HasPopup);
    }

    [Fact]
    public void CalmEffectsAndFavoritesAreRemembered()
    {
        Open(TorchName);
        GiveKeyboardTo("Calm");
        editor.Play("press key space\nwait 1 step");
        GiveKeyboardTo("Favorite");
        editor.Play("press key space\nwait 1 step");
        Assert.True(Page.Stage.IsCalm);

        editor.Dispose();
        editor = Start();

        Assert.True(editor.Game.Library.Memory.IsCalm);
        Assert.Equal([TorchName], editor.Game.Library.Memory.Favorites);
    }

    [Fact]
    public void AnExportedEditorWritesIntoTheFolderOfThePlayer()
    {
        byte[] before = File.ReadAllBytes(PathTo(TorchName));
        editor.Dispose();
        editor = Start(isExported: true);
        editor.Play("wait 1 step");
        Open(TorchName);
        ChangeSize();
        editor.Play("press key s with control\nwait 1 step");

        Assert.Equal(before, File.ReadAllBytes(PathTo(TorchName)));
        Assert.True(File.Exists(player.PathTo(TorchName)));
        Assert.False(Document.History.HasUnsavedChanges);
    }

    [Fact]
    public void WithoutAPlayerNothingIsWritten()
    {
        byte[] before = File.ReadAllBytes(PathTo(TorchName));
        editor.Dispose();
        editor = HeadlessGame.Start(start => new EffectsEditor(start), data: GameData.OpenFolder(dataFolder));
        editor.Play("wait 1 step");
        Open(TorchName);
        ChangeSize();
        editor.Play("press key s with control\nwait 1 step");
        CopyToFirstGame();

        Assert.Equal(before, File.ReadAllBytes(PathTo(TorchName)));
        Assert.False(File.Exists(Path.Combine(games.Folder, "games/First/src/data/effects/torch.json")));
        Assert.Contains("Nothing is copied", Page.Copies.LastNote);
    }

    [Fact]
    public void ANumberCanBeTypedOnTheSecondPage()
    {
        Open(TorchName);
        string before = Document.History.Current;
        GiveKeyboardTo("control pages");
        editor.Play("press key right\nwait 1 step");
        string lamp = EffectDocument.Read(before).Parts!.First(part => part is LampPart).Id;
        Document.ChosenPart = lamp;
        editor.Play("wait 1 step");
        GiveKeyboardTo($"##{lamp}.reach from");
        editor.Play("press key a with control\ntype \"2\"\npress key enter\nwait 1 step");

        Assert.NotEqual(before, Document.History.Current);
        Assert.Null(editor.Game.Library.FindMistake(TorchName, Document.History.Current));
    }

    private HeadlessGame<EffectsEditor> Start(bool isExported = false)
    {
        return HeadlessGame.Start(
            start => new EffectsEditor(start),
            screenSize: new ScreenSize(1600, 900),
            data: GameData.OpenFolder(dataFolder),
            playerFiles: player.Files,
            isExported: isExported);
    }

    private string PathTo(string name)
    {
        return Path.Combine(dataFolder, name);
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find(name)!);
        editor.Play("wait 2 steps");
    }

    private void ChangeSize()
    {
        GiveKeyboardTo("Size");
        editor.Play("press key right\npress key right\nwait 2 steps");
        Assert.True(Document.History.HasUnsavedChanges);
    }

    private void SaveAs(string name)
    {
        GiveKeyboardTo("Save as a new one");
        editor.Play("press key space\nwait 1 step");
        GiveKeyboardTo("New name");
        editor.Play($"type \"{name}\"\npress key enter\nwait 1 step");
        GiveKeyboardTo("Save the new one");
        editor.Play("press key space\nwait 2 steps");
    }

    private void CopyToFirstGame()
    {
        Choose("Game", 1);
        GiveKeyboardTo("Copy");
        editor.Play("press key space\nwait 2 steps");
    }

    /// <summary>Opens it with the camera standing still, so that only the lamp moves in the view.</summary>
    private void OpenStreetLamp()
    {
        Open("effects/light-and-moods/street-lamp.json");
        GiveKeyboardTo("Pause");
        editor.Play("press key space\nwait 15 steps");
    }

    private ScreenSize View => new((int)Page.ViewArea.Width, (int)Page.ViewArea.Height);

    /// <summary>Gives where the lamp is in the view, in pixels.</summary>
    private Vector2 FindLamp()
    {
        return Page.Stage.FindInView(StagePoint.Place, View)!.Value;
    }

    /// <summary>Drags from one place in the view to another one.</summary>
    private void Drag(Vector2 from, Vector2 to)
    {
        Vector2 corner = new(Page.ViewArea.Left, Page.ViewArea.Top);
        editor.Play($"{MoveMouse(corner + from)}\nhold press for 2 steps\n{MoveMouse(corner + ((from + to) / 2f))}\nhold press for 2 steps\n"
            + $"{MoveMouse(corner + to)}\nhold press for 2 steps\nwait 2 steps");
    }

    private static string MoveMouse(Vector2 place)
    {
        return string.Create(CultureInfo.InvariantCulture, $"move mouse to {place.X:0.##} {place.Y:0.##}");
    }

    /// <summary>Chooses from a list that opens.</summary>
    private void Choose(string name, int index)
    {
        GiveKeyboardTo(name);
        editor.Play("press key enter\npress key home\n" + string.Concat(Enumerable.Repeat("press key down\n", index)) + "press key enter\nwait 1 step");
    }

    private void GiveKeyboardTo(string name)
    {
        Assert.True(editor.Game.Screen.GiveKeyboardTo(name), $"There is no control named '{name}'.");
    }
}
