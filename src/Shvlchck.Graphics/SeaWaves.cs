// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>The waves of a sea. They say how high the water is at each place and moment, and <see cref="Sea"/> draws the same.</summary>
/// <remarks>
/// Water in a wave goes around in circles, so crests are sharper than valleys. The numbers never change, and nothing here makes garbage.
/// </remarks>
public sealed class SeaWaves
{
    /// <summary>The most waves that a sea can have.</summary>
    public const int MostWaves = 16;

    /// <summary>The most steepness that all waves can have together. With 1, a crest could be an edge, and beyond that the water would go through itself.</summary>
    public const float MostSteepness = 0.95f;

    /// <summary>The highest that a wave can be, as a part of its length. Real waves break before that.</summary>
    public const float HighestForLength = 1f / 7f;

    private const float Gravity = 9.81f;

    /// <summary>How many waves <see cref="CreateWind"/> makes, and how steep they are together when somebody asks for the steepest.</summary>
    private const int WindWaves = 12;
    private const float SteepestWind = 0.82f;

    /// <summary>How wide the circles are in which the water of the steepest wind goes, compared with their height.</summary>
    private const float WidestCircle = 1.6f;

    /// <summary>How often the search for the water at a place gets closer. The steepest sea is right to a thousandth of a wave after that.</summary>
    private const int Searches = 6;

    private readonly SeaWave[] waves;
    private readonly WaveMotion[] motions;

    /// <param name="waves">One to <see cref="MostWaves"/> waves. Lengths that do not go into each other never repeat.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when there are none or too many, when one of their numbers is not possible, when a wave is too high for its length, or when
    /// they are too steep together.
    /// </exception>
    public SeaWaves(ReadOnlySpan<SeaWave> waves)
    {
        if (waves.Length is 0 or > MostWaves)
        {
            throw new ArgumentException($"A sea needs 1 to {MostWaves} waves, but there are {waves.Length}.", nameof(waves));
        }

        float steepness = 0f;

        foreach (ref readonly SeaWave wave in waves)
        {
            Check(wave);
            steepness += wave.Steepness;
            Highest += wave.Height / 2f;
            LongestWave = MathF.Max(LongestWave, wave.Length);
        }

        if (steepness > MostSteepness + 0.0001f)
        {
            throw new ArgumentException(
                FormattableString.Invariant($"The waves have a steepness of {steepness} together, but more than {MostSteepness} would let the water go through itself. ")
                    + "Give some of them less.",
                nameof(waves));
        }

        this.waves = waves.ToArray();
        motions = [.. this.waves.Select(WaveMotion.From)];
    }

    /// <summary>Gets the waves.</summary>
    public IReadOnlyList<SeaWave> Waves => waves;

    /// <summary>Gets how far above a calm sea the water can ever reach. It can be as far below it.</summary>
    public float Highest { get; }

    /// <summary>The length of the longest wave.</summary>
    internal float LongestWave { get; }

    internal ReadOnlySpan<WaveMotion> Motions => motions;

