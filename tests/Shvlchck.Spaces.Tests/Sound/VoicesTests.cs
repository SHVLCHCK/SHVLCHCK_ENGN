// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Hearing.Voices;
using Shvlchck.Voices;

namespace Shvlchck.Spaces.Tests.Hearing;

/// <summary>Who speaks, how, and when the words appear.</summary>
public sealed class VoicesTests : IDisposable
{
    private readonly HeadlessGame<SpacesGame> game = SpaceGames.Start("sound/voices");

    private VoicesSpace Space => game.Get<VoicesSpace>();

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void TheWordsAppearOneAfterAnother()
    {
        game.Play("press use\nwait 20 steps");
        Assert.True(Space.IsSpeaking);
        Assert.Contains(game.PlayedSounds, sound => sound.IsVoice);
        string begun = Space.Words;
        game.PlayUntil("wait 5 steps", () => !Space.IsSpeaking);

        Assert.StartsWith(begun, Space.Words, StringComparison.Ordinal);
        Assert.Equal("Hello! I am a block, and I can speak.", Space.Words);
        Assert.NotEqual(begun, Space.Words);
    }

    [Fact]
    public void AnotherBlockEndsTheLine()
    {
        game.Play("press use\nwait 20 steps\npress move-right\nwait 1 step");
        Assert.Equal(1, Space.Chosen);
        Assert.False(Space.IsSpeaking);
        Assert.Equal("", Space.Words);
    }

    [Fact]
    public void TheFeelingAndTheModeAreChosen()
    {
        Assert.Equal("no feeling", Space.FeelingName);
        game.Play("press move-up\npress change\nwait 1 step");
        Assert.NotEqual("no feeling", Space.FeelingName);
        Assert.NotEqual(VoiceMode.WordsAndMurmurs, Space.Mode);
        game.Play("press move-down\npress change\npress change\nwait 1 step");
        Assert.Equal("no feeling", Space.FeelingName);
        Assert.Equal(VoiceMode.WordsAndMurmurs, Space.Mode);
    }

    [Fact]
    public void AMenuEndsTheVoice()
    {
        game.Play("press use\nwait 20 steps\npress pause\nwait 1 step\npress pause\nwait 1 step");
        Assert.False(Space.IsSpeaking);
    }
}
