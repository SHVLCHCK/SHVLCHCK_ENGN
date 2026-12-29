// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>
/// An effect that is made while it plays, in stereo, instead of being read from a WAV file. It ends by itself, or goes on until the
/// game stops it.
/// </summary>
/// <remarks>The engine's own libraries make such effects. <c>Shvlchck.SoundMaking</c> makes rain, thunder, steps and more with it.</remarks>
public abstract class LiveEffect
{
    /// <param name="name">What tests and error messages call it.</param>
    internal LiveEffect(string name)
    {
        Name = name;
    }

    /// <summary>Gets what it is called, such as the file that describes it.</summary>
    public string Name { get; internal set; }

    /// <summary>Gets whether it goes on until it is stopped. Such an effect never loses its place to another one.</summary>
    internal abstract bool GoesOn { get; }

    /// <summary>Makes the next samples, with as many for one second as the mixer has.</summary>
    /// <remarks>
    /// The mixer calls this while it holds its lock, on the thread of the sound device, so it may neither make garbage nor wait
    /// for anything.
    /// </remarks>
    /// <param name="samples">Gets left and right samples in turns, from -1 to 1. Its length is even.</param>
    /// <returns>How many there are, left and right together. Fewer than asked for means that the effect is over.</returns>
    internal abstract int Read(Span<float> samples);
}
