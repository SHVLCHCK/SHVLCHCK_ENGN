// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Audio;

/// <summary>
/// What happens to one sound on its way to the listener: it gets quieter, duller and moves to a side, and its pitch changes when it
/// moves. There is one for each place of the mixer, used again and again.
/// </summary>
/// <remarks>
/// It works in blocks of about a millisecond. Everything glides from block to block, so nothing clicks, whatever the game does.
/// </remarks>
internal sealed class SoundWay
{
    /// <summary>The most pairs of samples in one block.</summary>
    public const int BlockLength = 64;

    /// <summary>The fastest that a sound plays because of movement, its pitch and the speed of the game together.</summary>
    public const float FastestRate = 6f;

    /// <summary>The most pairs of samples that one block needs from the sound itself.</summary>
    public const int MostPulled = (int)(BlockLength * FastestRate) + 1;

    /// <summary>A curve goes through four samples in a row, so these are kept from the block before.</summary>
    public const int KeptSamples = 4;

    private const float SlowestRate = 0.05f;

    /// <summary>How long it takes to follow most of a change.</summary>
    private const float GlideSeconds = 0.02f;
    private const float SpeedGlideSeconds = 0.08f;

    /// <summary>One ear always hears a little of what is on the other side, as in the open air.</summary>
    private const float MostPan = 0.9f;

    /// <summary>Closer than this, in meters, a sound moves to the middle, so that it does not jump from ear to ear when one walks through it.</summary>
    private const float HeadRoom = 0.5f;

    /// <summary>What is lost of a sound that comes around a corner, and through a closed door.</summary>
    private const float LoudnessAroundCorner = 0.5f;
    private const float LoudnessThroughDoor = 0.25f;

    /// <summary>How many octaves of the high tones are lost at the end of the reach, around a corner, and through a closed door.</summary>
    private const float OctavesOfDistance = 3.3f;
    private const float OctavesOfCorner = 3f;
    private const float OctavesOfDoor = 5f;

    private readonly float[] keptLeft = new float[KeptSamples];
    private readonly float[] keptRight = new float[KeptSamples];
    private SoundPlace place;
    private FollowedDistance distance;
    private FilterSide left;
    private FilterSide right;
    private FilterShape wantedShape;

    /// <summary>The filter while it glides.</summary>
    private FilterShape shape;

    /// <summary>How far away it seems, from 0 for here to 1 for the end of its reach. After a jump it takes a moment to get there.</summary>
    private float farness;

    /// <summary>What the game and the doors want, and what is heard now.</summary>
    private Path wanted;
    private Path heard;
    private float volume;
    private float pitch;
    private float speed;

    /// <summary>What the last sample was multiplied with.</summary>
    private Loudness last;

    /// <summary>The place between two samples of the sound, from 0 to almost 1.</summary>
    private float betweenSamples;

    /// <summary>How long it still takes until a far sound is here.</summary>
    private float secondsUntilHere;
    private bool isNew;

    /// <summary>Gets the number of the sound, as the mixer counts them.</summary>
    public long Number { get; private set; }

    public Vector3 Position => place.Position;

    /// <summary>Gets ready for another sound.</summary>
    public void Start(long number, in SoundPlace newPlace, float newVolume)
    {
        Number = number;
        place = newPlace;
        volume = newVolume;
        pitch = 1f;
        wanted = default;
        distance = default;
        betweenSamples = 0f;
        secondsUntilHere = 0f;
        left = default;
        right = default;
        keptLeft.AsSpan().Clear();
        keptRight.AsSpan().Clear();
        isNew = true;
    }

    public void ChangePlace(in SoundPlace newPlace)
    {
        place = newPlace;
    }

    public void MoveTo(Vector3 position)
    {
        if (!place.IsEverywhere)
        {
            place = place.At(position);
        }
    }

    public void ChangeVolume(float newVolume)
    {
        volume = newVolume;
    }

