// 261227_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>
/// The echo of a place, such as a hall, a well or a jar. Give it to <see cref="SoundMixer.PlayEffect(Sound, float, float, float, SoundEcho?)"/>,
/// <see cref="SoundMixer.PlayLoop"/> or <see cref="SoundMixer.PlayVoice"/>, and only that sound echoes.
/// </summary>
/// <remarks>
/// Make one for each place while the game loads, and use it for every sound there. The echo goes on for a moment after the last
/// sound.<br/>
/// Use it with one mixer only.
/// </remarks>
public sealed class SoundEcho
{
    private const float MetersPerSecond = 343f;

    /// <summary>What <see cref="EchoSettings"/> allows in a file. Settings that are made in code are checked with these.</summary>
    private const float SmallestSize = 0.2f;
    private const float LargestSize = 50f;
    private const float ShortestSeconds = 0.05f;
    private const float LongestSeconds = 10f;

    /// <summary>How fast the echo gets silent before the size of the place changes, for each sample. A sudden change would click.</summary>
    private const float FadeChange = 100f / SoundMixer.SamplesPerSecond;

    /// <summary>The most that a very short echo of a large place, of which little arrives, is made louder.</summary>
    private const float MostRaised = 2f;

    /// <summary>Below this nobody hears anything, so the echo is over.</summary>
    private const float Silence = 0.00001f;

    /// <summary>
    /// How much longer each way through the place is than its size. No two are multiples of each other, so that the echoes do not
    /// come at the same moments and ring like a bell.
    /// </summary>
    private static readonly float[] WayLengths = [1f, 1.17f, 1.31f, 1.49f, 1.63f, 1.83f, 1.97f, 2.21f];

    private readonly EchoWay[] ways =
        [.. WayLengths.Select(length => new EchoWay((int)(LargestSize * length / MetersPerSecond * SoundMixer.SamplesPerSecond) + 1))];

    private readonly float[] input = new float[SoundMixer.LongestPart / SoundMixer.ChannelCount];

    /// <summary>What the game wants. The sound device reads it on its own thread, and the record itself never changes.</summary>
    private volatile EchoSettings settings;

    /// <summary>What is heard at the moment.</summary>
    private EchoSettings usedSettings;
    private float strength;
    private float fade = 1f;
    private float evenLoudness;
    private int silentSamples;

    /// <summary>Whether a sound still plays in the place, even if it is silent at the moment.</summary>
    private bool isInUse;

    /// <summary>Makes the echo of a place.</summary>
    /// <param name="settings">What the place is like.</param>
    /// <exception cref="ArgumentNullException">Thrown when there are no settings.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside the limits that a data file has.
    /// </exception>
    public SoundEcho(EchoSettings settings)
    {
        ThrowIfWrong(settings);
        this.settings = settings;
        usedSettings = settings;
        strength = settings.Strength;
        Apply(settings);
    }

    /// <summary>Gets or sets what the place is like. It can change while the echo is heard.</summary>
    /// <exception cref="ArgumentNullException">Thrown when it is set to nothing.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside the limits that a data file has.
    /// </exception>
    public EchoSettings Settings
    {
        get => settings;

        set
        {
            ThrowIfWrong(value);
            settings = value;
        }
    }

    /// <summary>Takes a part of a sound that echoes. Several sounds can echo at once.</summary>
    /// <param name="samples">Left and right samples in turns, at most <see cref="SoundMixer.LongestPart"/> of them.</param>
    internal void Hear(ReadOnlySpan<float> samples)
    {
        isInUse = true;

        for (int index = 0; index < samples.Length; index += SoundMixer.ChannelCount)
        {
            input[index / SoundMixer.ChannelCount] += (samples[index] + samples[index + 1]) * 0.5f;
        }
    }

