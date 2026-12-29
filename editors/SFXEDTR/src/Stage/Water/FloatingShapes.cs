// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Floating;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Something that floats: what it looks like, how it moves, and where it begins.</summary>
internal sealed record FloatingPlan
{
    public required MeshData Mesh { get; init; }

    public required BodyShape Body { get; init; }

    public required FloatShape Room { get; init; }

    /// <summary>How heavy it is compared with water.</summary>
    public required float Density { get; init; }

    /// <summary>Where its middle is at first.</summary>
    public Vector3 Start { get; init; }

    /// <summary>How far it is turned at first, seen from above.</summary>
    public float Degrees { get; init; }

    /// <summary>How far it can go from its beginning before its anchor holds it, or null when it swims where it wants.</summary>
    public float? AnchorLength { get; init; }

    /// <summary>Where the chain of the anchor is fixed, seen from its middle.</summary>
    public Vector3 Hook { get; init; }
}

/// <summary>Builds what floats: a ball, a log, a buoy and a small boat.</summary>
internal static class FloatingShapes
{
    public const float BallRadius = 0.26f;

    private static readonly Color Red = new(0.85f, 0.2f, 0.13f);
    private static readonly Color White = new(0.95f, 0.94f, 0.9f);
    private static readonly Color Dark = new(0.16f, 0.17f, 0.2f);
    private static readonly Color Wood = new(0.62f, 0.44f, 0.27f);
    private static readonly Color Bark = new(0.36f, 0.26f, 0.18f);
    private static readonly Color Blue = new(0.13f, 0.32f, 0.5f);

    /// <summary>A ball with stripes, on which one sees how it turns.</summary>
    public static FloatingPlan CreateBall()
    {
        ShapeBuilder shape = new();
        AddStripedBall(shape);
        return new FloatingPlan
        {
            Mesh = shape.CreateMesh(),
            Body = new BodyShape { Mass = 4f, Size = new Vector3(BallRadius * 2f), Balls = [new BodyBall(Vector3.Zero, BallRadius)] },
            Room = FloatShape.CreateBall(BallRadius),
            Density = 0.3f,
        };
    }

    /// <summary>A log that lies along X.</summary>
    public static FloatingPlan CreateLog(float length, float radius, RandomNumbers random)
    {
        const float Mass = 30f;
        const int Balls = 5;
        ShapeBuilder shape = new();
        Vector3 end = new(length / 2f, 0f, 0f);
        Color color = Color.Blend(Bark, Wood, random.NextFloat(0f, 0.35f));
        shape.AddCone(-end, end, radius, radius * 0.88f, color, sides: 10);
        shape.AddCone(end * 1.002f, end * 1.012f, radius * 0.8f, radius * 0.78f, Wood, sides: 10, isRound: false);
        shape.AddCone(-end * 1.012f, -end * 1.002f, radius * 0.9f, radius * 0.92f, Wood, sides: 10, isRound: false);
        shape.AddBar(new Vector3(length * 0.14f, 0f, 0f), new Vector3(length * 0.2f, radius * 1.7f, radius * 0.6f), radius * 0.3f, color);
        float reach = (length / 2f) - radius;
        return new FloatingPlan
        {
            Mesh = shape.CreateMesh(),
            Body = new BodyShape
            {
                Mass = Mass,
                Size = new Vector3(length, radius * 2f, radius * 2f),
                Balls = [.. Enumerable.Range(0, Balls).Select(ball => new BodyBall(new Vector3(((ball / (Balls - 1f)) - 0.5f) * 2f * reach, 0f, 0f), radius))],
                Bars = [new BodyBar(new Vector3(-reach, 0f, 0f), new Vector3(reach, 0f, 0f), radius)],
                Roughness = 0.4f,
            },
            Room = FloatShape.CreateBar(length, radius),
            Density = 0.62f,
        };
    }

