// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>The surface of water that is seen from the side. It moves like a row of springs: a jump makes a splash and waves that run away.</summary>
/// <remarks>
/// Call <see cref="Step"/> once in every step, and draw it with a <see cref="SideWater"/>. Waves bounce off both ends and come to rest. Runs with
/// the same steps are always the same. Several pictures can show the same line.
/// </remarks>
public sealed class WaterLine
{
    /// <summary>The most springs that one line can have.</summary>
    public const int MostSprings = 8192;

    /// <summary>The most drops of splashes that can fly at once. After that, no more are thrown.</summary>
    public const int MostDrops = 160;

    /// <summary>A wave may run over this part of the way between two springs in one go. With more, the springs could swing up without an end.</summary>
    private const float LongestWay = 0.6f;

    /// <summary>The springs pull the water back to rest, so that a whole pond does not stay higher after a push.</summary>
    private const float PullToRest = 5f;
    private const float SmallestMovement = 0.0004f;
    private const float SecondsOfFoam = 0.7f;
    private const float SpeedOfFullFoam = 3.5f;

    /// <summary>A wave slows down softly near this part of the highest one.</summary>
    private const float ShareOfFreeHeight = 0.7f;
    private const float SmallestDrop = 0.035f;

    private readonly float[] heights;
    private readonly float[] speeds;
    private readonly float[] foam;
    private readonly Shown[] shownBefore;
    private readonly Shown[] shownNow;
    private readonly SplashDrop[] drops = new SplashDrop[MostDrops];
    private readonly SplashDrop[] dropsBefore = new SplashDrop[MostDrops];
    private readonly SplashDrop[] dropsNow = new SplashDrop[MostDrops];
    private PictureClock clock;
    private double seconds;
    private float shownSecondsBefore;
    private float shownSecondsNow;
    private long splashCount;
    private bool isMoving;

    /// <summary>Makes a line at rest.</summary>
    /// <param name="left">Where the water begins, in units of the world.</param>
    /// <param name="right">Where it ends.</param>
    /// <param name="height">How high its surface is at rest.</param>
    /// <param name="spacing">How far it is from one spring to the next. In pixel art with 16 pixels in a unit, 0.125 is two of them.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when a number is not an ordinary one, when the water has no width, or when it would need more than <see cref="MostSprings"/> springs.
    /// </exception>
    public WaterLine(float left, float right, float height, float spacing = 0.125f)
    {
        NumberCheck.ThrowIfNotFinite(left, nameof(left));
        NumberCheck.ThrowIfNotFinite(right, nameof(right));
        NumberCheck.ThrowIfNotFinite(height, nameof(height));
        NumberCheck.ThrowIfNotAboveZero(spacing, nameof(spacing));

        if (right <= left)
        {
            throw new ArgumentException($"The water goes from {left} to {right}, but its right end must be to the right of its left one.", nameof(right));
        }

        double count = Math.Ceiling(((double)right - left) / spacing) + 1.0;

        if (count > MostSprings)
        {
            throw new ArgumentException(
                $"The water is {right - left} units wide and would need {count} springs. The most are {MostSprings}, so make 'spacing' larger.", nameof(spacing));
        }

        Left = left;
        Right = right;
        Height = height;
        int springCount = Math.Max((int)count, 3);
        Spacing = (right - left) / (springCount - 1);
        heights = new float[springCount];
        speeds = new float[springCount];
        foam = new float[springCount];
        shownBefore = new Shown[springCount];
        shownNow = new Shown[springCount];
    }

    /// <summary>Gets where the water begins.</summary>
    public float Left { get; }

    /// <summary>Gets where the water ends.</summary>
    public float Right { get; }

    /// <summary>Gets how far it is from one spring to the next.</summary>
    public float Spacing { get; }

