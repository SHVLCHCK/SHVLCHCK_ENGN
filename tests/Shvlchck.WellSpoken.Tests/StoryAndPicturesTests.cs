// 261228_code
// 261228_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Games.WellSpoken.Drawing;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Reading;
using Shvlchck.Games.WellSpoken.Showing;
using Shvlchck.Games.WellSpoken.Telling;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests the people in the real story, from the words to the picture.</summary>
public sealed class StoryAndPicturesTests
{
    private const int StepsToCloseAMouth = 10;

    /// <summary>Reads the whole story, and looks at every mouth in every step.</summary>
    [Fact]
    public void MouthsMoveOnlyWhileTheirPersonSpeaks()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        Dictionary<string, int> silentSteps = [];
        Dictionary<string, HashSet<int>> mouths = [];

        for (int step = 0; step < 15_000 && game.Game.Reader!.Progress.Ending is null; step++)
        {
            game.Play(step % 12 == 0 ? "press go-on" : "wait 1 step");
            string? speaker = game.Game.Reader!.Speaker;

            foreach (ShownFigure figure in game.Game.Show.Figures)
            {
                silentSteps[figure.Name] = figure.Name == speaker ? 0 : silentSteps.GetValueOrDefault(figure.Name) + 1;

                if (figure.Person is PersonMovement person)
                {
                    int mouth = person.Pictures.GetStep(FigureValue.MouthOpen);
                    Assert.True(mouth == 0 || silentSteps[figure.Name] < StepsToCloseAMouth, $"{figure.Name} moves the mouth but says nothing.");
                    mouths.TryAdd(figure.Name, []);
                    mouths[figure.Name].Add(mouth);
                }
            }
        }

        Assert.NotNull(game.Game.Reader!.Progress.Ending);
        Assert.Equal(TestFiles.Game.Figures.Keys.Order(), mouths.Keys.Order());
        Assert.All(mouths, mouth => Assert.True(mouth.Value.Count >= 4, $"The mouth of {mouth.Key} has only {mouth.Value.Count} shapes."));
    }

    /// <summary>With other numbers for all movements, and with other faces, the same buttons tell the same story.</summary>
    [Fact]
    public void NothingAboutTheStoryDependsOnThePictures()
    {
        using TemporaryGameFolder folder = new();
        ChangeNumbers(Path.Combine(folder.Path, "movement.json"), number => number * 0.8);
        ChangeNumbers(Path.Combine(folder.Path, "faces.json"), number => number * 0.9);
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<WellSpokenGame> usual = GameSteps.StartReading();
        using HeadlessGame<WellSpokenGame> changed = HeadlessGame.Start(start => new WellSpokenGame(start), data: data);
        changed.Play("press menu-select");
        const string Buttons = "wait 4 steps\npress go-on";

        for (int press = 0; press < 1500 && usual.GetReader().Progress.Ending is null; press++)
        {
            usual.Play(Buttons);
            changed.Play(Buttons);
            Assert.Equal(usual.GetState().ToJson(), changed.GetState().ToJson());
        }

        Assert.NotNull(usual.GetReader().Progress.Ending);
    }

    [Fact]
    public void GoingBackShowsEverybodyInTheirPlaceAtOnce()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadUntil(reader => reader.Progress.Line?.Who == "grandmother");

        game.Play("press go-back");

        SceneReader reader = game.GetReader();
        Assert.NotEmpty(reader.Stage.People);
        Assert.Equal(reader.Stage.People.Select(person => person.Name).Order(), game.Game.Show.Figures.Select(figure => figure.Name).Order());
        Assert.All(game.Game.Show.Figures, figure => Assert.Equal(1f, figure.Presence.Value));
        Assert.Equal(1f, game.Game.Show.PlaceBrightness.Value);
    }

    [Fact]
    public void DrawingTheFullestStageMakesNoGarbage()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
            using HeadlessGame<PeopleStage> game = HeadlessGame.Start(start => new PeopleStage(start), canTakeScreenshots: true, data: data);

            game.TakeScreenshot();

            Assert.True(game.Game.WasChecked);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    /// <summary>Changes every number that is not the version of the file.</summary>
    private static void ChangeNumbers(string path, Func<double, double> change)
    {
        JsonObject root = JsonNode.Parse(File.ReadAllText(path))!.AsObject();

        foreach (JsonObject group in root.Select(pair => pair.Value).OfType<JsonObject>())
        {
            ChangeNumbers(group, change);
        }

        File.WriteAllText(path, root.ToJsonString());
    }

    private static void ChangeNumbers(JsonObject group, Func<double, double> change)
    {
        foreach ((string key, JsonNode? value) in group.ToArray())
        {
            if (value is JsonObject inner)
            {
                ChangeNumbers(inner, change);
            }
            else
            {
                group[key] = change(value!.GetValue<double>());
            }
        }
    }

    /// <summary>Shows five people and an open jar in the room with the most things and particles.</summary>
    private sealed class PeopleStage : Game
    {
        private readonly GameData data;
        private readonly StageShow show = new(TestFiles.Game, stepsPerSecond: 60);
        private StagePainter? painter;

        public PeopleStage(GameStart start)
        {
            data = start.Data;
            Stage stage = Stage.Empty.After(new StageDirection { ChangePlace = "room in the snow" }, TestFiles.Game.Cast);

            foreach (string name in new[] { "child", "heroine", "badger", "beekeeper", "baker", "well digger" })
            {
                stage = stage.After(new StageDirection { Enter = name }, TestFiles.Game.Cast);
            }

            stage = stage.After(new StageDirection { Open = "well digger" }, TestFiles.Game.Cast);
            show.Jump(stage, new Speech("badger", "proud", 0.7f));
        }

        public bool WasChecked { get; private set; }

        protected override void Load(GameDevices devices)
        {
            painter = new StagePainter(data, TestFiles.Game, new PlainShapes(devices.Graphics), devices.Graphics);
        }

        protected override void Update(StepTime time, InputState input)
        {
        }

        protected override void Draw(Frame frame)
        {
            // The lists of a frame grow while more and more is drawn on it. After some pictures they grow only now and then.
            for (int picture = 0; picture < 10; picture++)
            {
                painter!.Draw(frame, show, blend: 0.5f);
            }

            GarbageCheck.AssertMakesNone(() => painter!.Draw(frame, show, blend: 0.5f));
            WasChecked = true;
        }
    }
}