    /// <summary>A buoy with a light on a frame. Its weight is far down, so it always stands up again.</summary>
    public static FloatingPlan CreateBuoy()
    {
        const float Radius = 0.62f;
        const float Lowest = 0.1f;
        const float Deck = 0.75f;
        const float Top = 2f;
        ShapeBuilder shape = new();
        shape.AddCone(new Vector3(0f, -0.35f, 0f), new Vector3(0f, Lowest, 0f), 0.2f, Radius * 0.8f, Dark, sides: 16);
        shape.AddCone(new Vector3(0f, Lowest, 0f), new Vector3(0f, Lowest + 0.12f, 0f), Radius * 0.8f, Radius, Red, sides: 16);
        shape.AddCone(new Vector3(0f, Lowest + 0.12f, 0f), new Vector3(0f, Deck, 0f), Radius, Radius, Red, sides: 16);

        for (int post = 0; post < 4; post++)
        {
            (float sine, float cosine) = MathF.SinCos((post + 0.5f) * MathF.Tau / 4f);
            shape.AddBar(new Vector3(sine * 0.42f, Deck, cosine * 0.42f), new Vector3(sine * 0.13f, Top, cosine * 0.13f), 0.035f, White);
        }

        shape.AddCone(new Vector3(0f, 1.2f, 0f), new Vector3(0f, 1.5f, 0f), 0.3f, 0.25f, White, sides: 12);
        shape.AddCone(new Vector3(0f, Top, 0f), new Vector3(0f, Top + 0.08f, 0f), 0.2f, 0.2f, Dark, sides: 12);
        shape.AddBall(new Vector3(0f, Top + 0.17f, 0f), new Vector3(0.12f), new Color(1f, 0.75f, 0.2f), new Color(1f, 0.92f, 0.5f), sides: 10);
        return new FloatingPlan
        {
            Mesh = shape.CreateMesh(),
            Body = new BodyShape
            {
                Mass = 260f, Size = new Vector3(1.2f, 1.6f, 1.2f), Balls = [new BodyBall(new Vector3(0f, 0.4f, 0f), Radius), new BodyBall(new Vector3(0f, 1.6f, 0f), 0.25f)],
            },
            Room = FloatShape.CreateBox(new Vector3(Radius * 1.75f, Deck - Lowest + 0.1f, Radius * 1.75f), new Vector3(0f, (Deck + Lowest) / 2f, 0f)),
            Density = 0.45f,
            Hook = new Vector3(0f, -0.35f, 0f),
        };
    }

    /// <summary>A small fishing boat, whose bow points along X. It has a deck, so that the sea is never seen inside of it.</summary>
    public static FloatingPlan CreateBoat()
    {
        const float DeckHeight = 0.5f;
        ShapeBuilder shape = new();
        AddHull(shape);
        shape.AddBox(new Vector3(-0.35f, DeckHeight + 0.55f, 0f), new Vector3(1.15f, 1.1f, 0.95f), White);
        shape.AddBox(new Vector3(-0.35f, DeckHeight + 1.14f, 0f), new Vector3(1.4f, 0.09f, 1.15f), Blue);
        shape.AddBox(new Vector3(0.235f, DeckHeight + 0.74f, 0f), new Vector3(0.03f, 0.4f, 0.72f), Dark);

        foreach (float side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            shape.AddBox(new Vector3(-0.32f, DeckHeight + 0.74f, side * 0.48f), new Vector3(0.7f, 0.38f, 0.03f), Dark);
        }

        shape.AddBar(new Vector3(-1.15f, DeckHeight, 0f), new Vector3(-1.15f, 3f, 0f), 0.04f, Wood, sides: 8);
        shape.AddBar(new Vector3(-1.15f, 1.35f, 0f), new Vector3(-2.35f, 2.2f, 0f), 0.03f, Wood, sides: 8);
        shape.AddBar(new Vector3(-1.15f, 2.95f, 0f), new Vector3(2.25f, 0.98f, 0f), 0.012f, Dark, sides: 4);
        AddFlag(shape, new Vector3(-1.15f, 2.98f, 0f));
        return new FloatingPlan
        {
            Mesh = shape.CreateMesh(),
            Body = new BodyShape
            {
                Mass = 900f,
                Size = new Vector3(4.2f, 1.3f, 1.7f),
                Balls = [new BodyBall(new Vector3(-1.5f, 0.2f, 0f), 0.55f), new BodyBall(new Vector3(0f, 0.2f, 0f), 0.65f), new BodyBall(new Vector3(1.4f, 0.3f, 0f), 0.45f)],
            },
            Room = FloatShape.Combine(
                FloatShape.CreateBox(new Vector3(3f, 0.8f, 1.35f), new Vector3(-0.45f, 0.2f, 0f)),
                FloatShape.CreateBox(new Vector3(1.1f, 0.8f, 0.6f), new Vector3(1.6f, 0.35f, 0f))),
            Density = 0.42f,
            Hook = new Vector3(2.1f, 0.1f, 0f),
        };
    }

