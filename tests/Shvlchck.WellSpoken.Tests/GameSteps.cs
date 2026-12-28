// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Reading;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Plays the real game with its real data, without a window, in steps that a reader would take.</summary>
internal static class GameSteps
{
    /// <summary>Starts the game of a player who has seen the screen of the first start.</summary>
    public static HeadlessGame<WellSpokenGame> Start(
        PlayerFiles? playerFiles = null, bool canTakeScreenshots = false, GameData? data = null, bool isExported = false)
    {
        PlayerFiles files = playerFiles ?? PlayerFiles.InMemory();
        SafePlayerFiles safeFiles = new(files, TextWriter.Null);

        if (safeFiles.Read(PreferencesFile.FileName, PreferencesFile.Format) is null && safeFiles.Problem == PlayerFileProblem.None)
        {
            safeFiles.Write(PreferencesFile.FileName, PreferencesFile.AtFirst, PreferencesFile.Format);
        }

        return HeadlessGame.Start(
            start => new WellSpokenGame(start),
            playerFiles: files,
            canTakeScreenshots: canTakeScreenshots,
            data: data,
            isExported: isExported);
    }

    /// <summary>Starts the game and begins a new story. With a saved one, the first line of the menu goes on with it.</summary>
    public static HeadlessGame<WellSpokenGame> StartReading(PlayerFiles? playerFiles = null)
    {
        HeadlessGame<WellSpokenGame> game = Start(playerFiles);
        game.Play("press menu-select");
        return game;
    }

    public static SceneReader GetReader(this HeadlessGame<WellSpokenGame> game)
    {
        return game.Game.Reader ?? throw new InvalidOperationException("Nothing is read now.");
    }

    /// <summary>What the player could say about where they are.</summary>
    public static string GetPlace(this HeadlessGame<WellSpokenGame> game)
    {
        SceneReader reader = game.GetReader();
        return $"{reader.Progress.Conversation.Place} {reader.Progress.Stage.Describe()}";
    }

    /// <summary>Presses the button until the next line begins, which also opens jars, and until the choices show when it has some.</summary>
    /// <param name="game">The game.</param>
    /// <param name="answer">Which choice to take when there are some, from 0.</param>
    public static void ReadLine(this HeadlessGame<WellSpokenGame> game, int answer = 0)
    {
        SceneReader reader = game.GetReader();
        object? place = reader.Progress.Conversation.Place;

        for (int press = 0; press < 8 && Equals(place, reader.Progress.Conversation.Place); press++)
        {
            if (reader.Box.Choices.Count > 0)
            {
                game.Play("wait 20 steps");

                for (int down = reader.Box.SelectedChoice; down < answer; down++)
                {
                    game.Play("press choice-down");
                }
            }

            game.Play("press go-on");
        }
    }

    public static void ReadUntil(this HeadlessGame<WellSpokenGame> game, Func<SceneReader, bool> isThere, int answer = 0)
    {
        for (int line = 0; line < 1000 && !isThere(game.GetReader()); line++)
        {
            game.ReadLine(answer);
        }

        Assert.True(isThere(game.GetReader()));
    }

    public static void ReadToTheEnd(this HeadlessGame<WellSpokenGame> game, int answer = 0)
    {
        game.ReadUntil(reader => reader.Progress.Ending is not null, answer);
    }
}
