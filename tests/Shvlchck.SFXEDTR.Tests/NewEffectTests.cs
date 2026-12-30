// 261230_code
// 261228_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Effects that begin in the editor, and what is left of them when the program stops before they are saved.</summary>
public sealed class NewEffectTests : IDisposable
{
    private const string TorchName = "effects/light-and-moods/torch.json";

    private readonly TemporaryFolderOfPlayer player = new();
    private HeadlessGame<EffectsEditor> editor;
    private EditorHand hand;

    public NewEffectTests()
    {
        (editor, hand) = Start();
    }

    private EffectPage Page => editor.Game.EffectPage;

    public void Dispose()
    {
        editor.Dispose();
        player.Dispose();
    }

    [Fact]
    public void AnEffectBeginsWithNothingAndUndoGoesBackThere()
    {
        hand.MakeEffect("Tiny spark", beginning: 1);
        Assert.Empty(hand.File.Parts!);
        Assert.Equal("effects/fire-and-blasts/tiny-spark.json", hand.Document.Name);
        Assert.Equal(EditingWay.Parts, Page.Controls.Way);

        hand.AddPart("Sparks");
        string after = hand.Document.History.Current;
        hand.Click("Undo");
        Assert.Empty(hand.File.Parts!);
        hand.Click("Redo");
        Assert.Equal(after, hand.Document.History.Current);
    }

    [Fact]
    public void AReadyPartCanBeSavedAtOnce()
    {
        hand.MakeEffect("Tiny spark", beginning: 0, ready: "Sparks");
        Assert.True(Page.HasUnsavedChanges);

        hand.Click("Save");

        Assert.False(Page.HasUnsavedChanges);
        Assert.True(File.Exists(player.PathTo(hand.Document.Name)));
        Assert.Equal([hand.Document.Name], editor.Game.Library.Memory.Own);
        Assert.NotNull(editor.Game.Library.Find(hand.Document.Name));
        Assert.False(hand.Document.IsNew);
    }

    [Fact]
    public void ACopyBelongsBesideItsOriginal()
    {
        IReadOnlyList<ShelfEffect> effects = editor.Game.Library.Effects;
        int mood = effects.ToList().FindIndex(effect => effect.File.Mood is not null);
        hand.Click("New effect");
        hand.Choose("Begin with", 2);
        hand.Pick("copied effect", mood);
        hand.Type("Name", "Pink night");
        hand.Click("Make it");

        EffectFile original = effects[mood].File;
        Assert.Equal(("Pink night", original.Group, original.Theme, original.Style), (hand.File.Name, hand.File.Group, hand.File.Theme, hand.File.Style));
        Assert.Equal(original.Mood!.ToString(), hand.File.Mood!.ToString());
        hand.Click("Save");
        Assert.False(hand.Document.IsNew);
    }

