// 261230_code
// 261230_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The page with the effects that are only heard, beside the library with those that can be seen.</summary>
public sealed class SoundsPageTests : IDisposable
{
    private const string GustsName = "effects/weather-and-sky/gusts.json";

    private readonly TemporaryFolderOfPlayer player = new();
    private readonly HeadlessGame<EffectsEditor> editor;
    private readonly EditorHand hand;

    public SoundsPageTests()
    {
        // An exported editor writes only into the player's folder, so the library stays as it is.
        editor = HeadlessGame.Start(
            start => new EffectsEditor(start), screenSize: new ScreenSize(1280, 720), playerFiles: player.Files, isExported: true);
        hand = new EditorHand(editor);
        hand.Play("wait 2 steps");
    }

    private EffectLibrary Library => editor.Game.Library;

    private IEnumerable<PlayedSound> GoingOn => editor.PlayedSounds.Where(sound => sound.IsLoop && sound.StoppedStep is null);

    public void Dispose()
    {
        editor.Dispose();
        player.Dispose();
    }

    [Fact]
    public void EveryEffectIsOnTheOnePageWhereItBelongs()
    {
        OpenSounds();
        string[] seen = ListEffects(editor.Game.LibraryPage);
        string[] heard = ListEffects(editor.Game.SoundsPage);

        Assert.Equal(Library.Effects.Select(effect => effect.Name).Order(), seen.Concat(heard).Order());
        Assert.All(heard, name => Assert.Equal(EffectTheme.Sounds, Library.Find(name)!.File.Theme));

        // What is seen and heard is with what is seen.
        Assert.Contains("effects/weather-and-sky/downpour.json", seen);
        Assert.Contains("effects/sounds/steady-rain.json", heard);
        Assert.Contains("effects/sounds/cave.json", heard);
    }

    [Fact]
    public void TheLibraryHasNoThemeForSoundsAndTheOtherPageHasNoListOfThemes()
    {
        Assert.DoesNotContain("\"Sounds\"", ReadState("library")["theme"]!.ToJsonString());
        Assert.True(hand.CanSee("themes"));

        OpenSounds();

        Assert.False(hand.CanFind("themes"));
        Assert.False(hand.CanFind("Style"));
        Assert.True(hand.CanSee("Favorites"));
    }

    /// <summary>The page is found from what is in the file, so an effect that is changed moves along.</summary>
    [Fact]
    public void AnEffectThatIsNoLongerSeenMovesToTheOtherPage()
    {
        Assert.Contains(GustsName, ListEffects(editor.Game.LibraryPage));
        JsonObject text = JsonNode.Parse(Library.Read(GustsName))!.AsObject();
        text.Remove("wind");
        text.Remove("controls");

        // As everywhere, a file is saved from the page of its effect.
        editor.Game.Open(Library.Find(GustsName)!);
        hand.Play("wait 1 step");
        Library.Save(GustsName, text.ToJsonString());

        OpenSounds();

        Assert.DoesNotContain(GustsName, ListEffects(editor.Game.LibraryPage));
        Assert.Contains(GustsName, ListEffects(editor.Game.SoundsPage));

        // It kept its theme, so now there are two to choose from.
        Assert.True(hand.CanFind("themes"));
    }

    [Theory]
    [InlineData("Rain that is heard", true)]
    [InlineData("Rooms", false)]
    [InlineData("Filters", false)]
    [InlineData("Steps", false)]
    public void ACardIsHeardWhileTheMouseRestsOnIt(string card, bool goesOn)
    {
        OpenSounds();
        hand.Play("wait 30 steps");
        Assert.Empty(editor.PlayedSounds);

        hand.MoveTo(hand.Find(card));
        hand.Play("wait 120 steps");
        Assert.NotEmpty(editor.PlayedSounds);
        Assert.True(!goesOn || GoingOn.Any());

        MoveAway();
        int count = editor.PlayedSounds.Count;
        hand.Play("wait 200 steps");
        Assert.Empty(GoingOn);
        Assert.Equal(count, editor.PlayedSounds.Count);
    }

    [Fact]
    public void WithoutSoundNoCardIsHeard()
    {
        OpenSounds();
        hand.Click("Sound");
        Assert.False(Library.Memory.HasSound);

        hand.MoveTo(hand.Find("Rain that is heard"));
        hand.Play("wait 120 steps");

        Assert.Empty(editor.PlayedSounds);
    }