    /// <summary>Gets or sets how high the surface is at rest. A game can let water rise with it.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float Height
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Height));
            field = value;
        }
    }

    /// <summary>Gets or sets how fast waves run, in units of the world in one second.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not from 0.1 to 40.</exception>
    public float RunSpeed
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 0.1f, nameof(RunSpeed));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 40f, nameof(RunSpeed));
            NumberCheck.ThrowIfNotFinite(value, nameof(RunSpeed));
            field = value;
        }
    } = 5f;

    /// <summary>Gets or sets after how many seconds a wave is half as high.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float HalfSeconds
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(HalfSeconds));
            field = value;
        }
    } = 0.9f;

    /// <summary>Gets or sets how high above its rest a push can lift the water at most, in units of the world.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float HighestWave
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(HighestWave));
            field = value;
        }
    } = 0.9f;

    /// <summary>Gets or sets how high the waves are that always run over the water, from their lowest point to their highest. 0 is still water.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float WaveHeight
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(WaveHeight));
            field = value;
        }
    }

    /// <summary>Gets or sets how far it is from one of those waves to the next.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float WaveLength
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(WaveLength));
            field = value;
        }
    } = 5f;

    /// <summary>Gets or sets how fast those waves run to the right, in units of the world in one second. Below 0, they run to the left.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float WaveSpeed
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(WaveSpeed));
            field = value;
        }
    } = 1.6f;

    /// <summary>Gets or sets how fast things fall in the game, in units of the world for each second and second. The drops of a splash fall as fast.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Gravity
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Gravity));
            field = value;
        }
    } = 25f;

    /// <summary>Gets or sets how high a splash goes, as a part of how high the fall was. 1 is as high, and 0 throws no drops.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float SplashHeight
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(SplashHeight));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how high a splash goes at most, in units of the world.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float HighestSplash
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(HighestSplash));
            field = value;
        }
    } = 6f;

    /// <summary>Gets or sets how many pictures the water shows in one second, or 0 to move all the time. The waves themselves stay the same.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float PicturesPerSecond
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(PicturesPerSecond));
            field = value;
        }
    }

    /// <summary>Gets whether no push moves the water any more and no drop flies.</summary>
    public bool IsAtRest => !isMoving && DropCount == 0;

    /// <summary>Gets how many drops of splashes fly now.</summary>
    public int DropCount { get; private set; }

    internal int SpringCount => heights.Length;

    /// <summary>Lets time go by. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is not an ordinary number of at least 0.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        seconds += stepSeconds;

        if (isMoving)
        {
            MoveSprings(stepSeconds);
        }

        MoveDrops(stepSeconds);
        Show(clock.Step(stepSeconds, PicturesPerSecond));
    }

    /// <summary>Lets something fall into the water: it makes waves, and throws drops as high as it fell.</summary>
    /// <param name="place">Where it falls in, along X.</param>
    /// <param name="width">How wide it is.</param>
    /// <param name="fallSpeed">How fast it falls, in units of the world in one second.</param>
    /// <remarks>Beside the water, nothing happens. Something that comes out of the water can splash too.</remarks>
    /// <exception cref="ArgumentException">Thrown when a number is not an ordinary one, or below 0 where that is not possible.</exception>
    public void Splash(float place, float width, float fallSpeed)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        NumberCheck.ThrowIfNotAboveZero(width, nameof(width));
        NumberCheck.ThrowIfBelowZero(fallSpeed, nameof(fallSpeed));

        if (place < Left || place > Right || fallSpeed == 0f)
        {
            return;
        }

        Push(place, MathF.Max(width, Spacing * 2f), -fallSpeed * 1.5f);
        ThrowDrops(place, width, fallSpeed);
        splashCount++;
    }

    /// <summary>Pushes the water up or down at one place, such as where somebody wades or a stone comes up. It throws no drops.</summary>
    /// <param name="place">The middle of the push, along X.</param>
    /// <param name="width">How wide it is.</param>
    /// <param name="speed">How fast the water begins to move, in units of the world in one second. Above 0, it goes up.</param>
    /// <exception cref="ArgumentException">Thrown when a number is not an ordinary one, or the width is not above 0.</exception>
    public void Push(float place, float width, float speed)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        NumberCheck.ThrowIfNotAboveZero(width, nameof(width));
        NumberCheck.ThrowIfNotFinite(speed, nameof(speed));

        // What is pushed down in the middle comes up on both sides, so twice as wide and half as strong the other way.
        int first = Math.Max((int)MathF.Ceiling((place - width - Left) / Spacing), 0);
        int last = Math.Min((int)MathF.Floor((place + width - Left) / Spacing), heights.Length - 1);

        for (int index = first; index <= last; index++)
        {
            float away = MathF.Abs(Left + (index * Spacing) - place);
            speeds[index] += speed * (FindBump(away, width / 2f) - (0.5f * FindBump(away, width)));
        }

        isMoving |= first <= last && speed != 0f;
    }

    /// <summary>Finds how high the water is at a place now, with all of its waves. Beside the water, it is as high as at its end.</summary>
    /// <param name="place">The place, along X.</param>
    /// <returns>The height in the world.</returns>
    /// <exception cref="ArgumentException">Thrown when the place is not an ordinary number.</exception>
    public float FindHeight(float place)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        float along = Math.Clamp((place - Left) / Spacing, 0f, heights.Length - 1);
        int index = Math.Min((int)along, heights.Length - 2);
        return Height + float.Lerp(heights[index], heights[index + 1], along - index) + FindWave(place, seconds);
    }

    /// <summary>Makes the water still at once, without waves from pushes and without drops.</summary>
    public void Calm()
    {
        Array.Clear(heights);
        Array.Clear(speeds);
        Array.Clear(foam);
        Array.Clear(drops);
        DropCount = 0;
        isMoving = false;
        Show(isNewPicture: true);
        Show(isNewPicture: true);
    }

    /// <summary>Begins where another water is: with its waves, its foam and its drops. The look of a pond can change with it without a jump.</summary>
    /// <param name="other">The other water. It must have the same ends and springs.</param>
    /// <exception cref="ArgumentException">Thrown when the other water has other ends or another number of springs.</exception>
    public void ContinueFrom(WaterLine other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other.Left != Left || other.Right != Right || other.SpringCount != SpringCount)
        {
            throw new ArgumentException("This water can only go on from one with the same ends and the same spacing.", nameof(other));
        }

        other.heights.CopyTo(heights, 0);
        other.speeds.CopyTo(speeds, 0);
        other.foam.CopyTo(foam, 0);
        other.shownBefore.CopyTo(shownBefore, 0);
        other.shownNow.CopyTo(shownNow, 0);
        other.drops.CopyTo(drops, 0);
        other.dropsBefore.CopyTo(dropsBefore, 0);
        other.dropsNow.CopyTo(dropsNow, 0);
        clock = other.clock;
        seconds = other.seconds;
        shownSecondsBefore = other.shownSecondsBefore;
        shownSecondsNow = other.shownSecondsNow;
        splashCount = other.splashCount;
        isMoving = other.isMoving;
        DropCount = other.DropCount;
    }

    /// <summary>Gives how high the water is on a picture, seen from its rest, and how much foam there is.</summary>
    internal (float Height, float Foam) FindShown(double place, float blend)
    {
        float along = (float)Math.Clamp((place - Left) / Spacing, 0.0, heights.Length - 1);
        int index = Math.Min((int)along, heights.Length - 2);
        Shown before = Shown.Mix(shownBefore[index], shownBefore[index + 1], along - index);
        Shown now = Shown.Mix(shownNow[index], shownNow[index + 1], along - index);
        Shown shown = Shown.Mix(before, now, blend);
        return (shown.Height + FindWave((float)place, float.Lerp(shownSecondsBefore, shownSecondsNow, blend)), shown.Foam);
    }

    /// <summary>Gives how much time went by on a picture.</summary>
    internal float FindShownSeconds(float blend)
    {
        return float.Lerp(shownSecondsBefore, shownSecondsNow, blend);
    }

    /// <summary>Gives a drop on a picture, or null when it does not fly.</summary>
    internal SplashDrop? FindShownDrop(int index, float blend)
    {
        SplashDrop now = dropsNow[index];
        SplashDrop before = dropsBefore[index];

        if (now.Size <= 0f)
        {
            return null;
        }

        return before.Number == now.Number ? now with { Place = Vector2.Lerp(before.Place, now.Place, blend) } : now;
    }

    private static float FindBump(float away, float reach)
    {
        return away < reach ? 0.5f + (0.5f * MathF.Cos(away / reach * MathF.PI)) : 0f;
    }

    /// <summary>Three waves of different lengths together never look the same twice in a short time.</summary>
    private float FindWave(float place, double moment)
    {
        if (WaveHeight == 0f)
        {
            return 0f;
        }

        double turns = Math.Tau / WaveLength;
        double way = WaveSpeed * moment;
        double first = Math.Sin((place - way) * turns);
        double second = Math.Sin(((place - (way * 0.8)) * turns * 1.7) + 1.3);
        double third = Math.Sin(((place - (way * 1.3)) * turns * 0.53) + 4.1);
        return (float)(WaveHeight * 0.5 * ((0.55 * first) + (0.2 * second) + (0.25 * third)));
    }

    private void MoveSprings(float stepSeconds)
    {
        int parts = Math.Max((int)MathF.Ceiling(RunSpeed * stepSeconds / (Spacing * LongestWay)), 1);
        float partSeconds = stepSeconds / parts;
        float neighbors = RunSpeed * RunSpeed / (Spacing * Spacing);

        // The height and the speed both get smaller, and half of that belongs to each.
        float left = MathF.Pow(0.5f, 2f * partSeconds / HalfSeconds);

        for (int part = 0; part < parts; part++)
        {
            PushByNeighbors(partSeconds, neighbors, left);
        }

        float foamLeft = MathF.Pow(0.5f, stepSeconds / SecondsOfFoam);
        isMoving = false;

        for (int index = 0; index < heights.Length; index++)
        {
            foam[index] = MathF.Max(foam[index] * foamLeft, MathF.Min((MathF.Abs(speeds[index]) / SpeedOfFullFoam) - 0.15f, 1f));
            isMoving |= MathF.Abs(heights[index]) > SmallestMovement || MathF.Abs(speeds[index]) > SmallestMovement * 10f || foam[index] > 0.01f;
        }

        if (!isMoving)
        {
            Array.Clear(heights);
            Array.Clear(speeds);
            Array.Clear(foam);
        }
    }

    private void PushByNeighbors(float partSeconds, float neighbors, float left)
    {
        int last = heights.Length - 1;

        for (int index = 0; index <= last; index++)
        {
            // Beyond an end, the water would be as high as at the end, so a wave comes back from there.
            float before = heights[Math.Max(index - 1, 0)];
            float after = heights[Math.Min(index + 1, last)];
            float pull = (neighbors * (before + after - (2f * heights[index]))) - (PullToRest * heights[index]);
            speeds[index] = (speeds[index] + (pull * partSeconds)) * left;
        }

        for (int index = 0; index <= last; index++)
        {
            heights[index] = LimitHeight(heights[index] + (speeds[index] * partSeconds));
        }
    }

    /// <summary>Leaves small waves as they are, and lets high ones come close to the highest one without a corner.</summary>
    private float LimitHeight(float height)
    {
        float free = HighestWave * ShareOfFreeHeight;
        float above = MathF.Abs(height) - free;

        if (above <= 0f)
        {
            return height;
        }

        float room = HighestWave - free;
        return MathF.CopySign(free + (room * above / (above + room)), height);
    }

    private void ThrowDrops(float place, float width, float fallSpeed)
    {
        float highest = MathF.Min(fallSpeed * fallSpeed / (2f * Gravity) * SplashHeight, HighestSplash);

        if (highest < SmallestDrop)
        {
            return;
        }

        int count = Math.Clamp((int)(8f + (width * 14f) + (highest * 10f)), 8, 64);
        float surface = FindHeight(place);
        int thrown = 0;

        for (int index = 0; index < drops.Length && thrown < count; index++)
        {
            if (drops[index].Size > 0f)
            {
                continue;
            }

            long number = (splashCount * MostDrops) + thrown;

            // The first one goes as high as the fall was, and the others less high but farther to the sides.
            float share = thrown == 0 ? 1f : 0.12f + (0.75f * SteadyNoise.FindNumber(1, number));
            float side = thrown == 0 ? 0f : (2f * SteadyNoise.FindNumber(2, number)) - 1f;
            float up = MathF.Sqrt(2f * Gravity * highest * share);
            float outward = side * (0.35f + (0.5f * width) + (0.22f * MathF.Sqrt(2f * Gravity * highest) * (1.1f - share)));
            drops[index] = new SplashDrop
            {
                Place = new Vector2(place + (side * width * 0.4f), surface),
                Speed = new Vector2(outward, up),
                Size = SmallestDrop + (0.055f * SteadyNoise.FindNumber(3, number) * MathF.Min(highest + 0.3f, 1.4f)),
                Number = number + 1,
            };
            thrown++;
        }

        DropCount += thrown;
    }

    private void MoveDrops(float stepSeconds)
    {
        if (DropCount == 0)
        {
            return;
        }

        for (int index = 0; index < drops.Length; index++)
        {
            ref SplashDrop drop = ref drops[index];

            if (drop.Size <= 0f)
            {
                continue;
            }

            // Half of the pull before and half after the way, so that the highest place does not depend on the length of a step.
            drop.Place += (drop.Speed * stepSeconds) - new Vector2(0f, 0.5f * Gravity * stepSeconds * stepSeconds);
            drop.Speed.Y -= Gravity * stepSeconds;

            if (drop.Speed.Y < 0f && drop.Place.Y < FindHeight(drop.Place.X))
            {
                Push(drop.Place.X, 0.3f, -drop.Size * 6f);
                drop = default;
                DropCount--;
            }
        }
    }

    private void Show(bool isNewPicture)
    {
        // Between two pictures of a drawn style, both moments are the same, so nothing moves.
        bool isHeld = PicturesPerSecond > 0f;

        if (!isNewPicture)
        {
            return;
        }

        shownNow.CopyTo(shownBefore, 0);
        dropsNow.CopyTo(dropsBefore, 0);
        shownSecondsBefore = shownSecondsNow;
        shownSecondsNow = (float)seconds;
        drops.CopyTo(dropsNow, 0);

        for (int index = 0; index < heights.Length; index++)
        {
            shownNow[index] = new Shown(heights[index], foam[index]);
        }

        if (isHeld)
        {
            shownNow.CopyTo(shownBefore, 0);
            dropsNow.CopyTo(dropsBefore, 0);
            shownSecondsBefore = shownSecondsNow;
        }
    }

    /// <summary>One drop of a splash.</summary>
    internal struct SplashDrop
    {
        public Vector2 Place;
        public Vector2 Speed;

        /// <summary>How wide it is, or 0 for none.</summary>
        public float Size;

        /// <summary>Tells it apart from the drop that was in its place before.</summary>
        public long Number;
    }

    private readonly record struct Shown(float Height, float Foam)
    {
        public static Shown Mix(in Shown from, in Shown to, float share)
        {
            return new Shown(float.Lerp(from.Height, to.Height, share), float.Lerp(from.Foam, to.Foam, share));
        }
    }
}