    [Fact]
    public void ANameOfAnotherEffectIsRefused()
    {
        hand.MakeEffect("Torch", beginning: 1);

        Assert.Equal(EditorPage.Library, editor.Game.Page);
        hand.Type("Name", "My torch");
        hand.Click("Make it");
        Assert.Equal(EditorPage.Effect, editor.Game.Page);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANewEffectNeverTakesThePlaceOfAFileThatCannotBeRead(bool isKnown)
    {
        EffectLibrary library = editor.Game.Library;
        ShelfEffect torch = library.Find(TorchName)!;
        string draft = player.PathTo("effects/light-and-moods/draft.json");
        Directory.CreateDirectory(Path.GetDirectoryName(draft)!);
        File.WriteAllText(draft, "{ broken");

        // Or somebody writes it after the editor looked last.
        if (isKnown)
        {
            library.Reload();
        }

        ShvlchckException problem = Assert.Throws<ShvlchckException>(
            () => library.SaveAsNew(torch, Encoding.UTF8.GetString(library.Read(torch.Name)), "Draft"));

        Assert.Equal(EffectLibrary.NameNotAllowed, problem.Code);
        Assert.Equal("{ broken", File.ReadAllText(draft));
    }

    [Fact]
    public void APartThatBendsTheViewIsShownInAPlaceAndNotOnAPlainWall()
    {
        hand.MakeEffect("Hot spot", beginning: 1);
        Assert.Equal(BackdropKind.Dark, Page.Stage.Backdrop);

        hand.AddPart("Hot air");

        Assert.Equal(BackdropKind.Place, Page.Stage.Backdrop);
        hand.Click("Undo");
        Assert.Equal(BackdropKind.Place, Page.Stage.Backdrop);
    }

    [Fact]
    public void AnUnsavedEffectIsFoundAgainInTheLibrary()
    {
        hand.MakeEffect("Tiny spark", beginning: 0, ready: "Sparks");
        string text = hand.Document.History.Current;
        editor.Game.Open(editor.Game.Library.Find(TorchName)!);
        hand.Click("pages");
        hand.Play("press key left\npress key left\nwait 2 steps");

        hand.Click("Tiny spark##effects/fire-and-blasts/tiny-spark.json");

        Assert.Equal(text, hand.Document.History.Current);

        // The name is taken, although no file has it.
        hand.Click("pages");
        hand.Play("press key left\npress key left\nwait 2 steps");
        hand.MakeEffect("Tiny spark", beginning: 1);
        Assert.Equal(EditorPage.Library, editor.Game.Page);
    }

    [Fact]
    public void WhatWasNotSavedComesBackAfterTheProgramStopped()
    {
        hand.MakeEffect("Tiny spark", beginning: 0, ready: "Sparks");
        string newOne = hand.Document.History.Current;
        editor.Game.Open(editor.Game.Library.Find(TorchName)!);
        Page.Controls.GoTo(EditingWay.Parts);
        hand.Play("wait 2 steps");
        hand.Click("Copy part");
        string torch = hand.Document.History.Current;
        hand.Play("wait 150 steps");

        // Nobody closes the window here, as when the power goes out.
        Restart();
        Assert.True(editor.Game.Screen.HasPopup);
        hand.Play("press key enter\nwait 3 steps");

        Assert.Equal(TorchName, hand.Document.Name);
        Assert.Equal(torch, hand.Document.History.Current);
        Assert.Equal(["Tiny spark", "Torch light (2D)"], Page.UnsavedNames.Order());
        hand.Click("Undo");
        Assert.Equal(hand.Document.SavedText, hand.Document.History.Current);
        editor.Game.Open(Page.Unsaved.First(effect => effect.File.Name == "Tiny spark"));
        Assert.Equal(newOne, hand.Document.History.Current);
        Assert.True(hand.Document.IsNew);
    }

    [Fact]
    public void ThrownAwayWorkIsNotOfferedAgain()
    {
        ChangeTorch();
        Restart();
        hand.Click("Throw it away");
        Assert.False(Page.HasUnsavedChanges);

        Restart();

        Assert.False(editor.Game.Screen.HasPopup);
    }

    [Fact]
    public void WorkThatSomebodyDecidesAboutLaterStaysBesideNewWork()
    {
        ChangeTorch();
        Restart();
        hand.Play("press key escape\nwait 2 steps");
        hand.MakeEffect("Tiny spark", beginning: 0, ready: "Sparks");
        hand.Play("wait 150 steps");

        Restart();
        hand.Play("press key enter\nwait 3 steps");

        Assert.Equal(["Tiny spark", "Torch light (2D)"], Page.UnsavedNames.Order());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AfterClosingInTheUsualWayNothingIsOffered(bool isSaved)
    {
        ChangeTorch();

        if (isSaved)
        {
            // The window then closes by itself, and the program is not asked.
            hand.Play("press key s with control\nwait 2 steps");
        }
        else
        {
            hand.Play("ask to close\nwait 2 steps\npress key enter\nwait 2 steps");
            Assert.True(editor.IsClosed);
        }

        Restart();
        Assert.False(editor.Game.Screen.HasPopup);
    }

    private void ChangeTorch()
    {
        editor.Game.Open(editor.Game.Library.Find(TorchName)!);
        Page.Controls.GoTo(EditingWay.Parts);
        hand.Play("wait 2 steps");
        hand.Click("Copy part");
        hand.Play("wait 150 steps");
        Assert.True(Page.HasUnsavedChanges);
    }

    private void Restart()
    {
        editor.Dispose();
        (editor, hand) = Start();
    }

    /// <summary>An exported editor writes only into the player's folder, so the library stays as it is.</summary>
    private (HeadlessGame<EffectsEditor> Editor, EditorHand Hand) Start()
    {
        HeadlessGame<EffectsEditor> started = HeadlessGame.Start(
            start => new EffectsEditor(start), screenSize: new ScreenSize(1440, 860), playerFiles: player.Files, isExported: true);
        EditorHand itsHand = new(started);
        itsHand.Play("wait 3 steps");
        return (started, itsHand);
    }
}
