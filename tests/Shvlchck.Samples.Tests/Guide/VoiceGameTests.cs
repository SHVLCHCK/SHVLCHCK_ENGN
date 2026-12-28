// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;
using Shvlchck.Voices;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example with a voice, without a window and with the voices of games/prototypes/Voices.</summary>
public sealed class VoiceGameTests : IDisposable
{
    private readonly GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "games/prototypes/Voices/src/data"));

    public void Dispose()
    {
        data.Dispose();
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
        using GameData example = GameData.OpenFolder(
            Path.Combine(SavedSchema.FindRepository(), "tests/Shvlchck.Samples.Tests/Guide/voice-game"));

        Assert.Equal("K L AA1 Z", example.Read("words.json", PronunciationsFile.Format).Pronunciations["claws"]);
    }

    private HeadlessGame<VoiceGame> Start()
    {
        return HeadlessGame.Start(start => new VoiceGame(start), data: data);
    }

    private static string GetText(HeadlessGame<VoiceGame> game)
    {
        return game.GetState().ToJson().Split("\"text\": \"")[1].Split('"')[0];
    }
}
