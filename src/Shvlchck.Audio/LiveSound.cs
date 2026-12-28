// 261227_code
// 261227_documentation
namespace Shvlchck.Audio;

/// <summary>
/// A sound that is made while it plays, instead of being read from a WAV file. <see cref="SoundMixer.PlayVoice"/> plays it once.
/// </summary>
/// <remarks>The engine's own libraries make such sounds. <c>Shvlchck.Voices</c> speaks lines of text with it.</remarks>
public abstract class LiveSound
{
    /// <param name="name">What tests and error messages call it.</param>
    internal LiveSound(string name)
    {
        Name = name;
    }

    /// <summary>Gets what it is called, such as the name of the person who speaks.</summary>
    public string Name { get; internal set; }

    /// <summary>How many samples it has for one second.</summary>
    internal abstract int SamplesPerSecond { get; }

    /// <summary>Makes the next samples.</summary>
    /// <remarks>
    /// The mixer calls this while it holds its lock, on the thread of the sound device, so it may neither make garbage nor wait
    /// for anything.
    /// </remarks>
    /// <param name="samples">Gets the samples, from -1 to 1. There is one channel.</param>
    /// <returns>How many there are. Fewer than asked for means that the sound is over.</returns>
    internal abstract int Read(Span<float> samples);
}