    /// <summary>Makes the waves that wind makes: some long ones that come in groups, and shorter ones between them that run aside.</summary>
    /// <param name="length">How long the largest waves are, in units of the world. Waves on a real sea have 20 to 100 meters.</param>
    /// <param name="height">How far it is from the lowest to the highest place of large waves. A few are higher. It can be at most a seventh of the length.</param>
    /// <param name="steepness">How sharp the crests are, from 0 for round ones to 1 for a storm.</param>
    /// <param name="degrees">Where the wind blows to, seen from above. 0 is right, 90 away from the viewer, 180 left and 270 toward the viewer.</param>
    /// <param name="spreadDegrees">How far apart the ways of the waves are. 0 is a row of waves, and 90 a sea with waves from many sides.</param>
    /// <returns>The waves. The same numbers always give the same waves.</returns>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    public static SeaWaves CreateWind(float length, float height, float steepness = 0.6f, float degrees = 0f, float spreadDegrees = 60f)
    {
        NumberCheck.ThrowIfNotAboveZero(length, nameof(length));
        ThrowIfTooHigh(length, height);
        NumberCheck.ThrowIfNotPart(steepness, nameof(steepness));
        NumberCheck.ThrowIfNotFinite(degrees, nameof(degrees));
        NumberCheck.ThrowIfOutside(spreadDegrees, 0f, 360f, nameof(spreadDegrees));

        Span<SeaWave> waves = stackalloc SeaWave[WindWaves];
        float squares = 0f;
        float slopes = 0f;

        for (int index = 0; index < WindWaves; index++)
        {
            // From waves that are a little longer than the usual ones down to an eleventh.
            float place = (index + (FindChance(index, 1) * 0.7f)) / WindWaves;
            float share = 1.55f * MathF.Pow(2f, -4f * place);

            // Most of the strength is in the waves of the usual length. Shorter ones are as high as the wind lets them get.
            float octaves = MathF.Log2(share);
            float strength = share < 1f ? MathF.Pow(share, 1.35f) : MathF.Exp(-3f * octaves * octaves);
            float aside = (FindChance(index, 2) + FindChance(index, 3) - 1f) * spreadDegrees * (0.55f + (0.45f * place));

            waves[index] = new SeaWave(length * share, strength, degrees + aside, 0f) { Start = FindChance(index, 4) };
            squares += strength * strength;
            slopes += strength / share;
        }

        // What people call the height of a sea is four times how far the water usually is from the middle.
        float scale = height / (2f * MathF.Sqrt(squares / 2f));

        foreach (ref SeaWave wave in waves)
        {
            float highEnough = MathF.Min(wave.Height * scale, wave.Length * HighestForLength);

            // Water goes around in circles that are hardly wider than they are high.
            float steepEnough = MathF.Min(SteepestWind * wave.Height * length / (wave.Length * slopes), WidestCircle * MathF.PI * highEnough / wave.Length);
            wave = wave with { Height = highEnough, Steepness = steepness * steepEnough };
        }

        return new SeaWaves(waves);
    }

    /// <summary>Finds how high the water is at a place, which way it leans, and how it moves.</summary>
    /// <param name="place">The X and Z of the place in the world.</param>
    /// <param name="seconds">How much time went by, as <see cref="Sea.Seconds"/> says it.</param>
    /// <returns>The water there. Its height counts from the calm sea.</returns>
    public WaterPoint FindPoint(Vector2 place, float seconds)
    {
        // The waves move the water aside. So the water that is here now belongs somewhere else on a calm sea.
        Vector2 calm = place;

        for (int search = 0; search < Searches; search++)
        {
            WaterShape shape = FindShape(calm, seconds);
            Vector2 missing = place - shape.Place;
            calm += shape.Unsqueeze(missing);
        }

        WaterShape found = FindShape(calm, seconds);
        return new WaterPoint(found.Height, found.Unsqueeze(found.Rise), found.Velocity);
    }

    /// <summary>Gives where a piece of water is that has its place on a calm sea.</summary>
    internal Vector3 FindMoved(Vector2 calm, float seconds)
    {
        WaterShape shape = FindShape(calm, seconds);
        return new Vector3(shape.Place.X, shape.Height, shape.Place.Y);
    }