    public void ChangePitch(float newPitch)
    {
        pitch = newPitch;
    }

    /// <summary>Adds the next part of the sound, as the listener hears it.</summary>
    /// <param name="voice">What plays the sound itself.</param>
    /// <param name="space">Where the listener is.</param>
    /// <param name="output">Left and right samples in turns.</param>
    public void AddTo(IMixedVoice voice, SoundSpace space, Span<float> output)
    {
        Aim(space);
        int pairs = output.Length / SoundMixer.ChannelCount;

        if (voice.IsStopping && secondsUntilHere > 0f)
        {
            PlayUnheard(voice, space, pairs);
            return;
        }

        int done = SkipUntilHere(pairs);

        while (done < pairs)
        {
            int count = Math.Min(pairs - done, BlockLength);
            float rate = MoveOn(count, space);
            Pull(voice, space, count, rate);
            AddBlock(space, output.Slice(done * SoundMixer.ChannelCount, count * SoundMixer.ChannelCount), done);
            done += count;
        }
    }

    /// <summary>Works out where the sound is now for the listener.</summary>
    private void Aim(SoundSpace space)
    {
        wantedShape = FilterShape.Create(place.Filter);

        if (place.IsEverywhere)
        {
            wanted = new Path(volume, Pan: 0f, OctavesLost: 0f);
        }
        else if (space.TryFindRoute(place, out SoundRoute route))
        {
            wanted = Describe(route, space);
            distance.GoTo(route.Length * space.MetersPerUnit);
        }
        else
        {
            // No door leads to the listener. The rest stays as it is while the sound gets silent.
            wanted = wanted with { Share = 0f };
        }

        if (isNew)
        {
            Settle(space);
        }
    }

    /// <summary>Begins with everything where it has to be, because there is nothing to glide from.</summary>
    private void Settle(SoundSpace space)
    {
        isNew = false;
        heard = wanted;
        shape = wantedShape;
        speed = space.Speed;
        secondsUntilHere = 0f;

        if (!place.IsEverywhere && space.TryFindRoute(place, out SoundRoute route))
        {
            distance = new FollowedDistance(route.Length * space.MetersPerUnit);
            secondsUntilHere = space.ArrivesLate ? distance.Meters / SoundSpace.MetersPerSecond : 0f;
        }

        farness = FindFarness(space);
        last = FindLoudness();
    }

    private Path Describe(in SoundRoute route, SoundSpace space)
    {
        const float LongDetour = 1.5f;
        float detour = route.Detour * space.MetersPerUnit;
        float corner = detour / (detour + LongDetour);
        float closed = 1f - route.Openness;
        Vector3 way = (route.ComesFrom - space.ListenerPosition) * space.MetersPerUnit;
        float pan = Vector3.Dot(way, space.ListenerRight) / (way.Length() + HeadRoom) * MostPan;
        return new Path(
            volume * float.Lerp(1f, LoudnessAroundCorner, corner) * float.Lerp(1f, LoudnessThroughDoor, closed),
            pan,
            (corner * OctavesOfCorner) + (closed * OctavesOfDoor));
    }

    /// <summary>
    /// Lets a sound that was stopped before it arrived come to its end. Nothing of it is heard, neither now nor as an echo.
    /// </summary>
    private void PlayUnheard(IMixedVoice voice, SoundSpace space, int pairs)
    {
        for (int done = 0; done < pairs; done += BlockLength)
        {
            int count = Math.Min(pairs - done, BlockLength);
            Span<float> samples = space.PulledSamples.AsSpan(0, count * SoundMixer.ChannelCount);
            samples.Clear();
            voice.AddTo(samples, space.GroupVolumes.AsSpan(0, count));
        }
    }

