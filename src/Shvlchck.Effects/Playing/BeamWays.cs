// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>What one beam looks like at a moment.</summary>
/// <param name="Age">How long it is there already, in seconds.</param>
/// <param name="Width">How wide it is.</param>
/// <param name="Color">Its color, and how solid it is.</param>
/// <param name="Row">A number that is the same for the same beam. It decides about its ragged way.</param>
/// <param name="IsFlat">Whether it is in a flat world, where it only goes aside in the picture.</param>
/// <param name="IsCalm">Whether it takes other ways only slowly.</param>
internal readonly record struct BeamMoment(float Age, float Width, Color Color, int Row, bool IsFlat, bool IsCalm);

/// <summary>Works out the way of a beam or of lightning with all of its forks. The same numbers always give the same way.</summary>
/// <remarks>It keeps its lists for the next beam, so that nothing is thrown away.</remarks>
internal sealed class BeamWays
{
    /// <summary>The ragged way has so many pieces, which must be a power of 2.</summary>
    internal const int PiecesOfLightning = 32;

    private const int PiecesOfRoundBeam = 24;
    private const int PiecesOfFork = 8;
    private const int PlacesOfFork = PiecesOfFork + 1;

    /// <summary>The numbers for chance of each jump are so far apart that no two jumps share one.</summary>
    private const int NumbersOfJump = 4096;

    private readonly RibbonPoint[] points = new RibbonPoint[BeamPart.MostJumps * (PiecesOfLightning + 1 + (BeamPart.MostForks * PlacesOfFork))];
    private readonly (int Start, int Count)[] bands = new (int, int)[BeamPart.MostJumps * (1 + BeamPart.MostForks)];
    private readonly Vector2[] aside = new Vector2[PiecesOfLightning + 1];
    private readonly Vector3[] way = new Vector3[PiecesOfLightning + 1];
    private readonly (Vector3 Place, float Size)[] ends = new (Vector3, float)[BeamPart.MostJumps];
    private int pointCount;

    /// <summary>Gets how many bands there are: one for each jump and each fork.</summary>
    public int Count { get; private set; }

    /// <summary>Gets the places that it reached, with how much of the light there is seen.</summary>
    public ReadOnlySpan<(Vector3 Place, float Share)> Ends => ends.AsSpan(0, EndCount);

    private int EndCount { get; set; }

    /// <summary>Gives the points of one band, until the next call of <see cref="Begin"/>.</summary>
    public ReadOnlySpan<RibbonPoint> GetBand(int index)
    {
        return points.AsSpan(bands[index].Start, bands[index].Count);
    }

    /// <summary>Forgets the beam before.</summary>
    public void Begin()
    {
        Count = 0;
        EndCount = 0;
        pointCount = 0;
    }

    /// <summary>Adds the way from one place to the next.</summary>
    /// <param name="beam">The beam.</param>
    /// <param name="moment">How it looks now.</param>
    /// <param name="from">Where the way begins.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="jump">How many jumps came before it.</param>
    public void Add(ReadyBeam beam, in BeamMoment moment, Vector3 from, Vector3 to, int jump)
    {
        const float LeastLength = 0.001f;
        const float LeftAfterJump = 0.9f;
        float age = moment.Age - (jump * beam.JumpSeconds);
        float length = Vector3.Distance(from, to);

        if (age < 0f || length < LeastLength)
        {
            return;
        }

        float share = beam.GrowSeconds is float growSeconds ? Math.Clamp(age / growSeconds, 0f, 1f) : 1f;
        Axes axes = Axes.Find((to - from) / length, moment.IsFlat);
        float weaker = MathF.Pow(LeftAfterJump, jump);
        BeamMoment own = moment with { Color = moment.Color with { Alpha = moment.Color.Alpha * weaker }, Row = moment.Row + (jump * NumbersOfJump) };
        int pieces;

        if (beam.Form == BeamForm.Lightning)
        {
            pieces = FindPiecesOfLightning(length, own.Width);
            FindLightning(beam, own, from, to, length, axes, pieces);
            AddForks(beam, own, length, share, axes, pieces);
        }
        else
        {
            pieces = beam.Bend == 0f && beam.Wobble == 0f ? 1 : PiecesOfRoundBeam;
            FindRoundWay(beam, own, from, to, length, axes, pieces);
        }

        AddWay(beam, own, share, pieces);
        ends[EndCount] = (Vector3.Lerp(from, to, share), share >= 1f ? weaker : 0f);
        EndCount++;
    }

    /// <summary>Adds the way that was found, up to where it has grown.</summary>
    private void AddWay(ReadyBeam beam, in BeamMoment moment, float share, int pieces)
    {
        float last = share * pieces;
        int whole = Math.Min((int)last, pieces);
        int start = pointCount;

        for (int index = 0; index <= whole; index++)
        {
            AddPoint(way[index], FindWidth(beam, moment, (float)index / pieces), moment.Color);
        }

        if (whole < pieces)
        {
            AddPoint(Vector3.Lerp(way[whole], way[whole + 1], last - whole), FindWidth(beam, moment, share), moment.Color);
        }

        AddBand(start);
    }

