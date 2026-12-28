// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

public sealed class SurroundingsTests
{
    private const string Night = "effects/light-and-moods/mill-battle.json";
    private const string Evening = "effects/weather-and-sky/hazy-evening.json";
    private const string Hit = "effects/hits/heavy-hit.json";

    private readonly GameData library = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

    [Fact]
    public void AMoodChangesTheLightAndTheCorners()
    {
        WorldEffects effects = new();

        EffectMood.Read(library, Night).Apply(effects);

        Assert.Equal(ReadColor("#5068b4"), effects.LightColor);
        Assert.Equal(0.35f, effects.DarkCorners, 4);
    }

    [Fact]
    public void AShareOfNothingLeavesThePictureAsItIs()
    {
        WorldEffects effects = new();

        EffectMood.Read(library, Night).Apply(effects, share: 0f);

        Assert.Equal(Color.White, effects.LightColor);
        Assert.Equal(ColorMood.None, effects.Mood);
        Assert.Equal(0f, effects.DarkCorners);
    }

    [Fact]
    public void ASkyHasItsHazeAndItsSun()
    {
        EffectSky sky = EffectSky.Read(library, Evening);

        Assert.Equal(ReadColor("#5a6f9e"), sky.Sky.TopColor);
        Assert.Equal(0.95f, sky.Haze.MostHaze, 4);
        Assert.Equal(22f, sky.Haze.HalfDistance);
        Assert.Equal(0.85f, sky.Light.Strength, 4);
        Assert.True(sky.Light.Direction.Y < 0f, "The sun shines down.");
    }

    [Fact]
    public void AFileOfAnotherFamilySaysWhatItIs()
    {
        Assert.Contains("heavy-hit.json", Assert.Throws<ShvlchckException>(() => EffectMood.Read(library, Hit)).Message);
        Assert.Contains("heavy-hit.json", Assert.Throws<ShvlchckException>(() => EffectSky.Read(library, Hit)).Message);
        Assert.Contains("mill-battle.json", Assert.Throws<ShvlchckException>(() => Effect.Read(library, Night)).Message);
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
