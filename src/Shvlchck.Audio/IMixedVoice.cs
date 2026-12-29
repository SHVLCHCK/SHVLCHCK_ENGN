// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>One place in the mixer that can play a sound, whatever makes the samples.</summary>
internal interface IMixedVoice
{
    /// <summary>Gets whether it plays something.</summary>
    bool IsPlaying { get; }

    /// <summary>Gets whether it was told to stop. It still plays for a moment, to fade out.</summary>
    bool IsStopping { get; }

    /// <summary>Gets what happens to the sound on its way to the listener, or null for a sound without a place.</summary>
    SoundWay? Way { get; }

    /// <summary>Gets where the sound echoes, or null for a sound without an echo.</summary>
    SoundEcho? Echo { get; }

    /// <summary>Adds the next part of the sound to what the other voices play.</summary>
    /// <param name="output">Left and right samples in turns.</param>
    /// <param name="groupVolumes">The volume of the whole group, for each pair of samples.</param>
    void AddTo(Span<float> output, ReadOnlySpan<float> groupVolumes);
}