    private static float FindWidth(ReadyBeam beam, in BeamMoment moment, float share)
    {
        return moment.Width * float.Lerp(beam.StartWidth, beam.EndWidth, share);
    }

    /// <summary>Finds a straight way, or a round one that can swing like a rope.</summary>
    private void FindRoundWay(ReadyBeam beam, in BeamMoment moment, Vector3 from, Vector3 to, float length, in Axes axes, int pieces)
    {
        const float SwingsOnWay = 1.5f;
        const float SwingsPerSecond = 0.6f;
        const float LargestSwing = 0.12f;
        const float LongestForSwing = 8f;
        float swing = beam.Wobble * LargestSwing * MathF.Min(length, LongestForSwing);

        for (int index = 0; index <= pieces; index++)
        {
            float share = (float)index / pieces;

            // It is held at both ends, so nothing goes aside there.
            float free = 4f * share * (1f - share);
            float turn = ((share * SwingsOnWay) - (moment.Age * SwingsPerSecond)) * MathF.Tau;
            way[index] = Vector3.Lerp(from, to, share)
                + (axes.Up * (free * ((beam.Bend * length) + (swing * MathF.Sin(turn)))))
                + (axes.Aside * (free * swing * 0.6f * MathF.Cos(turn * 0.7f)));
        }
    }

    /// <summary>Finds a ragged way: the middle goes aside, then the middles of both halves, and so on, each time less.</summary>
    private void FindLightning(ReadyBeam beam, in BeamMoment moment, Vector3 from, Vector3 to, float length, in Axes axes, int pieces)
    {
        const float LargestStep = 0.34f;
        const float LeftForHalf = 0.56f;
        (int number, float between) = FindWayNow(beam, moment);
        float step = beam.Jagged * LargestStep * length;
        aside[0] = Vector2.Zero;
        aside[^1] = Vector2.Zero;

        // With fewer pieces, only the finest corners are missing, and the large ones stay where they are.
        int apart = PiecesOfLightning / pieces;

        for (int half = PiecesOfLightning / 2; half >= apart; half /= 2)
        {
            for (int index = half; index < PiecesOfLightning; index += half * 2)
            {
                Vector2 now = FindAside(moment.Row, number, index);
                Vector2 next = FindAside(moment.Row, number + 1, index);
                aside[index] = ((aside[index - half] + aside[index + half]) / 2f) + (Vector2.Lerp(now, next, between) * step);
            }

            step *= LeftForHalf;
        }

        for (int index = 0; index <= pieces; index++)
        {
            way[index] = Vector3.Lerp(from, to, (float)index / pieces) + axes.Find(aside[index * apart]);
        }
    }

    /// <summary>Gives fewer pieces to a short and wide way. Pieces that are much shorter than wide would fold over each other.</summary>
    private static int FindPiecesOfLightning(float length, float width)
    {
        const float LeastLengthForWidth = 0.45f;
        const int FewestPieces = 4;
        int pieces = PiecesOfLightning;

        while (pieces > FewestPieces && length / pieces < width * LeastLengthForWidth)
        {
            pieces /= 2;
        }

        return pieces;
    }

    /// <summary>Gives which way it takes, and how far it is on the way to the next one. It stays for a while, and then moves quickly.</summary>
    private static (int Number, float Between) FindWayNow(ReadyBeam beam, in BeamMoment moment)
    {
        const float MostWhileCalm = 1f;
        const float MovesFrom = 0.6f;
        float speed = moment.IsCalm ? MathF.Min(beam.WaysPerSecond, MostWhileCalm) : beam.WaysPerSecond;
        float time = moment.Age * speed;
        float whole = MathF.Floor(time);
        float share = Math.Clamp((time - whole - MovesFrom) / (1f - MovesFrom), 0f, 1f);
        return ((int)whole, share * share * (3f - (2f * share)));
    }

