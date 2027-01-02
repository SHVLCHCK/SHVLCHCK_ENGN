// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Voices;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example with a voice, without a window.</summary>
public sealed class VoiceGameTests : IDisposable
{
    private readonly GuideGameData folder = new("voice-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheWordsAppearWithTheVoice()
    {
        using HeadlessGame<VoiceGame> game = Start();

        game.Play("press press-button\nwait 40 steps");
        Assert.StartsWith("You", GetText(game));
        Assert.DoesNotContain("dug", GetText(game));
        Assert.Equal(["badger", "rumble"], game.PlayedSounds.Select(sound => sound.File));

        game.Play("wait 600 steps");
        Assert.Equal("You call it your well. My mother dug it.", GetText(game));
        Assert.Contains("\"isSpeaking\": false", game.GetState().ToJson());
    }

    [Fact]
    public void ASecondPressFinishesTheLine()
    {
        using HeadlessGame<VoiceGame> game = Start();

        game.Play("press press-button\nwait 40 steps\npress press-button\nwait 20 steps");

        Assert.Equal("You call it your well. My mother dug it.", GetText(game));
        Assert.Contains("\"isRumbling\": false", game.GetState().ToJson());
    }

    [Fact]
    public void TheListOfWordsIsRight()
    {
        Assert.Equal("K L AA1 Z", folder.Data.Read("words.json", PronunciationsFile.Format).Pronunciations["claws"]);
    }

    private HeadlessGame<VoiceGame> Start()
    {
        return HeadlessGame.Start(start => new VoiceGame(start), data: folder.Data);
    }

    private static string GetText(HeadlessGame<VoiceGame> game)
    {
        return game.GetState().ToJson().Split("\"text\": \"")[1].Split('"')[0];
    }
}
