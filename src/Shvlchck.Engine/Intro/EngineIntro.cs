// 261230_code
// 261230_documentation
using System.Reflection;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Platform;
using Shvlchck.Videos;

namespace Shvlchck.Engine.Intro;

/// <summary>The engine's intro video, which some games show when they start.</summary>
/// <remarks>Whatever goes wrong in here, the game starts anyway. The console then says in one line what it was.</remarks>
/// <param name="source">The video.</param>
/// <param name="readSettings">Reads what the player chose.</param>
/// <param name="note">What keeps a crash from happening twice, or null while a game is being made.</param>
/// <param name="messages">Where to say why the intro was left out or ended early.</param>
internal sealed class EngineIntro(IntroSource source, Func<IntroSettings> readSettings, IntroNote? note, TextWriter messages)
{
    /// <summary>The game can begin again in the same window when a player changed a file with a mistake. The intro does not.</summary>
    private bool hasPlayed;

    /// <summary>Gives the intro that an exported game has inside.</summary>
    /// <param name="program">The game's program.</param>
    /// <param name="game">The game's own <c>game.json</c>.</param>
    /// <param name="files">The player's files.</param>
    /// <param name="data">The game's data.</param>
    public static EngineIntro ForExportedGame(Assembly program, GameFile game, PlayerFiles files, GameData data)
    {
        return new EngineIntro(
            IntroSource.InExportedGame(program), () => IntroSettings.Read(files, data), new IntroNote(files, game.Version), Console.Error);
    }

    /// <summary>Gives the intro for somebody who makes a game and wants to see it.</summary>
    /// <exception cref="WrongArgumentsException">The game has no intro.</exception>
    public static EngineIntro ForDevelopment(Assembly program, GameFile game, PlayerFiles files, GameData data)
    {
        EngineIntroLength length = game.EngineIntro ?? throw new WrongArgumentsException(
            $"{GameArguments.IntroOption} shows the engine's intro, but this game has none. Put \"engineIntro\": \"full\" or "
                + $"\"engineIntro\": \"short\" into its {GameFile.FileName}.");
        return new EngineIntro(
            IntroSource.InEngineFolder(program, length), () => IntroSettings.Read(files, data), note: null, Console.Error);
    }

    /// <summary>Shows the intro, unless it was shown already. When this returns, the game can start, or the player closed the window.</summary>
    /// <param name="window">The window of the game.</param>
    /// <param name="renderer">Draws into the window.</param>
    public void PlayOnce(PlatformWindow window, WindowRenderer renderer)
    {
        PlayOnce(() => Play(window, renderer));

        // The press that skipped it was not meant for the game.
        window.Input.IgnoreWhatIsHeld();
    }

    /// <summary>The same with another way to show it, which a test gives.</summary>
    internal void PlayOnce(Func<IntroEnd> play)
    {
        if (hasPlayed)
        {
            return;
        }

        hasPlayed = true;

        try
        {
            if (note?.WasLeft == true)
            {
                messages.WriteLine(
                    "The engine's intro was left out, because the game did not get to its end the last time. It comes back with the next version of the game.");
            }
            else if (DescribeEarlyEnd(PlayWithNote(play)) is string reason)
            {
                messages.WriteLine($"The engine's intro was left out. {reason}");
            }
        }
        catch (Exception exception)
        {
            // Nobody gets a game for its intro, so nothing that goes wrong here may keep them from playing.
            messages.WriteLine($"The engine's intro was left out. {exception.Message.ReplaceLineEndings(" ")}");
        }
    }

    private IntroEnd PlayWithNote(Func<IntroEnd> play)
    {
        // Without the note, a crash could come back at every start. So when it cannot be written, there is no intro.
        note?.Write();

        try
        {
            return play();
        }
        finally
        {
            note?.Remove();
        }
    }

    private IntroEnd Play(PlatformWindow window, WindowRenderer renderer)
    {
        IntroSettings settings = readSettings();

        if (settings.IsFullScreen)
        {
            window.IsFullScreen = true;
        }

        using VideoStream video = new(source.Name, source.Read());
        using VideoPainter painter = renderer.CreateVideoPainter(video.PictureSize);
        using IntroSpeakers speakers = new(video, settings);
        IntroScreen screen = new(window, renderer, painter, speakers.Mixer, settings.IsSilentInBackground);
        IntroEnd end = new IntroPlayback(video, screen, speakers, TimeProvider.System).Run();

        // Loading the game can take a while, and a picture that stands still would look as if something was broken.
        painter.Clear();
        renderer.Present(painter);
        return end;
    }

    /// <summary>Says what went wrong, or gives null when nothing did.</summary>
    private static string? DescribeEarlyEnd(IntroEnd end)
    {
        return end switch
        {
            IntroEnd.NoPicture => $"Its first picture did not come within {IntroPlayback.LongestStart:0} seconds.",
            IntroEnd.TooSlow => $"This computer is too slow for it, so its pictures were more than {IntroPlayback.LongestDelay:0} seconds late.",
            IntroEnd.TooLong => "It took much longer than it should.",
            _ => null,
        };
    }
}
