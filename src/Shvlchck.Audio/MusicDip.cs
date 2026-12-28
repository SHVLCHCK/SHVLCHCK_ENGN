// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Audio;

/// <summary>
/// How the music gets quieter while a voice speaks, for data files. Give it to <see cref="SoundMixer.PlayVoice"/>.
/// </summary>
public sealed record MusicDip
{
    /// <summary>Gets how loud the music is while the voice speaks, from 0 for silent to 1 for as loud as before.</summary>
    [DataValue("How loud the music is while somebody speaks, from 0 for silent to 1 for as loud as before.", Minimum = 0, Maximum = 1)]
    public required float Volume { get; init; }

    /// <summary>Gets how long the music takes to get quieter, in seconds.</summary>
    [DataValue("How long the music takes to get quieter, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsDown { get; init; }

    /// <summary>Gets how long the music stays quiet after the voice, in seconds, so that it does not rise between two lines.</summary>
    [DataValue(
        "How long the music stays quiet after the voice, in seconds. It then does not rise between two lines.", Minimum = 0, Maximum = 10)]
    public required float SecondsHeld { get; init; }

    /// <summary>Gets how long the music takes to come back, in seconds.</summary>
    [DataValue("How long the music takes to come back, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsUp { get; init; }
}