    /// <summary>Lets time go by while the sound is still on its way.</summary>
    /// <returns>How many pairs of samples stay silent.</returns>
    private int SkipUntilHere(int pairs)
    {
        if (secondsUntilHere <= 0f)
        {
            return 0;
        }

        int skipped = Math.Min(pairs, (int)MathF.Ceiling(secondsUntilHere * SoundMixer.SamplesPerSecond));
        secondsUntilHere -= (float)skipped / SoundMixer.SamplesPerSecond;

        if (secondsUntilHere < 0.5f / SoundMixer.SamplesPerSecond)
        {
            secondsUntilHere = 0f;
        }

        return skipped;
    }

    /// <summary>Lets everything glide on.</summary>
    /// <returns>How many samples of the sound go by for each one that is heard.</returns>
    private float MoveOn(int count, SoundSpace space)
    {
        float seconds = (float)count / SoundMixer.SamplesPerSecond;
        float share = FindGlide(seconds, GlideSeconds);
        heard = heard.GoTo(wanted, share);
        shape = shape.GoTo(wantedShape, share);
        speed += (space.Speed - speed) * FindGlide(seconds, SpeedGlideSeconds);
        float leaving = place.IsEverywhere ? 0f : distance.MoveOn(seconds);
        float movement = 1f - (leaving / SoundSpace.MetersPerSecond * space.PitchOfMovement);
        farness = float.Lerp(farness, FindFarness(space), share);
        SetTones();
        return Math.Clamp(movement * speed * pitch, SlowestRate, FastestRate);
    }

    private static float FindGlide(float seconds, float glideSeconds)
    {
        return 1f - MathF.Exp(-seconds / glideSeconds);
    }

    private void SetTones()
    {
        float octaves = shape.High + heard.OctavesLost + (farness * OctavesOfDistance);
        left.Set(shape, SoundFilter.HighestTone * MathF.Pow(2f, -octaves));

        if (place.IsEverywhere)
        {
            right.SetLike(left);
        }
    }

    /// <summary>Gives how far away it is, from 0 for here to 1 for the end of its reach.</summary>
    private float FindFarness(SoundSpace space)
    {
        return place.IsEverywhere ? 0f : MathF.Min(1f, distance.Meters / (place.Reach * space.MetersPerUnit));
    }

    /// <summary>
    /// Works out how loud it is on both sides and in the echo. Close by it is as loud as it was made. From there it gets quieter fast at
    /// first and then more slowly, and it is silent at the end of its reach.
    /// </summary>
    private Loudness FindLoudness()
    {
        float near = (1f - farness) / (1f + (4f * farness));
        float all = heard.Share * shape.Volume;
        float straight = all * near;

        // A room is full of its echo, so that it gets quieter more slowly than the sound itself.
        float echo = place.IsEverywhere ? 0f : all * MathF.Sqrt(near);
        return new Loudness(straight * MathF.Min(1f, 1f - heard.Pan), straight * MathF.Min(1f, 1f + heard.Pan), echo);
    }

    /// <summary>
    /// Takes the next samples from the sound, and reads between them. A sound that comes closer is read faster, just as if its waves were
    /// pushed together.
    /// </summary>
    private void Pull(IMixedVoice voice, SoundSpace space, int count, float rate)
    {
        float end = betweenSamples + (count * rate);
        int pulled = (int)end;
        Span<float> samples = space.PulledSamples.AsSpan(0, pulled * SoundMixer.ChannelCount);
        samples.Clear();
        voice.AddTo(samples, space.GroupVolumes.AsSpan(0, pulled));
        SplitSides(samples, space);
        Read(space.LeftSamples, keptLeft, space.LeftBlock, count, pulled, rate);

        if (place.IsEverywhere)
        {
            Read(space.RightSamples, keptRight, space.RightBlock, count, pulled, rate);
        }

        betweenSamples = end - pulled;
    }

