// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Hearing.Music;

namespace Shvlchck.Spaces.Tests.Hearing;

/// <summary>What the music of the real map does. Nobody has to listen.</summary>
public sealed class MusicTests : IDisposable
{
    private readonly HeadlessGame<SpacesGame> game = SpaceGames.Start("sound/music");

    private MusicSpace Space => game.Get<MusicSpace>();

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void TheMoodFollowsWhatHappens()
    {
        game.Play("wait 1 step");
        Assert.Equal("calm", Space.Music.Mood);
        Assert.Contains("a calm walk", Space.TopText);
        Assert.Contains(game.PlayedSounds, sound => sound.IsMusic);

        game.PlayUntil("hold move-left for 1 step", () => Space.Music.Mood == "fight");

        // Nobody follows the player into the home. The music waits a little before it calms down.
        game.PlayUntil("hold move-right for 1 step", () => Space.Player.Feet.X > 15.5f);
        game.PlayUntil("hold move-down for 1 step", () => Space.IsAtHome);
        game.PlayUntil("wait 1 step", () => Space.Music.Mood == "home");
    }

    [Fact]
    public void TheLargeBlockHasItsOwnMusic()
    {
        game.PlayUntil("hold move-right for 1 step", () => Space.Music.Mood == "boss");
        Assert.Contains("large", Space.TopText);
    }

    [Fact]
    public void AYellowBlockPlaysAShortTune()
    {
        Vector2 block = new(13.5f, 11f);
        game.PlayUntil("hold move-left for 1 step", () => MathF.Abs(Space.Player.Feet.X - block.X) < 0.1f);
        Assert.False(Space.Music.IsTunePlaying);
        game.PlayUntil("hold move-up for 1 step", () => Vector2.Distance(Space.Player.Feet, block) < 0.7f);
        Assert.True(Space.Music.IsTunePlaying);
    }

    [Fact]
    public void LeavingEndsTheMusic()
    {
        game.Play("wait 30 steps");
        string[] songs = [.. game.PlayedSounds.Where(sound => sound.IsMusic).Select(sound => sound.File)];
        Assert.NotEmpty(songs);

        game.Leave();
        Assert.All(game.PlayedSounds.Where(sound => songs.Contains(sound.File)), sound => Assert.NotNull(sound.StoppedStep));
    }
}
