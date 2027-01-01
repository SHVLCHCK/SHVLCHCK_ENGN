// 270101_code
// 270101_documentation
// Only with the music.
using Shvlchck.Engine;
using Shvlchck.Games.Blank;

namespace Shvlchck.Blank.Tests;

public sealed class GameMusicTests
{
    [Fact]
    public void TheMusicBeginsOnTheTitleScreenAndGoesOnInTheGame()
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start();
        game.Play("wait 30 steps\npress menu-select\nwait 30 steps");

        PlayedSound music = Assert.Single(game.PlayedSounds, sound => sound.IsMusic);
        Assert.Null(music.StoppedStep);
    }
}
