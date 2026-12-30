// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The timeline of an effect, used with the mouse and the keyboard, and compared with what really plays.</summary>
public sealed class TimelineTests : IDisposable
{
    private const string BlastName = "effects/fire-and-blasts/big-blast.json";
    private const string CampfireName = "effects/fire-and-blasts/campfire.json";
    private const float StepSeconds = 1f / 60f;

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1440, 860));

    private readonly EditorHand hand;

    public TimelineTests()
    {
        hand = new EditorHand(editor);
        hand.Play("wait 2 steps");
    }

    /// <summary>The folders of the library. One editor opens all effects of a folder, because starting it takes the most time.</summary>
    public static TheoryData<string> Folders =>
        [.. HeadlessGame.Start(start => new EffectsEditor(start)).Game.Library.Effects.Select(effect => FindFolder(effect.Name)).Distinct()];

    private EffectPage Page => editor.Game.EffectPage;

    private EffectStage Stage => Page.Stage;

    private Timeline Timeline => Page.Timeline;

    private string Text => hand.Document.History.Current;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [MemberData(nameof(Folders))]
    public void TheBarsShowWhatReallyPlays(string folder)
    {
        foreach (ShelfEffect effect in editor.Game.Library.Effects.Where(effect => FindFolder(effect.Name) == folder && effect.File.Parts is not null))
        {
            CompareBarsWithPlayer(effect.Name);
        }
    }

    private void CompareBarsWithPlayer(string name)
    {
        const float MostSeconds = 15f;
        const float SecondsToGoOut = 0.3f;
        Open(name);

        if (!Stage.HasMoments)
        {
            return;
        }

        PartTimes times = Timeline.Times!;
        IReadOnlyList<EffectPart> parts = hand.File.Parts!;
        float tolerance = 3f * StepSeconds * MathF.Max(1f, (hand.File.Speed ?? 1f) * 2f);
        HashSet<string> begun = [];
        float last = 0f;

        for (float seconds = 0f; seconds < MathF.Min(times.Length + 1f, MostSeconds); seconds += StepSeconds)
        {
            Stage.GoTo(seconds, times);

            if (Stage.PlayingNow is not PlayingSlot slot)
            {
                break;
            }

            last = times.FindShown(slot.Seconds, slot.EndedAt);

            for (int index = 0; index < parts.Count; index++)
            {
                if (!slot.Progress[index].HasBegun || !begun.Add(parts[index].Id) || EffectTimes.IsBurstTarget(parts, parts[index].Id))
                {
                    continue;
                }

                PartTime row = times.Rows.First(row => row.Id == parts[index].Id);
                Assert.True(
                    last >= row.Begin - tolerance && last <= FindLatestBegin(times, parts, row) + tolerance,
                    $"{name}: {row.Id} began at {last}, and its bar at {row.Begin} to {row.LatestBegin}.");
            }
        }

        Assert.True(begun.Count > 0 || parts.All(part => EffectTimes.IsBurstTarget(parts, part.Id)), $"{name}: nothing began.");

        if (Stage.PlayingNow is null)
        {
            float latest = times.Rows.Max(row => row.End);
            Assert.True(last <= latest + SecondsToGoOut + tolerance || times.Rows.Any(row => row.LatestBegin > row.Begin), $"{name}: it ended at {last}, and the bars at {latest}.");
        }
    }

    [Fact]
    public void DraggingABarMovesItsBeginningAsOneChange()
    {
        Open(BlastName, "smoke");
        string before = Text;

        Drag("smoke", TimelineGrip.Bar, 1.5f);

        Assert.Equal(1.8f, FindPart("smoke").Start!.Value.From, 0.05f);
        Assert.Null(editor.Game.Library.FindMistake(BlastName, Text));
        UndoAndRedo(before);
    }

    [Fact]
    public void DraggingTheEndOfTheSteadyTimeChangesHowLongNewThingsCome()
    {
        Open(BlastName, "smoke");
        string before = Text;
        Amount life = Smoke.Life;

        Drag("smoke", TimelineGrip.Steady, 1f);

        Assert.Equal(1.5f, Smoke.Seconds!.Value, 0.05f);
        Assert.Equal(life, Smoke.Life);
        UndoAndRedo(before);
    }

    [Fact]
    public void DraggingTheEndChangesHowLongEachThingIsThere()
    {
        Open(BlastName, "smoke");
        string before = Text;

        Drag("smoke", TimelineGrip.End, -2.2f);

        // Both numbers of the range change by the same part.
        Assert.Equal(2.2f, Smoke.Life.To, 0.05f);
        Assert.Equal(1.3f, Smoke.Life.From, 0.05f);
        Assert.Equal(0.5f, Smoke.Seconds);
        UndoAndRedo(before);
    }

    [Fact]
    public void ABarNeverBeginsBeforeTheEffect()
    {
        Open(BlastName, "smoke");

        Drag("smoke", TimelineGrip.Bar, -1f);

        Assert.Equal(0f, FindPart("smoke").Start?.From ?? 0f);
        Assert.Null(editor.Game.Library.FindMistake(BlastName, Text));
    }

    [Fact]
    public void ABarCatchesWhereAnotherPartEnds()
    {
        Open(BlastName, "smoke");
        float end = FindRow("light").End;

        Drag("smoke", TimelineGrip.Bar, end - FindRow("smoke").Begin + 0.03f);

        Assert.Equal(end, FindRow("smoke").Begin, 0.002f);
    }

    [Fact]
    public void WhatWaitsMovesAlongAndNothingElseChanges()
    {
        Open(BlastName, "smoke");
        hand.Document.History.Change("test", PartEdits.SetValue(Text, "embers", "startWith", "\"smoke\""));
        hand.Play("wait 3 steps");
        float distance = FindRow("embers").Begin - FindRow("smoke").Begin;
        Amount? start = FindPart("embers").Start;

        Drag("smoke", TimelineGrip.Bar, 1f);

        Assert.Equal(distance, FindRow("embers").Begin - FindRow("smoke").Begin, 0.001f);
        Assert.Equal(start, FindPart("embers").Start);
    }

    [Fact]
    public void AClickChoosesAPartAndChangesNothing()
    {
        Open(BlastName, "smoke");
        string before = Text;

        hand.ClickAt(FindPlace("embers", TimelineGrip.Bar));

        Assert.Equal("embers", hand.Document.ChosenPart);
        Assert.Same(before, Text);
    }

    [Fact]
    public void AChosenPartIsScrolledIntoSight()
    {
        Open(BlastName, "smoke");
        Assert.True(IsInSight("smoke"));

        hand.Document.ChosenPart = "light";
        hand.Play("wait 3 steps");

        Assert.True(IsInSight("light"));
    }

    [Fact]
    public void TheKeyboardChoosesMovesAndStretches()
    {
        Open(BlastName, "light");
        FocusBars();
        hand.Play("press key down\nwait 1 step");
        Assert.Equal(Timeline.Times!.Rows[1].Id, hand.Document.ChosenPart);
        hand.Document.ChosenPart = "smoke";
        hand.Play("wait 40 steps");
        string before = Text;

        hand.Play("press key right\npress key right\npress key left\nwait 40 steps");

        Assert.Equal(0.35f, FindPart("smoke").Start!.Value.From, 0.001f);
        UndoAndRedo(before);
        FocusBars();
        hand.Document.ChosenPart = "smoke";
        hand.Play("wait 2 steps\npress key pageUp\npress key pageUp\nwait 40 steps\npress key pageDown\nwait 40 steps");
        Assert.Equal(0.55f, Smoke.Seconds!.Value, 0.001f);
    }

    [Fact]
    public void AnotherStyleGetsTimesOfItsOwn()
    {
        Open(BlastName, "smoke");
        hand.Choose("Style", (int)ArtStyleName.PixelArt);
        Amount? before = FindPart("smoke").Start;

        Drag("smoke", TimelineGrip.Bar, 1f);

        Assert.Equal(before, FindPart("smoke").Start);
        Assert.Equal(1.3f, hand.File.Styles!["pixelArt"]["smoke.start"].From, 0.06f);
        Assert.Null(editor.Game.Library.FindMistake(BlastName, Text));
    }

    [Fact]
    public void AControlThatStretchesTheTimeIsReckonedIn()
    {
        const float Share = 0.5f;
        TimeValue value = new(EffectNumber.List(Text2(), ArtStyleName.Realistic).First(number => number.Place == "smoke.life"), new Amount(1.3f, 2.2f));

        string changed = value.Stretch(Text2(), ArtStyleName.Realistic, 3.3f);

        // The file says twice as much as what plays.
        Assert.Equal(3.3f / Share, ((PuffsPart)EffectDocument.Read(changed).Parts!.First(part => part.Id == "smoke")).Life.To, 0.01f);

        string Text2()
        {
            return editor.Game.Library.Find(BlastName) is ShelfEffect effect ? new EffectDocument(effect).History.Current : "";
        }
    }

    [Theory]
    [InlineData(BlastName, 1.2f)]
    [InlineData(CampfireName, 2f)]
    [InlineData(CampfireName, 4f)]
    public void MovingThroughTheTimeShowsWhatPlayingShows(string name, float seconds)
    {
        Open(name);
        PartTimes times = Timeline.Times!;
        Stage.GoTo(0f, times);
        Stage.GoTo(seconds, times);
        (int things, float now) = (Stage.ThingCount, Stage.OwnSeconds!.Value);

        // Later, and then back.
        Stage.GoTo(seconds + 0.5f, times);
        Stage.GoTo(seconds, times);

        Assert.True(things > 0);
        Assert.Equal((things, now), (Stage.ThingCount, Stage.OwnSeconds!.Value));
        Assert.Equal(seconds, now, 2.5f * StepSeconds);
    }

    [Fact]
    public void DraggingAlongTheNumbersStopsTheEffectThere()
    {
        Open(BlastName);
        string before = Text;
        float height = hand.Find("time line").Y;

        MoveHeld(new Vector2(Timeline.Scale.FindPlace(0.5f), height), new Vector2(Timeline.Scale.FindPlace(1.5f), height));
        Assert.Equal(1.5f, Stage.OwnSeconds!.Value, 0.05f);
        hand.Play("wait 30 steps");
        Assert.Equal(1.5f, Stage.OwnSeconds!.Value, 0.05f);

        // The keyboard steers what was just used.
        hand.Play("press key left\npress key left\nwait 1 step");
        Assert.Equal(1.4f, Stage.OwnSeconds!.Value, 0.05f);
        hand.Play("press key home\nwait 1 step");
        Assert.Equal(0f, Stage.OwnSeconds!.Value, 0.05f);
        hand.Play("press key end\nwait 1 step");
        Assert.Null(Stage.OwnSeconds);
        Assert.Same(before, Text);
    }

    [Fact]
    public void AnEndlessEffectWaitsAtTheLineUntilSomebodyEndsIt()
    {
        Open(CampfireName);
        float end = Timeline.Times!.GameEnd!.Value;
        hand.Play("wait 260 steps");
        Assert.True(Stage.OwnSeconds > end);
        Assert.Equal(end, Timeline.Times.FindShown(Stage.OwnSeconds!.Value, Stage.EndedAt));

        hand.Click("End it");

        Assert.NotNull(Stage.EndedAt);
        Assert.True(Timeline.Times.FindShown(Stage.OwnSeconds!.Value, Stage.EndedAt) > end);
        hand.Play("wait 60 steps");
        Assert.True(Stage.ThingCount < 40);
    }

    [Fact]
    public void LightningBeginsWhenTheWeatherWantsSoTheTimeIsSwitchedOff()
    {
        Open("effects/weather-and-sky/downpour-2d.json");
        ScreenArea view = Timeline.View;

        hand.ClickAt(new Vector2(Timeline.Scale.FindPlace(0.2f), view.Top + 12f));

        Assert.False(Stage.HasMoments);
        Assert.Contains("\"isPaused\": false", editor.GetState().ToJson());
    }

    [Fact]
    public void AnEffectThatEndsByItselfHasNoLineForTheGame()
    {
        Open(BlastName);

        Assert.Null(Timeline.Times!.GameEnd);
        Assert.False(hand.CanSee("End it"));
    }

    [Theory]
    [InlineData(BlastName)]
    [InlineData(CampfireName)]
    public void ATimelineThatNobodyTouchesMakesNoGarbage(string name)
    {
        Open(name);
        ToolScreen screen = editor.Game.Screen;
        InputState input = FindStillInput();
        EffectDocument document = hand.Document;
        long stepNumber = 100_000;

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 60; step++)
            {
                screen.Begin(new StepTime(stepNumber++, 60), input);
                ScreenArea area = screen.BeginArea("timeline", AreaSide.Bottom, 150f, options: AreaOptions.NoPadding);
                Timeline.Show(screen, input, document, ArtStyleName.Realistic, Stage, area, "smoke");
                screen.EndArea();
                screen.End();
                Stage.Step(speed: 1f);
            }
        });
        Assert.False(document.History.CanUndo);
    }

    [Fact]
    public void AnEffectIsBuiltFromThreePartsOnlyWithTheTimeline()
    {
        hand.MakeEffect("Three things", beginning: 1);
        hand.AddPart("Sparks");
        hand.AddPart("Ring");
        hand.AddPart("Smoke");
        hand.Play("wait 40 steps");
        string[] ids = [.. hand.File.Parts!.Select(part => part.Id)];

        for (int index = 1; index < ids.Length; index++)
        {
            Drag(ids[index], TimelineGrip.Bar, FindRow(ids[index - 1]).End - FindRow(ids[index]).Begin);
        }

        Assert.Equal(ids, Timeline.Times!.Rows.Select(row => row.Id));
        Assert.Equal(FindRow(ids[0]).End, FindRow(ids[1]).Begin, 0.01f);
        Assert.Equal(FindRow(ids[1]).End, FindRow(ids[2]).Begin, 0.01f);
        Assert.Contains("\"mistake\": \"\"", editor.GetState().ToJson());
    }

    private static string FindFolder(string name)
    {
        return name[..name.LastIndexOf('/')];
    }

    private PuffsPart Smoke => (PuffsPart)FindPart("smoke");

    private static float FindLatestBegin(PartTimes times, IReadOnlyList<EffectPart> parts, PartTime row)
    {
        // What waits for something that begins by chance begins by chance as well.
        EffectPart part = parts.First(part => part.Id == row.Id);
        string? awaited = part.StartWith ?? part.StartAfter;
        PartTime? source = times.Rows.FirstOrDefault(other => other.Id == awaited);
        return row.LatestBegin + (source is null ? 0f : FindLatestBegin(times, parts, source) - source.Begin);
    }

    /// <summary>Gives the input of somebody who does nothing.</summary>
    private static InputState FindStillInput()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));
        using HeadlessGame<InputKeeper> keeper = HeadlessGame.Start(_ => new InputKeeper(), data: data);
        keeper.Play("wait 1 step");
        return keeper.Game.Last!;
    }

    private EffectPart FindPart(string id)
    {
        return hand.File.Parts!.First(part => part.Id == id);
    }

    private PartTime FindRow(string id)
    {
        return Timeline.Times!.Rows.First(row => row.Id == id);
    }

    private void Open(string name, string? part = null)
    {
        editor.Game.Open(editor.Game.Library.Find(name)!);
        Page.Controls.GoTo(EditingWay.Parts);
        hand.Document.ChosenPart = part;
        hand.Play("wait 3 steps");
    }

    private void UndoAndRedo(string before)
    {
        string after = Text;
        Assert.NotEqual(before, after);
        hand.Play("press key z with control\nwait 2 steps");
        Assert.Equal(before, Text);
        hand.Play("press key y with control\nwait 2 steps");
        Assert.Equal(after, Text);
    }

    private void FocusBars()
    {
        string first = Timeline.Times!.Rows[0].Id;
        hand.Document.ChosenPart = first;
        hand.Play("wait 3 steps");
        hand.ClickAt(FindPlace(first, TimelineGrip.Bar));
    }

    private float FindLine(string id)
    {
        ScreenArea bars = Timeline.Bars;
        IReadOnlyList<PartTime> rows = Timeline.Times!.Rows;
        return bars.Top + ((rows.ToList().IndexOf(FindRow(id)) + 0.5f) * bars.Height / rows.Count);
    }

    private bool IsInSight(string id)
    {
        float line = FindLine(id);
        return line > hand.Find("time line").Y && line < Timeline.View.Bottom;
    }

    private Vector2 FindPlace(string id, TimelineGrip grip)
    {
        const float SideOfShortBars = 2f;
        PartTime row = FindRow(id);
        float x = grip switch
        {
            TimelineGrip.Bar => Timeline.Scale.FindPlace(row.Begin) + SideOfShortBars,
            TimelineGrip.Steady => Timeline.Scale.FindPlace(row.SteadyEnd),
            _ => Timeline.Scale.FindPlace(row.End),
        };
        return new Vector2(x, FindLine(id));
    }

    private void Drag(string id, TimelineGrip grip, float seconds)
    {
        hand.Document.ChosenPart = id;
        hand.Play("wait 3 steps");
        Vector2 from = FindPlace(id, grip);
        float width = Timeline.Scale.FindPlace(seconds) - Timeline.Scale.FindPlace(0f);
        MoveHeld(from, from + new Vector2(width, 0f));
    }

    private void MoveHeld(Vector2 from, Vector2 to)
    {
        const int Steps = 8;
        hand.Play($"{MoveMouse(from)}\nwait 2 steps\nhold press for 2 steps");

        for (int step = 1; step <= Steps; step++)
        {
            hand.Play($"{MoveMouse(Vector2.Lerp(from, to, (float)step / Steps))}\nhold press for 1 step");
        }

        hand.Play("wait 2 steps");
    }

    private static string MoveMouse(Vector2 place)
    {
        return string.Create(CultureInfo.InvariantCulture, $"move mouse to {place.X:0.#} {place.Y:0.#}");
    }

    /// <summary>A program with the actions of the editor that only keeps what somebody does.</summary>
    private sealed class InputKeeper : Game
    {
        public InputState? Last { get; private set; }

        protected override void Update(StepTime time, InputState input)
        {
            Last = input;
        }

        protected override void Draw(Frame frame)
        {
        }
    }
}