    /// <summary>Adds smaller ragged ways that leave the main one.</summary>
    private void AddForks(ReadyBeam beam, in BeamMoment moment, float length, float share, in Axes axes, int pieces)
    {
        const int FirstNumber = 100;
        const int NumbersOfFork = 16;
        const float GrowsFaster = 3f;
        (int number, float between) = FindWayNow(beam, moment);

        // A fork belongs to one way, so it is gone while the lightning moves to another one.
        float seen = MathF.Abs((between * 2f) - 1f);
        number += between > 0.5f ? 1 : 0;

        for (int fork = 0; fork < beam.Forks && seen > 0f; fork++)
        {
            int place = FirstNumber + (fork * NumbersOfFork);

            // Every fork has its own part of the way, so that they are not all in one place.
            float begin = (fork + 0.15f + (0.7f * FindNumber(moment.Row, number, place))) / beam.Forks * 0.85f;
            float grown = Math.Clamp((share - begin) * GrowsFaster, 0f, 1f);

            if (grown <= 0f)
            {
                continue;
            }

            float turn = float.Lerp(0.35f, 0.95f, FindNumber(moment.Row, number, place + 1));
            float around = FindNumber(moment.Row, number, place + 2);
            Vector2 side = moment.IsFlat ? new Vector2(around < 0.5f ? -1f : 1f, 0f) : GetCircle(around);
            Vector3 direction = (axes.Along * MathF.Cos(turn)) + (axes.Find(side) * MathF.Sin(turn));
            float forkLength = length * float.Lerp(0.16f, 0.42f, FindNumber(moment.Row, number, place + 3)) * (1f - (begin * 0.5f));
            AddFork(beam, moment, GetPlaceOnWay(begin, pieces), direction * (forkLength * grown), axes, (number, place + 4), seen);
        }
    }

    private void AddFork(
        ReadyBeam beam, in BeamMoment moment, Vector3 from, Vector3 reach, in Axes axes, (int Way, int Place) numbers, float seen)
    {
        const float WidthOfFork = 0.55f;
        const float LargestStep = 0.12f;
        int start = pointCount;
        float step = beam.Jagged * LargestStep * reach.Length();
        Color color = moment.Color with { Alpha = moment.Color.Alpha * seen };

        for (int index = 0; index <= PiecesOfFork; index++)
        {
            float share = (float)index / PiecesOfFork;
            Vector2 ragged = index == 0 ? Vector2.Zero : FindAside(moment.Row, numbers.Way, numbers.Place + index) * step;
            AddPoint(from + (reach * share) + axes.Find(moment.IsFlat ? ragged with { Y = 0f } : ragged), moment.Width * WidthOfFork * (1f - share), color);
        }

        AddBand(start);
    }

    private Vector3 GetPlaceOnWay(float share, int pieces)
    {
        float place = share * pieces;
        int index = Math.Min((int)place, pieces - 1);
        return Vector3.Lerp(way[index], way[index + 1], place - index);
    }

    private void AddPoint(Vector3 place, float width, Color color)
    {
        points[pointCount] = new RibbonPoint(place, width, color);
        pointCount++;
    }

    private void AddBand(int start)
    {
        bands[Count] = (start, pointCount - start);
        Count++;
    }

    /// <summary>Gives how far a place of a ragged way goes to both sides, each from -1 to 1.</summary>
    private static Vector2 FindAside(int row, int wayNumber, int place)
    {
        return new Vector2(
            (FindNumber(row, wayNumber, place) * 2f) - 1f,
            (FindNumber(row, wayNumber, place + (NumbersOfJump / 2)) * 2f) - 1f);
    }

    /// <summary>Gives a number from 0 to 1 that is always the same for the same three numbers.</summary>
    private static float FindNumber(int row, int wayNumber, int place)
    {
        // Large odd numbers spread neighbors far apart, and folding the upper bits down mixes them.
        ulong bits = ((ulong)(uint)(row + place) * 0x9E3779B97F4A7C15UL) ^ ((ulong)(uint)wayNumber * 0xC2B2AE3D27D4EB4FUL);
        bits = (bits ^ (bits >> 29)) * 0xBF58476D1CE4E5B9UL;
        bits = (bits ^ (bits >> 32)) * 0x94D049BB133111EBUL;
        return (uint)(bits >> 32) / (float)uint.MaxValue;
    }

    private static Vector2 GetCircle(float share)
    {
        (float sine, float cosine) = MathF.SinCos(share * MathF.Tau);
        return new Vector2(cosine, sine);
    }

    /// <summary>The directions of a beam: along it, and to its two sides.</summary>
    private readonly record struct Axes(Vector3 Along, Vector3 Up, Vector3 Aside)
    {
        /// <param name="along">Where the beam goes, with a length of 1.</param>
        /// <param name="isFlat">Whether there is only one other direction in the picture.</param>
        public static Axes Find(Vector3 along, bool isFlat)
        {
            const float NearlyUpright = 0.98f;

            if (isFlat)
            {
                // The other direction in the picture, turned so that it points up.
                Vector3 across = new(-along.Y, along.X, 0f);
                float length = across.Length();
                across = length < 0.001f ? Vector3.UnitY : across / (across.Y < 0f ? -length : length);
                return new Axes(along, across, Vector3.Zero);
            }

            Vector3 upright = MathF.Abs(along.Y) < NearlyUpright ? Vector3.UnitY : Vector3.UnitX;
            Vector3 aside = Vector3.Normalize(Vector3.Cross(along, upright));
            return new Axes(along, Vector3.Cross(aside, along), aside);
        }

        public Vector3 Find(Vector2 sides)
        {
            return (Up * sides.X) + (Aside * sides.Y);
        }
    }
}
