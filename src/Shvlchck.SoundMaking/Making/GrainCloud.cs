// 261229_code
// 261229_documentation
using Shvlchck.Audio;

namespace Shvlchck.SoundMaking;

/// <summary>Many small sounds, such as drops, crackles and bubbles. Each one rings or rushes for a moment and dies away.</summary>
/// <param name="most">How many can be heard at once. More than that would not be heard one by one, so they are left out.</param>
internal sealed class GrainCloud(int most)
{
    /// <summary>A sound is over when it is a ten thousandth as loud as at its beginning. The usual measure of an echo is a thousandth.</summary>
    private const float EndOfEcho = 1.33f;

    private const float LogOfThousand = 6.9078f;
    private const float WhiteLoudness = 0.577f;
    private const float WhiteWidth = SoundGenerator.SamplesPerSecond / 2f;

    /// <summary>After so many samples, a tone that rises gets its next height.</summary>
    private const int SamplesPerHeight = 16;

    private readonly Grain[] grains = new Grain[most];
    private int count;

    /// <summary>Gets whether nothing is heard or waits any more.</summary>
    public bool IsEmpty => count == 0;

    public void Clear()
    {
        count = 0;
    }

    /// <summary>Adds a tone that dies away, such as a bubble or a thing that was hit.</summary>
    /// <param name="hertz">How high it is.</param>
    /// <param name="seconds">After how long it is a thousandth as loud.</param>
    /// <param name="loudness">How loud it begins.</param>
    /// <param name="pan">From -1 for left to 1 for right.</param>
    /// <param name="wait">After how many samples it begins.</param>
    /// <param name="rise">By which part of its height it rises in each second.</param>
    /// <param name="attackSeconds">How long it takes to be there, for a soft beginning.</param>
    public void AddRing(float hertz, float seconds, float loudness, float pan, int wait = 0, float rise = 0f, float attackSeconds = 0f)
    {
        if (count == grains.Length || hertz > SoundGenerator.SamplesPerSecond * 0.42f || loudness <= 0f)
        {
            return;
        }

        ref Grain grain = ref grains[count++];
        grain = default;
        grain.IsTone = true;
        grain.Cosine = 1f;
        grain.Turn = 2f * MathF.PI * hertz / SoundGenerator.SamplesPerSecond;
        grain.TurnChange = grain.Turn * rise * SamplesPerHeight / SoundGenerator.SamplesPerSecond;
        (grain.TurnSine, grain.TurnCosine) = MathF.SinCos(grain.Turn);
        Begin(ref grain, seconds, loudness, pan, wait, attackSeconds);
    }

    /// <summary>Adds a short rush, such as a crackle or the crumbs under a foot.</summary>
    /// <param name="hertz">The tones in its middle.</param>
    /// <param name="sharpness">How narrow it is around them, from about 0.5.</param>
    /// <param name="seconds">After how long it is a thousandth as loud.</param>
    /// <param name="loudness">How loud it begins.</param>
    /// <param name="pan">From -1 for left to 1 for right.</param>
    /// <param name="wait">After how many samples it begins.</param>
    /// <param name="attackSeconds">How long it takes to be there, for a soft beginning.</param>
    public void AddBurst(
        float hertz, float sharpness, float seconds, float loudness, float pan, int wait = 0, float attackSeconds = 0.0003f)
    {
        if (count == grains.Length || loudness <= 0f)
        {
            return;
        }

        ref Grain grain = ref grains[count++];
        grain = default;
        grain.Filter.Set(hertz, sharpness);
        float width = Math.Clamp(hertz / sharpness * (MathF.PI / 2f), 1f, WhiteWidth);
        Begin(ref grain, seconds, loudness * MathF.Sqrt(WhiteWidth / width) / WhiteLoudness, pan, wait, attackSeconds);
    }

    public void AddTo(Span<float> left, Span<float> right, ref Chance chance)
    {
        for (int index = count - 1; index >= 0; index--)
        {
            ref Grain grain = ref grains[index];

            if (grain.Wait >= left.Length)
            {
                grain.Wait -= left.Length;
                continue;
            }

            int start = grain.Wait;
            int length = Math.Min(left.Length - start, grain.SamplesLeft);
            grain.Wait = 0;

            if (grain.IsTone)
            {
                AddTone(ref grain, left.Slice(start, length), right.Slice(start, length));
            }
            else
            {
                AddRush(ref grain, left.Slice(start, length), right.Slice(start, length), ref chance);
            }

            grain.SamplesLeft -= length;

            if (grain.SamplesLeft == 0)
            {
                count--;
                grain = grains[count];
            }
        }
    }

    private static void Begin(ref Grain grain, float seconds, float loudness, float pan, int wait, float attackSeconds)
    {
        float samples = MathF.Max(seconds * SoundGenerator.SamplesPerSecond, 1f);
        float attack = attackSeconds * SoundGenerator.SamplesPerSecond;
        grain.Decay = MathF.Exp(-LogOfThousand / samples);
        grain.SamplesLeft = (int)((samples * EndOfEcho) + attack) + 1;
        grain.Attack = attack >= 1f ? 0f : 1f;
        grain.AttackChange = attack >= 1f ? 1f / attack : 0f;
        grain.Loudness = loudness;
        grain.Left = MathF.Min(1f, 1f - pan);
        grain.Right = MathF.Min(1f, 1f + pan);
        grain.Wait = Math.Max(wait, 0);
    }

    private static void AddTone(ref Grain grain, Span<float> left, Span<float> right)
    {
        Grain copy = grain;

        for (int index = 0; index < left.Length; index++)
        {
            if (copy.TurnChange != 0f && ++copy.SamplesAtHeight == SamplesPerHeight)
            {
                copy.SamplesAtHeight = 0;
                copy.Turn = Math.Clamp(copy.Turn + copy.TurnChange, 0.001f, 2.6f);
                (copy.TurnSine, copy.TurnCosine) = MathF.SinCos(copy.Turn);
            }

            float cosine = (copy.Cosine * copy.TurnCosine) - (copy.Sine * copy.TurnSine);
            copy.Sine = (copy.Cosine * copy.TurnSine) + (copy.Sine * copy.TurnCosine);
            copy.Cosine = cosine;
            float sample = copy.Sine * MoveLoudness(ref copy);
            left[index] += sample * copy.Left;
            right[index] += sample * copy.Right;
        }

        grain = copy;
    }

    private static void AddRush(ref Grain grain, Span<float> left, Span<float> right, ref Chance chance)
    {
        Grain copy = grain;

        for (int index = 0; index < left.Length; index++)
        {
            float sample = copy.Filter.TakeBand(chance.Signed()) * MoveLoudness(ref copy);
            left[index] += sample * copy.Left;
            right[index] += sample * copy.Right;
        }

        grain = copy;
    }

    private static float MoveLoudness(ref Grain grain)
    {
        if (grain.Attack < 1f)
        {
            grain.Attack = MathF.Min(1f, grain.Attack + grain.AttackChange);
            return grain.Loudness * grain.Attack;
        }

        grain.Loudness *= grain.Decay;
        return grain.Loudness;
    }

    private struct Grain
    {
        public bool IsTone;
        public int Wait;
        public int SamplesLeft;
        public float Loudness;
        public float Decay;
        public float Attack;
        public float AttackChange;
        public float Left;
        public float Right;
        public float Sine;
        public float Cosine;
        public float Turn;
        public float TurnChange;
        public float TurnSine;
        public float TurnCosine;
        public int SamplesAtHeight;
        public ToneFilter Filter;
    }
}
