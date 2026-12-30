// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The weathers of the library over the street, the lake and the meadow.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class WeatherSceneTests : IDisposable
{
    /// <summary>The recipes with a weather.</summary>
    internal static readonly string[] Names = ["drizzle", "downpour", "hail", "soft-snow", "blizzard", "falling-ash", "thunderstorm"];

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1280, 720));

    public static TheoryData<string> WeatherNames => [.. Names];

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private EffectDocument Document => editor.Game.EffectPage.Document!;

    private Weather Weather => Stage.Weather!.Weather;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [MemberData(nameof(WeatherNames))]
    public void EveryControlIsSeen(string name)
    {
        const int Seen = 700;

        // Just before this step, lightning strikes when its control is at its most. It is the only thing that the control changes.
        int steps = name == "thunderstorm" ? 422 : 60;
        ShelfEffect weather = Find(name);
        IReadOnlyList<EffectControl> controls = weather.File.Controls!;
        ControlPictures pictures = new(editor);
        pictures.Open(weather);

        for (int index = 0; index < controls.Count; index++)
        {
            int changes = pictures.CountChanges(
                pictures.TakeWith(index, value: 0f, steps), pictures.TakeWith(index, controls[index].Most ?? 2f, steps));
            Assert.True(changes > Seen, $"The control '{controls[index].Name}' of {name} can hardly be seen. It changes {changes} pixels.");
        }
    }

    [Fact]
    public void TheWorldBeginsDryAndGetsWetWhileItRains()
    {
        Open("downpour");
        Stage.Restart();
        Assert.Equal(0f, Weather.Wetness);

        Step(seconds: 5f);
        Assert.InRange(Weather.Wetness, 0.1f, 0.5f);
    }

    [Fact]
    public void ASliderChangesTheWorldAtOnceAndNothingJumps()
    {
        Open("downpour");
        Step(seconds: 2f);
        Wind before = Stage.Weather!.Wind!;

        ChangeControl(index: 0, value: 0f);
        Assert.Equal(0f, Weather.Wetness);
        ChangeControl(index: 0, value: 1f);
        Assert.Equal(1f, Weather.Wetness);
        Assert.Same(before, Weather.Wind);
    }

    [Fact]
    public void OverAMeadowTheWindOfTheGrassCarriesTheSnow()
    {
        Open("blizzard");

        Assert.Same(Stage.Meadow!.Wind, Weather.Wind);
        Assert.Equal(EffectDocument.Read(Document.History.Current).Wind!.Speed, Weather.Wind!.Speed);
    }

    [Theory]
    [InlineData(nameof(BackdropKind.Street))]
    [InlineData(nameof(BackdropKind.Lake))]
    [InlineData(nameof(BackdropKind.Meadow))]
    public void EveryPlaceHasAShelterOnlyForAWeather(string backdrop)
    {
        BackdropKind place = Enum.Parse<BackdropKind>(backdrop);
        ShelfEffect snow = Find("soft-snow");
        Assert.Contains(place, EffectStage.FindBackdrops(snow.File));

        Open("soft-snow");
        Stage.Show(snow.File, ArtStyle.Realistic, place, chance: 1);
        Step(seconds: 0.5f);

        Assert.NotEmpty(Stage.Space!.Shelter!);
        Assert.True(Stage.HasWeather);
    }

    [Fact]
    public void ThunderWithoutASoundIsLeftOut()
    {
        Open("thunderstorm");
        string storm = Document.History.Current;
        Document.History.Change("Thunder", storm.Replace("effects/sounds/thunder-over-the-hills.json", "sounds/not-there.wav"));
        editor.Play("wait 1 step");
        Stage.Restart();

        // The first strikes and their thunder come in this time.
        editor.Play("wait 720 steps");
        Assert.NotEqual(storm, Document.History.Current);
        Assert.DoesNotContain(editor.PlayedSounds, sound => !sound.IsLoop);
    }

    [Fact]
    public void AStormThatPlaysMakesNoGarbage()
    {
        Open("thunderstorm");
        Step(seconds: 20f);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Step(seconds: 10f);

        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private ShelfEffect Find(string name)
    {
        return editor.Game.Library.Find($"effects/weather-and-sky/{name}.json")!;
    }

    private void Open(string name)
    {
        editor.Game.Open(Find(name));
        editor.Play("wait 2 steps");
    }

    private void ChangeControl(int index, float value)
    {
        Document.History.Change("Control", EffectEdits.SetControl(Document.History.Current, index, value));
        editor.Play("wait 1 step");
    }

    private void Step(float seconds)
    {
        for (float gone = 0f; gone < seconds; gone += 1f / 60f)
        {
            Stage.Step(speed: 1f);
        }
    }
}