    [Fact]
    public void CardsOfTheLibraryStaySilent()
    {
        hand.Type("search", "downpour");
        hand.MoveTo(hand.Find("Rain and snow"));
        hand.Play("wait 120 steps");

        Assert.NotNull(editor.Game.LibraryPage.Hovered);
        Assert.Empty(editor.PlayedSounds);
    }

    [Fact]
    public void ACardOpensItsSoundWhichIsStillHeard()
    {
        OpenSounds();
        hand.Click("Wind that is heard");
        hand.Play("wait 60 steps");

        Assert.Equal(EditorPage.Effect, editor.Game.Page);
        Assert.Equal("Wind that is heard", hand.File.Group);
        Assert.Single(GoingOn);
    }

    [Theory]
    [InlineData("thunder hills", false, "Nothing fits here, but something on the page Sounds does.")]
    [InlineData("campfire flame", true, "Nothing fits here, but something on the page Library does.")]
    [InlineData("qqqq", false, "Nothing fits. Take away a word or a filter.")]
    [InlineData("qqqq", true, "Nothing fits. Take away a word or a filter.")]
    public void ASearchWithoutResultsSaysWhereThereAreSome(string words, bool isOnSounds, string answer)
    {
        if (isOnSounds)
        {
            OpenSounds();
        }

        hand.Type("search", words);

        Assert.Equal(answer, ReadState(isOnSounds ? "sounds" : "library")["found"]!.GetValue<string>());
    }

    [Fact]
    public void ANewSoundIsACopyAndComesBackToItsPage()
    {
        OpenSounds();
        hand.Click("New sound");
        ShelfEffect original = Library.Effects.Where(effect => effect.File.IsOnlyHeard).ElementAt(3);
        hand.Pick("copied effect", 3);
        hand.Type("Name", "Tiny noise");
        hand.Click("Make it");

        Assert.Equal(EditorPage.Effect, editor.Game.Page);
        Assert.Equal((original.File.Group, original.File.Theme), (hand.File.Group, hand.File.Theme));
        Assert.Equal(original.File.Sound, hand.File.Sound);

        // Until it is saved, only the page where it belongs has a way back to it.
        string wayBack = $"Tiny noise##{hand.Document.Name}";
        OpenSounds();
        Assert.True(hand.CanFind(wayBack));
        hand.Play("press key left\nwait 2 steps");
        Assert.Equal(EditorPage.Library, editor.Game.Page);
        Assert.False(hand.CanFind(wayBack));

        OpenSounds();
        hand.Click(wayBack);
        hand.Click("Save");
        OpenSounds();
        Assert.Contains(hand.Document.Name, ListEffects(editor.Game.SoundsPage));
        hand.Click("My own");
        Assert.Equal([hand.Document.Name], ListEffects(editor.Game.SoundsPage));
    }

    /// <summary>The usual choice must belong to the copy that is shown first, also when nobody clicks into the list.</summary>
    [Fact]
    public void ANewSoundWithOnlyANameIsBesideItsOriginal()
    {
        OpenSounds();
        hand.Click("New sound");
        hand.Type("Name", "Tiny noise");
        hand.Click("Make it");

        EffectFile original = Library.Effects.First(effect => effect.File.IsOnlyHeard).File;
        Assert.Equal((original.Group, original.Theme, original.Sound), (hand.File.Group, hand.File.Theme, hand.File.Sound));
        Assert.Equal(original.Views, hand.File.Views);
    }

    private static string[] ListEffects(LibraryPage page)
    {
        return [.. page.Cards.SelectMany(card => card.Versions).Select(version => version.Name)];
    }

    private JsonNode ReadState(string group)
    {
        return JsonNode.Parse(editor.GetState().ToJson())![group]!;
    }

    /// <summary>Goes to the page with its tab, and lets the library look at its files again on the way.</summary>
    private void OpenSounds()
    {
        // A click into the middle of the tabs would open another page for a moment, which can be heard.
        MoveAway();
        Assert.True(editor.Game.Screen.GiveKeyboardTo("pages"));
        hand.Play("press key left\npress key left\npress key left\npress key left\nwait 2 steps\npress key right\nwait 2 steps");
        Assert.Equal(EditorPage.Sounds, editor.Game.Page);
    }

    private void MoveAway()
    {
        hand.Play("move mouse to 640 14\nwait 2 steps");
    }
}
