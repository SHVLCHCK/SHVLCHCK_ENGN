// 261230_code
// 261230_documentation
namespace Shvlchck.Music.Following;

/// <summary>One song of a game, which keeps its place while the song of another place plays.</summary>
/// <param name="song">The song.</param>
/// <param name="firstState">The state in which it begins.</param>
internal sealed class PlayedSong(Song song, string firstState)
{
    public SongPlayer Player { get; } = new(song, firstState);

    /// <summary>The state that the song was asked for last.</summary>
    public string AskedState { get; private set; } = firstState;

    /// <summary>Whether the outro was asked for, so that the song is ending or has ended.</summary>
    public bool IsEnding { get; private set; }

    /// <summary>Asks the song for a state, unless that is the one it was asked for last.</summary>
    /// <returns>Whether it was asked.</returns>
    public bool AskFor(string state)
    {
        if (state == AskedState)
        {
            return false;
        }

        AskedState = state;
        Player.SetState(state);
        return true;
    }

    public void End()
    {
        IsEnding = true;
        Player.End();
    }

    public void BeginAgain()
    {
        IsEnding = false;
        Player.GoTo(SongSection.Intro);
    }
}