    private static void AddFlag(ShapeBuilder shape, Vector3 top)
    {
        Vector3 bottom = top - new Vector3(0f, 0.34f, 0f);
        Vector3 end = top + new Vector3(-0.6f, -0.17f, 0.1f);
        shape.AddTriangle(top, bottom, end, Red);
        shape.AddTriangle(top, end, bottom, Red);
    }

    /// <summary>Joins cuts through the hull from the back to the bow: a white stripe above, and red below the water.</summary>
    private static void AddHull(ShapeBuilder shape)
    {
        (float X, float HalfWidth, float Top, float Keel)[] cuts =
        [
            (-2f, 0.6f, 0.62f, -0.12f), (-1.2f, 0.76f, 0.58f, -0.28f), (0f, 0.8f, 0.6f, -0.32f), (1f, 0.62f, 0.7f, -0.28f),
            (1.7f, 0.34f, 0.84f, -0.12f), (2.25f, 0.04f, 1f, 0.2f),
        ];

        for (int cut = 0; cut + 1 < cuts.Length; cut++)
        {
            bool isEnd = cut == 0 || cut + 2 == cuts.Length;
            shape.AddTube(FindCut(cuts[cut], 0.62f, 1f), FindCut(cuts[cut + 1], 0.62f, 1f), White, hasEnds: isEnd);
            shape.AddTube(FindCut(cuts[cut], 0.3f, 0.62f), FindCut(cuts[cut + 1], 0.3f, 0.62f), Blue, hasEnds: isEnd);
            shape.AddTube(FindCut(cuts[cut], 0f, 0.3f), FindCut(cuts[cut + 1], 0f, 0.3f), Red, hasEnds: isEnd);
        }
    }

    /// <summary>Gives four corners of a cut, from one part of its height to another. Seen from the bow, they run counterclockwise.</summary>
    private static Vector3[] FindCut((float X, float HalfWidth, float Top, float Keel) cut, float from, float to)
    {
        (float low, float lowWidth) = FindEdge(from);
        (float high, float highWidth) = FindEdge(to);
        return [new(cut.X, high, -highWidth), new(cut.X, high, highWidth), new(cut.X, low, lowWidth), new(cut.X, low, -lowWidth)];

        (float Height, float Width) FindEdge(float share)
        {
            return (float.Lerp(cut.Keel, cut.Top, share), cut.HalfWidth * MathF.Pow(MathF.Max(share, 0.004f), 0.45f));
        }
    }

    private static void AddStripedBall(ShapeBuilder shape)
    {
        const int Sides = 24;
        const int Rings = 12;
        const int StripeWidth = 4;

        for (int ring = 0; ring < Rings; ring++)
        {
            for (int side = 0; side < Sides; side++)
            {
                Color color = side / StripeWidth % 2 == 0 ? Red : White;
                Vector3 low = FindOnBall(ring, side);
                Vector3 lowNext = FindOnBall(ring, side + 1);
                Vector3 high = FindOnBall(ring + 1, side);
                Vector3 highNext = FindOnBall(ring + 1, side + 1);

                if (ring > 0)
                {
                    shape.AddTriangle(low, lowNext, highNext, color);
                }

                if (ring + 1 < Rings)
                {
                    shape.AddTriangle(low, highNext, high, color);
                }
            }
        }

        static Vector3 FindOnBall(int ring, int side)
        {
            (float up, float around) = MathF.SinCos((((float)ring / Rings) - 0.5f) * MathF.PI);
            (float sine, float cosine) = MathF.SinCos(side * MathF.Tau / Sides);
            return new Vector3(sine * around, up, cosine * around) * BallRadius;
        }
    }
}
