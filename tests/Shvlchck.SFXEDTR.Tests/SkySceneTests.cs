// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Skies in their places: their controls, their time and the camera below them.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class SkySceneTests : IDisposable
{
    private const string Folder = "effects/weather-and-sky/";

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1280, 720));

    /// <summary>Gets every recipe of the theme without those that <see cref="WeatherSceneTests"/> and <see cref="PondSceneTests"/> look at.</summary>
    public static TheoryData<string> Names => [.. Directory
        .EnumerateFiles(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data", Folder), "*.json")
        .Select(path => Path.GetFileNameWithoutExtension(path))
        .Except(WeatherSceneTests.Names)
        .Except(PondSceneTests.Recipes.Select(name => Path.GetFileName(name)))
        .Order(StringComparer.Ordinal)];

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private EffectDocument Document => editor.Game.EffectPage.Document!;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryControlIsSeenAtOnce(string name)
    {
        // After so long, the first shooting star is seen, and what goes faster has gone farther.
        const int Steps = 240;
        const int Seen = 300;
        const float PartWithoutWater = 0.6f;
        ShelfEffect sky = editor.Game.Library.Find($"{Folder}{name}.json")!;
        IReadOnlyList<EffectControl> controls = sky.File.Controls!;
        ControlPictures pictures = new(editor);
        pictures.Open(sky);
        Image asMade = pictures.TakeWith(null, 1f, Steps);
        Assert.Equal(0, CountChanges(asMade, pictures.TakeWith(null, 1f, Steps)));

        for (int index = 0; index < controls.Count; index++)
        {
            Image least = pictures.TakeWith(index, value: 0f, Steps);
            Image most = pictures.TakeWith(index, controls[index].Most ?? 2f, Steps);

            // The first and the last hour of a day look the same.
            int changes = Math.Max(CountChanges(least, most), Math.Max(CountChanges(least, asMade), CountChanges(most, asMade)));
            Assert.True(changes > Seen, $"The control '{controls[index].Name}' of {name} can hardly be seen. It changes {changes} pixels.");
        }

        int CountChanges(Image one, Image other)
        {
            return pictures.CountChanges(one, other, PartWithoutWater);
        }
    }

    [Fact]
    public void AWholeDayGoesByAndBeginsAgain()
    {
        Open("whole-day");
        Assert.True(Stage.CanPlay);
        Stage.Restart();
        Step(seconds: 30f);
        Assert.Equal(18f, Stage.SkyHour!.Value, 0.05f);

        Stage.Restart();
        Assert.Equal(6f, Stage.SkyHour!.Value, 0.05f);
    }

    [Fact]
    public void ASliderDoesNotPutTheDayBack()
    {
        Open("whole-day");
        Stage.Restart();
        Step(seconds: 40f);
        float before = Stage.SkyHour!.Value;

        int clouds = EffectDocument.Read(Document.History.Current).Controls!.ToList().FindIndex(control => control.Name == "Clouds");
        Document.History.Change("Clouds", EffectEdits.SetControl(Document.History.Current, clouds, 0.5f));
        editor.Play("wait 1 step");

        Assert.InRange(Stage.SkyHour!.Value, before, before + 0.1f);
    }

    [Fact]
    public void ASkyThatStandsStillCannotBePlayed()
    {
        Open("clear-day");

        Assert.True(Stage.HasSky);
        Assert.False(Stage.CanPlay);
        Assert.Null(Stage.SkyHour);
    }

    [Fact]
    public void DraggingTurnsTheCameraBelowASky()
    {
        Open("beams-through-trees");
        ScreenArea view = editor.Game.EffectPage.ViewArea;
        Assert.False(Stage.HasWater);
        Vector2 middle = view.Center;
        Vector2? before = FindMark();

        editor.Play(FormattableString.Invariant(
            $"move mouse to {middle.X:0} {middle.Y:0}\nwait 1 step\nhold press for 2 steps\nmove mouse to {middle.X + 160f:0} {middle.Y:0}\nhold press for 2 steps\nwait 2 steps"));

        Assert.True(Vector2.Distance(before!.Value, FindMark()!.Value) > 20f);

        Vector2? FindMark()
        {
            return Stage.AimSpaceCamera().WorldToScreen(new Vector3(0f, 0f, -10f), new ScreenSize((int)view.Width, (int)view.Height));
        }
    }

    [Fact]
    public void AboveTheLakeThereIsMoreOfAPaintedSkyThanOfTheWater()
    {
        Open("clear-noon");
        float ofSky = FindHorizon();
        editor.Game.Open(editor.Game.Library.Find("effects/water/mountain-lake.json")!);
        editor.Play("wait 2 steps");
        Stage.Restart();

        // Less is higher up in the picture.
        Assert.True(ofSky > FindHorizon() + 50f);

        float FindHorizon()
        {
            Vector3 farAway = new(0f, 0f, -5000f);
            return Stage.AimSpaceCamera().WorldToScreen(farAway, new ScreenSize(800, 600))!.Value.Y;
        }
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find($"{Folder}{name}.json")!);
        editor.Play("wait 2 steps");
    }

    private void Step(float seconds)
    {
        for (float gone = 0f; gone < seconds; gone += 1f / 60f)
        {
            Stage.Step(speed: 1f);
        }
    }
}
