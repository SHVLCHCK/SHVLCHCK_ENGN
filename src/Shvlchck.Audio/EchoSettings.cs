// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Audio;

/// <summary>What the place of an echo is like, for data files. <see cref="SoundEcho"/> uses it.</summary>
public sealed record EchoSettings
{
    /// <summary>Gets how large the place is, in meters. A jar has 0.3, a room 5 and a hall 30.</summary>
    [DataValue("How large the place is, in meters. A jar has 0.3, a room 5 and a hall 30.", Minimum = 0.2, Maximum = 50)]
    public required float Size { get; init; }

    /// <summary>Gets how loud the echo is, from 0 for none to 1 for about as loud as the sound.</summary>
    [DataValue("How loud the echo is, from 0 for none to 1 for about as loud as the sound.", Minimum = 0, Maximum = 1)]
    public required float Strength { get; init; }

    /// <summary>Gets how long the echo goes on after the sound, in seconds.</summary>
    [DataValue("How long the echo goes on after the sound, in seconds.", Minimum = 0.05, Maximum = 10)]
    public required float Seconds { get; init; }
}