    /// <summary>A sound that comes from one place has only one side.</summary>
    private void SplitSides(ReadOnlySpan<float> samples, SoundSpace space)
    {
        Span<float> newLeft = space.LeftSamples.AsSpan(KeptSamples);
        Span<float> newRight = space.RightSamples.AsSpan(KeptSamples);

        for (int index = 0; index < samples.Length; index += SoundMixer.ChannelCount)
        {
            int pair = index / SoundMixer.ChannelCount;

            if (place.IsEverywhere)
            {
                newLeft[pair] = samples[index];
                newRight[pair] = samples[index + 1];
            }
            else
            {
                newLeft[pair] = (samples[index] + samples[index + 1]) * 0.5f;
            }
        }
    }

    private void Read(float[] samples, float[] kept, float[] block, int count, int pulled, float rate)
    {
        kept.CopyTo(samples, 0);

        if (rate == 1f && betweenSamples == 0f)
        {
            samples.AsSpan(1, count).CopyTo(block);
        }
        else
        {
            for (int index = 0; index < count; index++)
            {
                float at = betweenSamples + (index * rate);
                int first = Math.Min((int)at, pulled);
                block[index] = ReadBetween(samples.AsSpan(first, KeptSamples), at - first);
            }
        }

        samples.AsSpan(pulled, KeptSamples).CopyTo(kept);
    }

    /// <summary>Reads a curve that goes through the second and the third of four samples.</summary>
    private static float ReadBetween(ReadOnlySpan<float> samples, float share)
    {
        float before = samples[0];
        float from = samples[1];
        float to = samples[2];
        float after = samples[3];
        float bend = before - (2.5f * from) + (2f * to) - (0.5f * after);
        float turn = (0.5f * (after - before)) + (1.5f * (from - to));
        return from + (share * ((0.5f * (to - before)) + (share * (bend + (share * turn)))));
    }

    private void AddBlock(SoundSpace space, Span<float> output, int firstPair)
    {
        int count = output.Length / SoundMixer.ChannelCount;
        Loudness next = FindLoudness();

        if (place.StepsBack)
        {
            next = next.Times(space.StepBackShares[firstPair + count - 1]);
        }

        Loudness change = next.Minus(last).Times(1f / count);
        Span<float> echo = space.FindEchoInput(firstPair, count);

        for (int index = 0; index < count; index++)
        {
            last = last.Plus(change);
            float leftSample = left.Take(space.LeftBlock[index]);
            float rightSample = place.IsEverywhere ? right.Take(space.RightBlock[index]) : leftSample;
            output[index * SoundMixer.ChannelCount] += leftSample * last.Left;
            output[(index * SoundMixer.ChannelCount) + 1] += rightSample * last.Right;

            if (!echo.IsEmpty)
            {
                echo[index] += leftSample * last.Echo;
            }
        }

        // Many small steps never end exactly where they should.
        last = next;
        left.Settle();
        right.Settle();
    }

    /// <summary>What doors and the side do to a sound.</summary>
    /// <param name="Share">How loud it is without the distance and the filter.</param>
    /// <param name="Pan">Where it is, from -1 for only left to 1 for only right.</param>
    /// <param name="OctavesLost">How many octaves of the high tones are lost.</param>
    private readonly record struct Path(float Share, float Pan, float OctavesLost)
    {
        public Path GoTo(in Path other, float part)
        {
            return new Path(float.Lerp(Share, other.Share, part), float.Lerp(Pan, other.Pan, part), float.Lerp(OctavesLost, other.OctavesLost, part));
        }
    }

    /// <summary>What the samples are multiplied with.</summary>
    private readonly record struct Loudness(float Left, float Right, float Echo)
    {
        public Loudness Plus(in Loudness other)
        {
            return new Loudness(Left + other.Left, Right + other.Right, Echo + other.Echo);
        }

        public Loudness Minus(in Loudness other)
        {
            return new Loudness(Left - other.Left, Right - other.Right, Echo - other.Echo);
        }

        public Loudness Times(float share)
        {
            return new Loudness(Left * share, Right * share, Echo * share);
        }
    }
}