    private WaterShape FindShape(Vector2 calm, float seconds)
    {
        WaterShape shape = new() { Place = calm };

        foreach (ref readonly WaveMotion motion in motions.AsSpan())
        {
            (float sine, float cosine) = MathF.SinCos((Vector2.Dot(motion.Way, calm) * motion.RadiansPerUnit) + motion.FindStart(seconds));
            float folded = motion.Steepness * cosine;
            float aside = motion.Steepness / motion.RadiansPerUnit;
            shape.Height += motion.HalfHeight * cosine;
            shape.Place -= motion.Way * (aside * sine);
            shape.Rise -= motion.Way * (motion.HalfHeight * motion.RadiansPerUnit * sine);
            shape.Squeezed += new Vector3(motion.Way.X * motion.Way.X, motion.Way.Y * motion.Way.Y, motion.Way.X * motion.Way.Y) * folded;
            Vector2 along = motion.Way * (aside * motion.RadiansPerSecond * cosine);
            shape.Velocity += new Vector3(along.X, motion.HalfHeight * motion.RadiansPerSecond * sine, along.Y);
        }

        return shape;
    }

    private static void Check(in SeaWave wave)
    {
        NumberCheck.ThrowIfNotAboveZero(wave.Length, nameof(SeaWave.Length));
        ThrowIfTooHigh(wave.Length, wave.Height);
        NumberCheck.ThrowIfNotFinite(wave.Degrees, nameof(SeaWave.Degrees));
        NumberCheck.ThrowIfNotPart(wave.Steepness, nameof(SeaWave.Steepness));
        NumberCheck.ThrowIfNotFinite(wave.Start, nameof(SeaWave.Start));
    }

    private static void ThrowIfTooHigh(float length, float height)
    {
        NumberCheck.ThrowIfBelowZero(height, nameof(height));

        if (height > length * HighestForLength * 1.0001f)
        {
            throw new ArgumentException(
                FormattableString.Invariant($"A wave with a length of {length} cannot be {height} high, because it would break. It can be at most a seventh of its length, which is {length * HighestForLength}."),
                nameof(height));
        }
    }

    /// <summary>Gives a number from 0 to 1 that looks like chance, but is always the same.</summary>
    private static float FindChance(int index, int kind)
    {
        uint number = ((uint)index * 2654435769u) + ((uint)kind * 1540483477u) + 77u;
        number = (number ^ (number >> 15)) * 2246822519u;
        number = (number ^ (number >> 13)) * 3266489917u;
        return ((number ^ (number >> 16)) & 0xFFFFFF) / 16777216f;
    }

    /// <summary>How one wave moves, worked out once.</summary>
    internal readonly record struct WaveMotion(
        Vector2 Way, float RadiansPerUnit, float RadiansPerSecond, float HalfHeight, float Steepness, float StartRadians)
    {
        public static WaveMotion From(SeaWave wave)
        {
            float radiansPerUnit = MathF.Tau / wave.Length;
            (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(wave.Degrees));

            return new WaveMotion(
                new Vector2(cosine, -sine),
                radiansPerUnit,
                MathF.Sqrt(Gravity * radiansPerUnit),
                wave.Height / 2f,
                wave.Steepness,
                wave.Start * MathF.Tau);
        }

        /// <summary>Gives the radians at the middle of the world. They stay small, so that they are still exact after hours.</summary>
        public float FindStart(float seconds)
        {
            return (float)Math.IEEERemainder(StartRadians - ((double)RadiansPerSecond * seconds), Math.Tau);
        }
    }

    /// <summary>All waves together at one piece of water.</summary>
    private struct WaterShape
    {
        public Vector2 Place;
        public float Height;

        /// <summary>How much the height changes on a unit of the calm sea.</summary>
        public Vector2 Rise;

        /// <summary>How much the water is pushed together: along X, along Z, and across.</summary>
        public Vector3 Squeezed;
        public Vector3 Velocity;

        /// <summary>Turns something for each unit of the calm sea into the same for each unit of the world.</summary>
        public readonly Vector2 Unsqueeze(Vector2 value)
        {
            float leftX = 1f - Squeezed.X;
            float leftZ = 1f - Squeezed.Y;
            float area = (leftX * leftZ) - (Squeezed.Z * Squeezed.Z);
            return new Vector2((leftZ * value.X) + (Squeezed.Z * value.Y), (leftX * value.Y) + (Squeezed.Z * value.X)) / area;
        }
    }
}
