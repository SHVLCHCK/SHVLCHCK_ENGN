// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Voices;
using Shvlchck.Tests.Shared;
using Shvlchck.Voices;

namespace Shvlchck.Samples.Tests;

/// <summary>Uses the program for listening to voices with its real data, without a window.</summary>
public sealed class VoicesTests
{
    [Fact]
    public void EverybodySaysAllTheirLines()
    {
        using HeadlessGame<VoicesGame> game = Start();

        foreach (Speaker speaker in ReadCast(game).Speakers)
        {
            game.Game.Desk.Choose(speaker);
            game.Game.Desk.SayAll();
            List<string> heard = [];
            game.Play("wait 3000 steps", () => heard.Add(game.Game.Desk.Text));

            Assert.True(speaker.Lines.Count >= 5, speaker.Name);
            Assert.Equal(speaker.Lines, heard.Distinct());
            Assert.False(game.Game.Desk.Speech.IsSpeaking);
        }
    }

    [Fact]
    public void TheWordsAndTheMouthFollowTheVoice()
    {
        using HeadlessGame<VoicesGame> game = Start();
        float widest = 0f;

        game.Play("press press-button\nwait 20 steps", () => widest = MathF.Max(widest, game.Game.Desk.Speech.MouthOpenness));
        SpeechPlayer speech = game.Game.Desk.Speech;
        Assert.True(speech.IsSpeaking);
        Assert.InRange(speech.CharactersBegun, 1, game.Game.Desk.Text.Length - 1);
        Assert.True(widest > 0.2f);

        game.Play("press stop\nwait 1 step");
        Assert.False(speech.IsSpeaking);
        Assert.Equal(game.Game.Desk.Text.Length, speech.CharactersBegun);
    }

    [Fact]
    public void TheKeysReachEveryButton()
    {
        using HeadlessGame<VoicesGame> game = Start();
        ButtonChooser buttons = game.Game.Buttons;
        HashSet<string> reached = [buttons.Chosen.Text];
        string column = string.Join('\n', Enumerable.Repeat("press choose-up", 20).Concat(Enumerable.Repeat("press choose-down", 20)));

        for (int move = 0; move < 4; move++)
        {
            game.Play(column, () => reached.Add(buttons.Chosen.Text));
            game.Play("press choose-right", () => reached.Add(buttons.Chosen.Text));
        }

        Assert.Empty(buttons.Buttons.Select(button => button.Text).Except(reached));
    }

    [Fact]
    public void EveryChangeIsHeardAtOnce()
    {
        using HeadlessGame<VoicesGame> game = Start();
        ListeningDesk desk = game.Game.Desk;
        desk.Choose(ReadCast(game).Speakers.First(speaker => speaker.Voice == "badger"));
        float seconds = desk.Speech.LineSeconds;
        Assert.Equal("den", desk.Echo);

        desk.ChangeSpeed(1);
        Assert.Equal(seconds / 1.1f, desk.Speech.LineSeconds, 0.05f);
        desk.ChangeSpeed(-100);
        Assert.Equal(0.5f, desk.Speed);
        desk.ChangeSpeed(5);
        Assert.Equal(1f, desk.Speed);

        desk.ChooseFeeling("sad");
        Assert.Equal(seconds / 0.8f, desk.Speech.LineSeconds, 0.05f);
        Assert.True(desk.Speech.IsSpeaking);
    }

    [Fact]
    public void ReadingTheFilesAgainKeepsTheChoices()
    {
        using HeadlessGame<VoicesGame> game = Start();
        ListeningDesk desk = game.Game.Desk;
        desk.Choose(ReadCast(game).Speakers[7]);
        desk.Say(2);
        desk.ChooseFeeling("proud");

        game.Play("press read-data-again\nwait 1 step");

        Assert.Null(game.Game.Mistake);
        Assert.Equal((2, "proud", "well digger"), (desk.Line, desk.FeelingName, desk.Speaker.Voice));
        Assert.True(desk.Speech.IsSpeaking);
    }

    [Fact]
    public void TheMusicCanBeTurnedOnAndOff()
    {
        using HeadlessGame<VoicesGame> game = Start();
        DeskButton music = game.Game.Buttons.Buttons.Single(button => button.Text == "Music");

        music.Press();
        Assert.True(music.IsOn());
        Assert.Contains(game.PlayedSounds, sound => sound.IsMusic);

        music.Press();
        Assert.False(music.IsOn());
    }

    /// <summary>When a record of the program changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (CastFile.Format.CreateSchema(), "games/Voices/src/schemas/cast.schema.json"),
            (ListeningFile.Format.CreateSchema(), "games/Voices/src/schemas/listening.schema.json"),
            (LookFile.Format.CreateSchema(), "games/Voices/src/schemas/look.schema.json"));
    }

    private static HeadlessGame<VoicesGame> Start()
    {
        return HeadlessGame.Start(start => new VoicesGame(start));
    }

    private static CastFile ReadCast(HeadlessGame<VoicesGame> game)
    {
        using GameData data = GameData.Open(game.Game.GetType().Assembly);
        return data.Read(CastFile.FileName, CastFile.Format);
    }
}
