// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>Which places of the mixer a <see cref="PlayingSound"/> uses.</summary>
internal enum SoundGroup
{
    /// <summary>An effect from a WAV file that plays once.</summary>
    Effects,

    /// <summary>A voice that speaks.</summary>
    Voices,

    /// <summary>An effect that is made while it plays.</summary>
    LiveEffects,

    /// <summary>An effect from a WAV file that goes on until it is stopped, and has a place.</summary>
    Loops,
}