    /// <summary>Adds the echo of what was heard.</summary>
    /// <param name="output">Left and right samples in turns, as many as in <see cref="Hear"/>.</param>
    /// <returns>False when the echo is over.</returns>
    internal bool AddTo(Span<float> output)
    {
        EchoSettings wanted = settings;

        for (int index = 0; index < output.Length; index += SoundMixer.ChannelCount)
        {
            FollowSettings(wanted);
            (float left, float right) = Step(input[index / SoundMixer.ChannelCount]);
            float loudness = strength * fade * evenLoudness;
            output[index] += left * loudness;
            output[index + 1] += right * loudness;
        }

        input.AsSpan().Clear();
        bool isHeard = isInUse || silentSamples <= ways[^1].Length;
        isInUse = false;
        return isHeard;
    }

    /// <summary>Forgets everything, so that nothing old is heard when the echo is used again.</summary>
    internal void Clear()
    {
        foreach (EchoWay way in ways)
        {
            way.Clear();
        }

        silentSamples = 0;
    }

    /// <summary>
    /// Sends one sample on all ways. What arrives goes back on every way, mixed so that together it neither grows nor shrinks. Only
    /// the ways themselves make it quieter.
    /// </summary>
    private (float Left, float Right) Step(float sample)
    {
        Span<float> arrived = stackalloc float[ways.Length];
        float sum = 0f;
        float left = 0f;
        float right = 0f;
        float loudest = MathF.Abs(sample);

        for (int index = 0; index < ways.Length; index++)
        {
            arrived[index] = ways[index].Arrive();
            sum += arrived[index];
            loudest = MathF.Max(loudest, MathF.Abs(arrived[index]));

            // Two of the four on each side are turned around, so that the two sides differ and the echo has no hum.
            float turned = index % 4 < 2 ? arrived[index] : -arrived[index];

            if (index % 2 == 0)
            {
                left += turned;
            }
            else
            {
                right += turned;
            }
        }

        float share = sum * 2f / ways.Length;

        for (int index = 0; index < ways.Length; index++)
        {
            ways[index].Send(sample + arrived[index] - share);
        }

        silentSamples = loudest < Silence ? silentSamples + 1 : 0;
        return (left, right);
    }

    private void FollowSettings(EchoSettings wanted)
    {
        strength = Voice.MoveToward(strength, wanted.Strength);

        if (wanted == usedSettings)
        {
            fade = MathF.Min(1f, fade + FadeChange);
            return;
        }

        if (wanted.Size == usedSettings.Size)
        {
            Apply(wanted);
            return;
        }

        fade = MathF.Max(0f, fade - FadeChange);

        if (fade == 0f)
        {
            Clear();
            Apply(wanted);
        }
    }

    private void Apply(EchoSettings newSettings)
    {
        usedSettings = newSettings;
        float loudnessSum = 0f;

        for (int index = 0; index < ways.Length; index++)
        {
            float seconds = newSettings.Size * WayLengths[index] / MetersPerSecond;

            // After the wanted time, a thousandth is left.
            float left = MathF.Pow(0.001f, seconds / newSettings.Seconds);
            ways[index].Change((int)(seconds * SoundMixer.SamplesPerSecond), left);
            loudnessSum += left * left;
        }

        // An echo that goes on for long adds up, so each part of it has to be quieter to be as loud as the sound in the end. Each side
        // hears four ways, which together are twice as loud as one.
        float share = loudnessSum / ways.Length;
        evenLoudness = MathF.Min(MostRaised, MathF.Sqrt((1f - share) / share) / 2f);
    }

    private static void ThrowIfWrong(EchoSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        SoundMixer.ThrowIfOutside(settings.Size, SmallestSize, LargestSize, nameof(EchoSettings.Size));
        SoundMixer.ThrowIfOutside(settings.Strength, 0f, 1f, nameof(EchoSettings.Strength));
        SoundMixer.ThrowIfOutside(settings.Seconds, ShortestSeconds, LongestSeconds, nameof(EchoSettings.Seconds));
    }
}
