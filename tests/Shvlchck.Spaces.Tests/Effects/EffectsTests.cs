// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Effects;

namespace Shvlchck.Spaces.Tests.Effects;

/// <summary>The row of effects between the two blocks.</summary>
public sealed class EffectsTests : IDisposable
{
    private readonly HeadlessGame<SpacesGame> game = SpaceGames.Start("effects");

    private EffectsSpace Space => game.Get<EffectsSpace>();

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void TheKeysLeadThroughTheWholeRow()
    {
        GameData data = GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data"));
        EffectsFile file = data.Read(EffectsFile.FileName, EffectsFile.Format);

        for (int index = 0; index < file.Effects.Count; index++)
        {
            Assert.Equal(index, Space.Chosen);
            Assert.StartsWith(Effect.Load(data, file.Effects[index].File).Name, Space.TopText, StringComparison.Ordinal);
            game.Play("wait 5 steps");
            Assert.Equal(1, Space.PlayingCount);
            game.Play("press move-right");
        }

        Assert.Equal(0, Space.Chosen);
        game.Play("press move-left");
        Assert.Equal(file.Effects.Count - 1, Space.Chosen);
    }

    [Fact]
    public void ABlastIsHeardAndComesAgain()
    {
        game.Play("press move-right\npress move-right\nwait 10 steps");
        game.AssertPlayed("sounds/placeholder_big-blast.wav");
        int heard = game.PlayedSounds.Count;

        game.PlayUntil("wait 5 steps", () => Space.PlayingCount == 0);
        game.PlayUntil("wait 1 step", () => Space.PlayingCount == 1);
        game.Play("wait 10 steps");
        Assert.True(game.PlayedSounds.Count > heard);
    }

    [Fact]
    public void EffectsCanBeCalm()
    {
        game.Play("press change");
        Assert.True(Space.IsCalm);
        Assert.Contains("calm", Space.TopText);
        game.Play("press change");
        Assert.False(Space.IsCalm);
    }
}
