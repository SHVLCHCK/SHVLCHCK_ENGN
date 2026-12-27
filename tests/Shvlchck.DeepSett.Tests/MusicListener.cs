// 261226_code
// 261226_documentation
using Shvlchck.Games.DeepSett;
using Shvlchck.Music;

namespace Shvlchck.DeepSett.Tests;

/// <summary>Writes down every song that begins, and every state and short tune that the songs are asked for.</summary>
internal sealed class MusicListener
{
    private readonly List<string> requests = [];
    private readonly List<string> songs = [];
    private readonly HashSet<(string Song, string State)> states = [];

    /// <summary>Gets the names of songs, states and tunes, in their order.</summary>
    public IReadOnlyList<string> Requests => requests;

    /// <summary>Gets only the songs, in their order.</summary>
    public IReadOnlyList<string> Songs => songs;

    /// <summary>Lists the songs that were asked for a state.</summary>
    public IEnumerable<string> SongsWithState(string state)
    {
        return states.Where(entry => entry.State == state).Select(entry => entry.Song);
    }

    /// <summary>Looks at what the last step asked for. Call it after every step.</summary>
    public void Listen(DeepSettGame game)
    {
        string song = game.Music.SongFile!;

        if (songs.Count == 0 || songs[^1] != song)
        {
            songs.Add(song);
            requests.Add(song);
        }

        if (game.Music.RequestedState is string state)
        {
            states.Add((song, state));
            requests.Add(state);
        }

        if (game.Music.RequestedStinger is SongStinger stinger)
        {
            requests.Add(stinger.ToString());
        }
    }
}
