// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Music;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The contents of <c>music.json</c>: the song, and how it follows what happens.</summary>
internal sealed record MusicFile
{
    public const string FileName = "music.json";

    public static DataFormat<MusicFile> Format { get; } = new(
        "music", version: 1, "The music of the game, and how it follows what happens.", RoadworksJson.Default.MusicFile);

    [DataValue("The song, which is a project file of the Soundtrack Editor.", FileExtension = ".song")]
    public required string Song { get; init; }

    [DataValue(
        "How loud the music is while driving, from 0 for silent to 1 for as loud as in the song. Keep it low enough to hear the "
            + "engines. The player's setting comes on top.",
        Minimum = 0,
        Maximum = 1)]
    public required float Volume { get; init; }

    [DataValue("How loud the music is on the title and the menus that lead from it.", Minimum = 0, Maximum = 1)]
    public required float MenuVolume { get; init; }

    [DataValue("How loud the music is while a drive is paused.", Minimum = 0, Maximum = 1)]
    public required float PauseVolume { get; init; }

    [DataValue("Which state of the song belongs to what. The names are those in the Soundtrack Editor.")]
    public required MusicStates States { get; init; }

    [DataValue("The short tunes that play over the song, each in place of a sound of sounds/sounds.json.")]
    public required MusicStingers Stingers { get; init; }
}

/// <summary>Which state of the song belongs to what.</summary>
internal sealed record MusicStates
{
    [DataValue("On the title and the menus that lead from it.")]
    public required string Menus { get; init; }

    [DataValue("In a race or a time trial.")]
    public required string Race { get; init; }

    [DataValue("In the last lap of a race, and after its finish.")]
    public required string LastLap { get; init; }
}

/// <summary>Which short tune plays for what. Without one, or without music, the sound of sounds/sounds.json plays.</summary>
internal sealed record MusicStingers
{
    [DataValue("The player finishes the best lap on this track. Leave it out for the sound.")]
    public SongStinger? BestLap { get; init; }

    [DataValue("The player wins a race. Leave it out for the sound.")]
    public SongStinger? Win { get; init; }

    [DataValue("The player is at the finish of a race, but not first. Leave it out for the sound.")]
    public SongStinger? Finish { get; init; }
}
