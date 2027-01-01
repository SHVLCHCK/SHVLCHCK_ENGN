// 270101_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

public sealed class SurroundingsTests
{
    private const string Night = "effects/light-and-moods/mill-battle.json";
    private const string Evening = "effects/weather-and-sky/hazy-evening.json";
    private const string Metal = "effects/light-and-moods/glowing-metal.json";
    private const string Eyes = "effects/light-and-moods/eyes-in-the-dark.json";
    private const string MovingFocus = "effects/screen-and-scene-changes/focus-that-moves.json";
    private const string Hit = "effects/hits/heavy-hit.json";

    private readonly GameData library = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

    [Fact]
    public void AMoodChangesTheLightAndTheCorners()
    {
        WorldEffects effects = new();

        EffectMood.Load(library, Night).Apply(effects);

        Assert.Equal(ReadColor("#5068b4"), effects.LightColor);
        Assert.Equal(0.35f, effects.DarkCorners, 4);
    }

    [Fact]
    public void AShareOfNothingLeavesThePictureAsItIs()
    {
        WorldEffects effects = new();

        EffectMood.Load(library, Night).Apply(effects, share: 0f);

        Assert.Equal(Color.White, effects.LightColor);
        Assert.Equal(ColorMood.None, effects.Mood);
        Assert.Equal(0f, effects.DarkCorners);
    }

    [Fact]
    public void ASkyHasItsHazeAndItsSun()
    {
        EffectSky sky = EffectSky.Load(library, Evening);

        Assert.Equal(ReadColor("#5a6f9e"), sky.Sky.TopColor);
        Assert.Equal(0.95f, sky.Haze.MostHaze, 4);
        Assert.Equal(22f, sky.Haze.HalfDistance);
        Assert.Equal(0.85f, sky.Light.Strength, 4);
        Assert.True(sky.Light.Direction.Y < 0f, "The sun shines down.");
    }

    [Fact]
    public void AFileOfAnotherFamilySaysWhatItIs()
    {
        Assert.Contains("heavy-hit.json", Assert.Throws<ShvlchckException>(() => EffectMood.Load(library, Hit)).Message);
        Assert.Contains("heavy-hit.json", Assert.Throws<ShvlchckException>(() => EffectSky.Load(library, Hit)).Message);
        Assert.Contains("heavy-hit.json", Assert.Throws<ShvlchckException>(() => EffectBrightLight.Load(library, Hit)).Message);
        Assert.Contains("glowing-metal.json", Assert.Throws<ShvlchckException>(() => EffectBlur.Load(library, Metal)).Message);
        Assert.Contains("mill-battle.json", Assert.Throws<ShvlchckException>(() => Effect.Load(library, Night)).Message);
    }

    [Fact]
    public void ABrightLightHasTheValuesOfItsFileAndTheUsualOnesForTheRest()
    {
        BrightLight light = EffectBrightLight.Load(library, Metal).BrightLight;

        Assert.Equal(7f, light.WhiteFrom);
        Assert.Equal(0.2f, light.GlareStrength, 4);
        Assert.Equal(new BrightLight().SunDegrees, light.SunDegrees);
        Assert.Null(light.Eyes);
    }

    [Fact]
    public void ABrightLightWithEyesGetsUsedToTheDark()
    {
        EffectBrightLight light = EffectBrightLight.Load(library, Eyes);

        Assert.Equal(0.7f, light.BrightLight.Eyes!.Strength, 4);
        Assert.Equal(3.5f, light.BrightLight.Eyes.SecondsToDark);
        light.Step();
    }

    [Fact]
    public void AFocusMovesSoftlyAndArrives()
    {
        EffectBlur blur = EffectBlur.Load(library, MovingFocus);
        Assert.Equal(3.4f, blur.Distance);

        blur.FocusOn(blur.MovesTo!.Value);
        blur.Step(0.16f);
        Assert.InRange(blur.Distance, 3.5f, 5f);
        blur.Step(0.64f);
        Assert.Equal((3.4f + 40f) / 2f, blur.Distance, 0.01f);
        blur.Step(5f);
        Assert.Equal(40f, blur.Distance);
    }

    [Fact]
    public void AFocusCanTurnBackOnItsWay()
    {
        EffectBlur blur = EffectBlur.Load(library, MovingFocus);
        blur.FocusOn(40f);
        blur.Step(0.8f);
        float reached = blur.Distance;

        blur.FocusOn(blur.SharpUntil);
        Assert.Equal(reached, blur.Distance);
        blur.Step(0.4f);
        Assert.InRange(blur.Distance, blur.SharpUntil, reached);

        blur.FocusAtOnce(12f);
        blur.Step(1f);
        Assert.Equal(12f, blur.Distance);
    }

    [Fact]
    public void AFlashFadesUntilNothingIsLeft()
    {
        ViewFlash flash = new();
        flash.Begin(new EffectWish(EffectWishKind.Flash) { Strength = 0.8f, Seconds = 0.5f, Color = Color.White });
        Assert.Equal(0.8f, flash.GetColor(1f).Alpha, 4);

        flash.Step(0.25f);
        Assert.Equal(0.2f, flash.GetColor(1f).Alpha, 4);
        Assert.True(flash.IsFlashing);

        flash.Step(0.25f);
        Assert.Equal(0f, flash.GetColor(1f).Alpha, 4);
        Assert.False(flash.IsFlashing);
    }

    [Fact]
    public void AWeakerFlashDoesNotReplaceAStrongerOne()
    {
        ViewFlash flash = new();
        flash.Begin(new EffectWish(EffectWishKind.Flash) { Strength = 0.8f, Seconds = 0.5f, Color = Color.White });
        flash.Begin(new EffectWish(EffectWishKind.Flash) { Strength = 0.3f, Seconds = 5f, Color = Color.Black });

        Assert.Equal(Color.White with { Alpha = 0.8f }, flash.GetColor(1f));
        Assert.Throws<ArgumentException>(() => flash.Begin(new EffectWish(EffectWishKind.Shake)));
    }

    private static Color ReadColor(string text)
    {
        return System.Text.Json.JsonSerializer.Deserialize<Color>($"\"{text}\"");
    }
}
