// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Builds trees and rocks for the places with water. The shapes are copies from the game Roadworks.</summary>
internal static class PlantShapes
{
    /// <summary>How deep plants go into the ground, so that no gap shows on a slope.</summary>
    private const float Depth = 1f;

    /// <summary>How much darker leaves are at the bottom, where less light comes to them.</summary>
    private const float Shade = 0.38f;

    private static readonly Color TrunkColor = new(0.34f, 0.24f, 0.17f);

    public static void AddRoundTree(ShapeBuilder shape, float height, float width, Color color, RandomNumbers random)
    {
        float half = width / 2f;
        float thickness = width * 0.055f;
        shape.AddCone(new Vector3(0f, -Depth, 0f), new Vector3(0f, height * 0.5f, 0f), thickness * 1.3f, thickness, TrunkColor, 6);
        float turn = random.NextFloat(0f, MathF.Tau);
        const int Parts = 3;

        for (int part = 0; part < Parts; part++)
        {
            (float sine, float cosine) = MathF.SinCos(turn + (part * MathF.Tau / Parts));
            Vector3 middle = new(cosine * half * 0.42f, height * random.NextFloat(0.48f, 0.58f), sine * half * 0.42f);
            shape.AddBar(new Vector3(0f, height * 0.3f, 0f), middle, thickness * 0.5f, TrunkColor, sides: 4);
            AddLeaves(shape, middle, new Vector3(half * 0.6f, height * 0.21f, half * 0.6f), color, random);
        }

        AddLeaves(shape, new Vector3(0f, height * 0.75f, 0f), new Vector3(half * 0.66f, height * 0.25f, half * 0.66f), color, random);
    }

    /// <summary>Adds a few blades of grass.</summary>
    public static void AddGrass(ShapeBuilder shape, Vector3 root, Color color, RandomNumbers random)
    {
        const int Blades = 4;
        const float HalfWidth = 0.022f;

        for (int blade = 0; blade < Blades; blade++)
        {
            (float sine, float cosine) = MathF.SinCos(random.NextFloat(0f, MathF.Tau));
            Vector3 foot = root + new Vector3(random.NextFloat(-0.12f, 0.12f), -0.03f, random.NextFloat(-0.12f, 0.12f));
            Vector3 toSide = new(cosine * HalfWidth, 0f, sine * HalfWidth);
            Vector3 tip = foot + new Vector3(random.NextFloat(-0.1f, 0.1f), random.NextFloat(0.13f, 0.32f), random.NextFloat(-0.1f, 0.1f));
            Color shade = Darken(color, random.NextFloat(0f, 0.22f));
            shape.AddTriangle(foot - toSide, foot + toSide, tip, shade);
            shape.AddTriangle(foot + toSide, foot - toSide, tip, shade);
        }
    }

    public static void AddPine(ShapeBuilder shape, float height, float width, Color color, RandomNumbers random)
    {
        const int Layers = 4;
        Matrix4x4 place = shape.Place;
        float half = width / 2f;
        shape.AddCone(new Vector3(0f, -Depth, 0f), new Vector3(0f, height * 0.3f, 0f), half * 0.17f, half * 0.12f, TrunkColor, 6);

        for (int layer = 0; layer < Layers; layer++)
        {
            float share = (float)layer / Layers;
            float bottom = height * (0.14f + (share * 0.68f));
            float radius = half * (1f - (share * 0.72f)) * random.NextFloat(0.92f, 1.08f);
            Color layerColor = Darken(color, Shade * 0.7f * (1f - share));
            shape.Place = Matrix4x4.CreateRotationY(random.NextFloat(0f, 1f)) * place;
            shape.AddCone(
                new Vector3(0f, bottom, 0f),
                new Vector3(0f, MathF.Min(bottom + (height * 0.38f), height), 0f),
                radius,
                0f,
                layerColor,
                sides: 8,
                isRound: false);
        }

        shape.Place = place;
    }

    public static void AddRock(ShapeBuilder shape, float height, float width, Color color, RandomNumbers random)
    {
        float half = width / 2f;
        shape.AddBall(
            new Vector3(0f, height * 0.25f, 0f),
            new Vector3(half, height * 0.78f, half * 0.8f),
            Darken(color, 0.25f),
            color,
            sides: 6,
            CreateBump(random, 0.22f));
    }

    private static Color Darken(Color color, float amount)
    {
        return Color.Blend(color, Color.Black, amount);
    }

    /// <summary>A bumpy ball of leaves, darker at the bottom.</summary>
    private static void AddLeaves(ShapeBuilder shape, Vector3 middle, Vector3 radii, Color color, RandomNumbers random)
    {
        shape.AddBall(middle, radii, Darken(color, Shade), color, sides: 8, CreateBump(random, 0.14f));
    }

    /// <summary>Moves corners in or out. The same direction always gives the same share, so no gap opens between two triangles.</summary>
    private static Func<Vector3, float> CreateBump(RandomNumbers random, float strength)
    {
        Vector3 turn = new(random.NextFloat(0f, 6f), random.NextFloat(0f, 6f), random.NextFloat(0f, 6f));
        return direction =>
            1f + (strength * MathF.Sin((direction.X * 5.1f) + turn.X) * MathF.Cos((direction.Z * 4.3f) + (direction.Y * 3.7f) + turn.Y))
            + (strength * 0.5f * MathF.Sin((direction.Y * 7.9f) + (direction.Z * 6.1f) + turn.Z));
    }
}
