// 261229_code
// 261228_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The parts of an effect with their numbers, used with the mouse and the keyboard.</summary>
public sealed class PartsPageTests : IDisposable
{
    private const string BlastName = "effects/fire-and-blasts/big-blast.json";
    private const string RocketName = "effects/fire-and-blasts/crackling-stars.json";

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1440, 860));

    private readonly EditorHand hand;

    public PartsPageTests()
    {
        hand = new EditorHand(editor);
        hand.Play("wait 2 steps");
    }

    private EffectPage Page => editor.Game.EffectPage;

    private string Text => hand.Document.History.Current;

    public static TheoryData<string> Names =>
        [.. HeadlessGame.Start(start => new EffectsEditor(start)).Game.Library.Effects.Select(effect => effect.Name)];

    /// <summary>Everything that somebody can do with a part. Each action has the part that is chosen before it.</summary>
    public static TheoryData<string, string, string> Actions => new()
    {
        { BlastName, "smoke", "copy" },
        { BlastName, "smoke", "delete" },
        { BlastName, "trails", "delete" },
        { BlastName, "smoke", "name" },
        { BlastName, "flash", "up" },
        { BlastName, "flash", "down" },
        { BlastName, "smoke", "off" },
        { BlastName, "smoke", "add" },
        { BlastName, "smoke", "add from another effect" },
        { BlastName, "smoke", "start" },
        { BlastName, "smoke", "wait" },
        { BlastName, "smoke", "flow" },
        { BlastName, "smoke", "number" },
        { BlastName, "smoke", "one number" },
        { BlastName, "smoke", "curve" },
        { BlastName, "smoke", "control" },
        { BlastName, "smoke", "remove a number" },
        { BlastName, "smoke", "add a value" },
        { BlastName, "smoke", "color" },
        { BlastName, "smoke", "new color" },
        { BlastName, "smoke", "burst" },
        { BlastName, "streaks", "carrier" },
        { BlastName, "boom", "sound" },
        { BlastName, "ring", "switch" },
        { BlastName, "smoke", "drag" },
        { BlastName, "smoke", "control name" },
        { BlastName, "smoke", "remove control" },
        { BlastName, "smoke", "color name" },
        { BlastName, "smoke", "height" },
        { BlastName, "smoke", "place" },
    };

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [MemberData(nameof(Actions))]
    public void EveryActionIsUndoneAndDoneAgain(string name, string part, string action)
    {
        Open(name, part);
        string before = Text;

        Do(action);

        string after = Text;
        Assert.NotEqual(before, after);
        Assert.Null(editor.Game.Library.FindMistake(name, after));
        hand.Play("press key z with control\nwait 2 steps");
        Assert.Equal(before, Text);
        Assert.False(hand.Document.History.CanUndo);
        hand.Play("press key y with control\nwait 2 steps");
        Assert.Equal(after, Text);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void LookingAtEveryPartInEveryWayChangesNothing(string name)
    {
        editor.Game.Open(editor.Game.Library.Find(name)!);
        hand.Play("wait 2 steps");
        string before = Text;

        foreach (EditingWay way in (EditingWay[])[EditingWay.Parts, EditingWay.Variations, EditingWay.Simple, EditingWay.Parts])
        {
            Page.Controls.GoTo(way);
            hand.Play("wait 3 steps");
        }

        foreach (EffectPart part in hand.File.Parts ?? [])
        {
            hand.Document.ChosenPart = part.Id;
            hand.Play("wait 2 steps");
        }

        Assert.Same(before, Text);
        Assert.False(Page.HasUnsavedChanges);
        Assert.Contains("\"mistake\": \"\"", editor.GetState().ToJson());
    }

    [Fact]
    public void ThePartsAreListedInTheOrderInWhichTheyStart()
    {
        Open(BlastName, "light");
        hand.Pick("part list", 13);
        Assert.Equal("smoke", hand.Document.ChosenPart);

        hand.SetNumber("start", 0f);

        // It is still the chosen one, further up.
        Assert.Equal("smoke", hand.Document.ChosenPart);
        hand.Pick("part list", 13);
        Assert.Equal("embers", hand.Document.ChosenPart);
    }

    [Fact]
    public void APartIsShownAloneOnlyInTheView()
    {
        Open(BlastName, "boom");
        string before = Text;
        hand.Click("Show alone");
        hand.Click("Play (F3)");
        hand.Play("wait 20 steps");
        Assert.Equal(0, Page.Stage.ThingCount);
        Assert.Equal(before, Text);

        // The one that is alone goes along with the list.
        hand.Document.ChosenPart = "embers";
        hand.Play("wait 2 steps");
        hand.Click("Play (F3)");
        hand.Play("wait 20 steps");
        Assert.Equal(60, Page.Stage.ThingCount);
        hand.Click("Show alone");
        hand.Click("Play (F3)");
        hand.Play("wait 20 steps");
        Assert.True(Page.Stage.ThingCount > 60);
    }

    [Fact]
    public void WhatFollowsAPartIsShownWithIt()
    {
        EffectFile file = editor.Game.Library.Find(BlastName)!.File;

        EffectFile alone = EffectDocument.ShowOnly(file, "streaks");

        Assert.Equal(["trails", "streaks"], alone.Parts!.Where(part => part.IsOff != true).Select(part => part.Id));
    }

    [Fact]
    public void DraggingANameIsOneChangeAndNoClick()
    {
        Open(BlastName, "smoke");
        Amount before = FindSmokeSize();
        Vector2 place = hand.Find("Size");
        hand.Play(MoveMouse(place) + "\nhold press for 2 steps");

        for (int step = 1; step <= 6; step++)
        {
            hand.Play(MoveMouse(place + new Vector2(step * 20f, 0f)) + "\nhold press for 1 step");
        }

        hand.Play("wait 2 steps");
        Assert.Equal(before.To * 2f, FindSmokeSize().To, 0.1f);
        Assert.False(hand.CanSee("Keep it in variations"));
        hand.Play("press key z with control\nwait 2 steps");
        Assert.Equal(before, FindSmokeSize());
    }

    [Fact]
    public void ASmallerNumberThatPassesTheLargerOneTakesItAlong()
    {
        Open(BlastName, "smoke");

        hand.SetNumber("size", 8f);

        Assert.Equal(8f, FindSmokeSize().From);
        Assert.Equal(14.4f, FindSmokeSize().To, 0.01f);
    }

    [Fact]
    public void AnotherStyleGetsNumbersOfItsOwn()
    {
        Open(BlastName, "smoke");
        Amount before = FindSmokeSize();
        hand.Choose("Style", (int)ArtStyleName.PixelArt);

        hand.SetNumber("size", 1f, 2f);

        Assert.Equal(before, FindSmokeSize());
        Assert.Equal(1f, hand.File.Styles!["pixelArt"]["smoke.size"].From);
    }

    [Fact]
    public void AMistakeIsNamedBeforeSomebodySaves()
    {
        hand.MakeEffect("Empty", beginning: 1);

        Assert.Contains("It cannot be saved like this.", editor.GetState().ToJson());

        hand.AddPart("Sparks");
        Assert.Contains("\"mistake\": \"\"", editor.GetState().ToJson());
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(200, 100)]
    [InlineData(5000, 3000)]
    public void EveryWayFitsIntoAnyWindow(int width, int height)
    {
        using HeadlessGame<EffectsEditor> resized = HeadlessGame.Start(
            start => new EffectsEditor(start), screenSize: new ScreenSize(width, height) { DisplayScale = 2f });
        resized.Play("wait 1 step");
        resized.Game.Open(resized.Game.Library.Find(RocketName)!);

        foreach (EditingWay way in Enum.GetValues<EditingWay>())
        {
            resized.Game.EffectPage.Controls.GoTo(way);
            resized.Play("wait 15 steps");
        }

        Assert.False(resized.Game.EffectPage.HasUnsavedChanges);
    }

    private static string MoveMouse(Vector2 place)
    {
        return string.Create(CultureInfo.InvariantCulture, $"move mouse to {place.X:0.#} {place.Y:0.#}");
    }

    private Amount FindSmokeSize()
    {
        return ((PuffsPart)hand.File.Parts!.First(part => part.Id == "smoke")).Size;
    }

    private void Open(string name, string part)
    {
        editor.Game.Open(editor.Game.Library.Find(name)!);
        Page.Controls.GoTo(EditingWay.Parts);
        hand.Document.ChosenPart = part;
        hand.Play("wait 3 steps");
    }

    private void Do(string action)
    {
        switch (action)
        {
            case "copy":
                hand.Click("Copy part");
                break;
            case "delete":
                hand.Click("Delete");
                break;
            case "name":
                hand.Type("Name", "Gray cloud");
                Assert.Equal("grayCloud", hand.Document.ChosenPart);
                break;
            case "up":
                hand.Click("Up");
                break;
            case "down":
                hand.Click("Down");
                break;
            case "off":
                hand.Click("Off");
                break;
            case "add":
                hand.AddPart("Rocket");
                break;
            case "add from another effect":
                hand.Click("Add a part");
                hand.Choose("Kind", PartKind.All.Count);
                hand.Pick("other effects", 3);
                hand.Click("Add it");
                break;
            case "start":
                hand.Choose("Begins", 2);
                break;
            case "wait":
                hand.SetNumber("start", 1f);
                break;
            case "flow":
                hand.Choose("They come", (int)PartFlow.StreamUntilTheEnd);
                break;
            case "number":
                hand.SetNumber("count", 5f);
                break;
            case "one number":
                hand.Click("Size");
                hand.Choose("It is", 0);
                break;
            case "curve":
                hand.Click("Size");
                hand.Choose("Over time", 0);
                break;
            case "control":
                hand.Click("Time of each");
                hand.Choose("Control", 0);
                break;
            case "remove a number":
                hand.Click("Show everything");
                hand.Click("Opacity");
                hand.Click("Remove this value");
                break;
            case "add a value":
                hand.Click("Show everything");
                hand.Choose("Add a value", 1);
                break;
            case "color":
                hand.Choose("Color", 0);
                break;
            case "new color":
                hand.Choose("Color", hand.File.Colors.Count);
                break;
            case "burst":
                hand.Click("Show everything");
                hand.Choose("Another part", 1);
                break;
            case "carrier":
                hand.Choose("Behind", 0);
                break;
            case "sound":
                hand.Choose("Sound", 1);
                break;
            case "switch":
                hand.Click("Show everything");
                hand.Click("Lies flat");
                break;
            case "drag":
                Vector2 place = hand.Find("How many");
                hand.Play($"{MoveMouse(place)}\nhold press for 2 steps\n{MoveMouse(place + new Vector2(60f, 0f))}\nhold press for 2 steps\nwait 2 steps");
                break;
            default:
                DoOnThePageForControls(action);
                break;
        }
    }

    private void DoOnThePageForControls(string action)
    {
        hand.GoTo(EditingWay.Simple);
        hand.Click("Set up this page");

        switch (action)
        {
            case "control name":
                hand.Type("Name", "Ball");
                break;
            case "remove control":
                hand.Click("Remove this control");
                break;
            case "color name":
                hand.Type("Color 1", "Glow");
                break;
            case "height":
                hand.Type("How high it is", "9");
                break;
            case "place":
                hand.Choose("A game puts it", 0);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, "This action is not known.");
        }
    }
}
