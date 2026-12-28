// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Which place an effect is shown in first, and what the light of a place does.</summary>
public sealed class StageTests
{
    private static readonly GameData Library =
        GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

    [Theory]
    [InlineData("light-and-moods/sun-glare", nameof(BackdropKind.LowSun))]
    [InlineData("light-and-moods/glowing-metal", nameof(BackdropKind.Workshop))]
    [InlineData("light-and-moods/eyes-in-the-dark", nameof(BackdropKind.Workshop))]
    [InlineData("screen-and-scene-changes/close-up", nameof(BackdropKind.CloseUp))]
    [InlineData("screen-and-scene-changes/focus-that-moves", nameof(BackdropKind.CloseUp))]
    [InlineData("screen-and-scene-changes/toy-world", nameof(BackdropKind.ToyWorld))]
    [InlineData("fire-and-blasts/heat-haze", nameof(BackdropKind.Place))]
    [InlineData("fire-and-blasts/shock-wave", nameof(BackdropKind.Place))]
    [InlineData("light-and-moods/torch", nameof(BackdropKind.Dark))]
    public void AnEffectIsShownWhereItIsSeenBest(string name, string backdrop)
    {
        Assert.Equal(backdrop, FindBackdrops(name)[0].ToString());
    }

    [Fact]
    public void OnlyABlurIsShownOnTheFigureNearBy()
    {
        Assert.Contains(BackdropKind.CloseUp, FindBackdrops("screen-and-scene-changes/toy-world"));
        Assert.DoesNotContain(BackdropKind.CloseUp, FindBackdrops("fire-and-blasts/shock-wave"));
    }

    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(3.9f, 1f)]
    [InlineData(4.125f, 0.6f)]
    [InlineData(5f, 0.2f)]
    [InlineData(9.9f, 0.2f)]
    [InlineData(11f, 1f)]
    public void TheLightOfTheWorkshopGoesOutAndOnAgain(float moment, float light)
    {
        DarknessEntry darkness = new() { BrightSeconds = 4f, DarkSeconds = 6f, BrightLight = 1f, DarkLight = 0.2f };

        Assert.Equal(light, SpaceView.FindLight(darkness, moment), 0.001f);
    }

    private static IReadOnlyList<BackdropKind> FindBackdrops(string name)
    {
        return EffectStage.FindBackdrops(Library.Read($"effects/{name}.json", EffectFile.Format));
    }
}
