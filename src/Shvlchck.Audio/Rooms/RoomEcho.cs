// 270101_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>The echo of one room: eight ways from wall to wall, and at each end what arrives goes back on all of them.</summary>
/// <remarks>
/// <see cref="SoundEcho"/> is the older one, for single sounds in games that exist. It stays as it is.
/// </remarks>
internal sealed class RoomEcho
{
    private const int WayCount = 8;

    /// <summary>The most that a very short echo, of which little arrives, is made louder.</summary>
    private const float MostRaised = 2f;

    /// <summary>
    /// How long each way is compared to the room. Four go across and four along it. No two are multiples of each other, so that the room
    /// does not ring like a bell.
    /// </summary>
    private static readonly float[] WaysAcross = [0.67f, 0.89f, 1.13f, 1.43f];
    private static readonly float[] WaysAlong = [0.59f, 0.79f, 1.03f, 1.27f];

    /// <summary>How many samples each part of the rough walls holds back in a room of 10 meters.</summary>
    private static readonly int[] Roughness = [113, 337, 557];

    private readonly RoomWay[] ways =
        [.. Enumerable.Range(0, WayCount).Select(index => new RoomWay(CountSamples(FindWay(index, SoundRoomSettings.LargestSize, SoundRoomSettings.LongestLength)) + 1))];

    private readonly RoughWall[] walls = [.. Roughness.Select(_ => new RoughWall(Roughness[^1] * 2))];

    private float loudness;

    /// <summary>Gets how many samples the longest way has. After so much silence, the echo is over.</summary>
    public int LongestWay { get; private set; }

    /// <summary>Forgets the old room and becomes another one.</summary>
    public void Begin(SoundRoomSettings settings)
    {
        RoomAcoustics acoustics = RoomAcoustics.Create(settings);
        float powerLeft = 0f;
        LongestWay = 0;

        for (int index = 0; index < WayCount; index++)
        {
            float meters = FindWay(index, settings.Size, settings.Length ?? settings.Size);
            float seconds = meters / SoundSpace.MetersPerSecond;
            float left = FindShareLeft(seconds, acoustics.Seconds);
            ways[index].Begin(CountSamples(meters), left, FindShareLeft(seconds, acoustics.HighSeconds));
            powerLeft += left * left / WayCount;
            LongestWay = Math.Max(LongestWay, ways[index].Length);
        }

        float scale = Math.Clamp(settings.Size / 10f, 0.15f, 1.5f);

        for (int index = 0; index < walls.Length; index++)
        {
            walls[index].Begin((int)(Roughness[index] * scale));
        }

        // An echo that goes on for long adds up, so that each part of it has to be quieter. Each side hears half of the ways.
        loudness = settings.Strength * MathF.Min(MostRaised, MathF.Sqrt(2f * (1f - powerLeft) / powerLeft));
    }

    /// <summary>Sends one sample into the room.</summary>
    /// <returns>What comes back from the walls on both sides.</returns>
    public (float Left, float Right) Step(float sample)
    {
        const float InputShare = 0.35355339f;
        Span<float> arrived = stackalloc float[WayCount];
        float left = 0f;
        float right = 0f;

        foreach (RoughWall wall in walls)
        {
            sample = wall.Take(sample);
        }

        for (int index = 0; index < WayCount; index++)
        {
            arrived[index] = ways[index].Arrive();

            // Two of the four on each side are turned around, so that the two sides differ and the echo has no hum.
            float turned = index % 4 < 2 ? arrived[index] : -arrived[index];
            left += index % 2 == 0 ? turned : 0f;
            right += index % 2 == 0 ? 0f : turned;
        }

        Mix(arrived);

        for (int index = 0; index < WayCount; index++)
        {
            ways[index].Send(arrived[index] + (sample * InputShare));
        }

        return (left * loudness, right * loudness);
    }

    /// <summary>
    /// Lets each way get a part of every other one. All of it together stays exactly as loud, so only the ways themselves make the echo
    /// quieter, and it can never grow.
    /// </summary>
    private static void Mix(Span<float> samples)
    {
        const float KeepsLoudness = 0.35355339f;

        for (int distance = 1; distance < WayCount; distance *= 2)
        {
            for (int index = 0; index < WayCount; index++)
            {
                if ((index & distance) == 0)
                {
                    float one = samples[index];
                    float other = samples[index + distance];
                    samples[index] = one + other;
                    samples[index + distance] = one - other;
                }
            }
        }

        for (int index = 0; index < WayCount; index++)
        {
            samples[index] *= KeepsLoudness;
        }
    }

    private static float FindWay(int index, float width, float length)
    {
        return index < WaysAcross.Length ? WaysAcross[index] * width : WaysAlong[index - WaysAcross.Length] * length;
    }

    private static float FindShareLeft(float seconds, float secondsToThousandth)
    {
        return MathF.Pow(0.001f, seconds / secondsToThousandth);
    }

    private static int CountSamples(float meters)
    {
        return (int)(meters / SoundSpace.MetersPerSecond * SoundMixer.SamplesPerSecond);
    }

    /// <summary>
    /// A wall that is not flat. It spreads a short sound over a few thousandths of a second, but keeps all tones as loud as they are.
    /// </summary>
    private sealed class RoughWall(int longestLength)
    {
        private const float Spread = 0.6f;
        private readonly float[] samples = new float[longestLength];
        private int length = 1;
        private int place;

        public void Begin(int newLength)
        {
            length = Math.Clamp(newLength, 1, samples.Length);
            samples.AsSpan().Clear();
            place = 0;
        }

        public float Take(float sample)
        {
            float old = samples[place];
            float kept = sample + (old * Spread);
            samples[place] = kept;
            place = place + 1 == length ? 0 : place + 1;
            return old - (kept * Spread);
        }
    }
}
