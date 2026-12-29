// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Builds a garden with a swimming pool. Its ground is at height 0, and its water a little below.</summary>
internal static class PoolShape
{
    private const float HalfLength = 4.6f;
    private const float HalfWidth = 2.5f;
    private const float ShallowDepth = 1f;
    private const float DeepDepth = 2.3f;
    private const float TerraceLength = 12f;
    private const float TerraceWidth = 9f;
    private const float GardenSize = 90f;

    /// <summary>How many units the four small tiles of the picture cover in the pool, and the four stones on the terrace.</summary>
    private const float SmallTiles = 0.8f;
    private const float LargeTiles = 3.2f;

    private static readonly Color PoolTile = new(0.8f, 0.93f, 0.96f);
    private static readonly Color BandTile = new(0.16f, 0.42f, 0.66f);
    private static readonly Color Stone = new(0.86f, 0.79f, 0.69f);
    private static readonly Color EdgeStone = new(0.93f, 0.9f, 0.84f);
    private static readonly Color Lawn = new(0.4f, 0.56f, 0.25f);
    private static readonly Color Hedge = new(0.2f, 0.37f, 0.17f);
    private static readonly Color Metal = new(0.8f, 0.82f, 0.85f);
    private static readonly Color Wood = new(0.62f, 0.45f, 0.3f);
    private static readonly Color Cloth = new(0.95f, 0.95f, 0.92f);
    private static readonly Color RedCloth = new(0.82f, 0.25f, 0.2f);
    private static readonly Color Wall = new(0.95f, 0.92f, 0.87f);
    private static readonly Color Glass = new(0.2f, 0.29f, 0.36f);

    public static WaterPlaceShape Create(float waterHeight)
    {
        Vector2 reach = new(HalfLength, HalfWidth);
        return new WaterPlaceShape
        {
            Ground = CreateGround(waterHeight),
            GroundPicture = GroundPicture.PaintTiles(),
            Things = [CreateThings()],
            Water = WaterPlaceShape.CreateSheet(reach),
            IsWater = place => MathF.Abs(place.X) < HalfLength && MathF.Abs(place.Y) < HalfWidth,
            Corner = -reach,
            Size = reach * 2f,
        };
    }

    private static MeshData CreateGround(float waterHeight)
    {
        ShapeBuilder shape = new() { PictureSize = SmallTiles };
        AddBasin(shape, waterHeight);
        shape.PictureSize = LargeTiles;
        AddFrame(shape, new Vector2(HalfLength, HalfWidth), new Vector2(TerraceLength, TerraceWidth), Stone);
        shape.PictureSize = null;
        AddFrame(shape, new Vector2(TerraceLength, TerraceWidth), new Vector2(GardenSize), Lawn);
        return shape.CreateMesh();
    }

    /// <summary>The ground of the pool slopes down from left to right. Around its upper edge runs a band of blue tiles.</summary>
    private static void AddBasin(ShapeBuilder shape, float waterHeight)
    {
        const float BandHeight = 0.3f;
        float band = waterHeight - (BandHeight / 2f);
        Vector3[] top =
        [
            new(-HalfLength, 0f, HalfWidth), new(HalfLength, 0f, HalfWidth), new(HalfLength, 0f, -HalfWidth), new(-HalfLength, 0f, -HalfWidth),
        ];
        Vector3[] bottom = [.. top.Select(corner => corner with { Y = corner.X < 0f ? -ShallowDepth : -DeepDepth })];
        shape.AddQuad(bottom[0], bottom[1], bottom[2], bottom[3], PoolTile);

        for (int side = 0; side < top.Length; side++)
        {
            int next = (side + 1) % top.Length;
            AddWall(shape, top[side], top[next], 0f, band, BandTile);
            shape.AddQuad(top[side] with { Y = band }, top[next] with { Y = band }, bottom[next], bottom[side], PoolTile);
        }

        // Three wide steps lead into the shallow end.
        const int Steps = 3;

        for (int step = 0; step < Steps; step++)
        {
            float height = ShallowDepth * (Steps - step) / (Steps + 1f);
            float length = 0.38f * (step + 1);
            shape.AddBox(new Vector3(-HalfLength + (length / 2f), height - ShallowDepth - (height / 2f), 0f), new Vector3(length, height, HalfWidth * 2f), PoolTile);
        }
    }

    /// <summary>A wall that is seen from the inside of the pool.</summary>
    private static void AddWall(ShapeBuilder shape, Vector3 first, Vector3 second, float top, float bottom, Color color)
    {
        shape.AddQuad(first with { Y = top }, second with { Y = top }, second with { Y = bottom }, first with { Y = bottom }, color);
    }

    /// <summary>Flat ground around an opening.</summary>
    private static void AddFrame(ShapeBuilder shape, Vector2 inner, Vector2 outer, Color color)
    {
        AddGround(new Vector2(-outer.X, -outer.Y), new Vector2(outer.X, -inner.Y));
        AddGround(new Vector2(-outer.X, inner.Y), new Vector2(outer.X, outer.Y));
        AddGround(new Vector2(-outer.X, -inner.Y), new Vector2(-inner.X, inner.Y));
        AddGround(new Vector2(inner.X, -inner.Y), new Vector2(outer.X, inner.Y));

        void AddGround(Vector2 from, Vector2 to)
        {
            shape.AddQuad(new Vector3(from.X, 0f, to.Y), new Vector3(to.X, 0f, to.Y), new Vector3(to.X, 0f, from.Y), new Vector3(from.X, 0f, from.Y), color);
        }
    }

    private static MeshData CreateThings()
    {
        RandomNumbers random = new(seed: 881);
        ShapeBuilder shape = new();
        AddEdge(shape);
        AddLadder(shape);
        AddLounger(shape, new Vector2(-2.6f, -5.6f), degrees: 172f);
        AddLounger(shape, new Vector2(-0.8f, -5.7f), degrees: 184f);
        AddParasol(shape, new Vector2(-1.7f, -6.6f));
        AddHedgeAndTrees(shape, random);
        AddHouse(shape);
        return shape.CreateMesh();
    }

    private static void AddEdge(ShapeBuilder shape)
    {
        const float Width = 0.34f;
        const float Height = 0.05f;
        const float OverWater = 0.03f;
        float x = HalfLength + (Width / 2f) - OverWater;
        float z = HalfWidth + (Width / 2f) - OverWater;

        foreach (float side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            shape.AddBox(new Vector3(0f, Height / 2f, side * z), new Vector3((HalfLength + Width - OverWater) * 2f, Height, Width), EdgeStone);
            shape.AddBox(new Vector3(side * x, Height / 2f, 0f), new Vector3(Width, Height, (HalfWidth - OverWater) * 2f), EdgeStone);
        }
    }

    /// <summary>Two bent bars with steps, at the deep end.</summary>
    private static void AddLadder(ShapeBuilder shape)
    {
        const float X = HalfLength - 0.12f;
        const float Radius = 0.025f;
        const float Lowest = -1.15f;
        const float Highest = 0.75f;

        foreach (float z in (ReadOnlySpan<float>)[-0.25f, 0.25f])
        {
            shape.AddBar(new Vector3(X, Lowest, z), new Vector3(X, Highest, z), Radius, Metal, sides: 8);
            shape.AddBar(new Vector3(X, Highest, z), new Vector3(X + 0.6f, Highest, z), Radius, Metal, sides: 8);
            shape.AddBar(new Vector3(X + 0.6f, Highest, z), new Vector3(X + 0.6f, 0f, z), Radius, Metal, sides: 8);
        }

        for (float height = Lowest + 0.1f; height < -0.1f; height += 0.28f)
        {
            shape.AddBox(new Vector3(X, height, 0f), new Vector3(0.08f, 0.03f, 0.5f), Metal);
        }
    }

    private static void AddLounger(ShapeBuilder shape, Vector2 place, float degrees)
    {
        shape.Place = Matrix4x4.CreateRotationY(float.DegreesToRadians(degrees)) * Matrix4x4.CreateTranslation(place.X, 0f, place.Y);
        shape.AddBox(new Vector3(0f, 0.28f, -0.3f), new Vector3(0.68f, 0.07f, 1.3f), Wood);
        shape.AddBox(new Vector3(0f, 0.35f, -0.3f), new Vector3(0.6f, 0.08f, 1.28f), Cloth);

        foreach (float x in (ReadOnlySpan<float>)[-0.28f, 0.28f])
        {
            shape.AddBox(new Vector3(x, 0.13f, -0.8f), new Vector3(0.06f, 0.26f, 0.06f), Wood);
            shape.AddBox(new Vector3(x, 0.13f, 0.3f), new Vector3(0.06f, 0.26f, 0.06f), Wood);
        }

        shape.Place = Matrix4x4.CreateTranslation(0f, 0f, 0.36f) * Matrix4x4.CreateRotationX(-0.75f) * Matrix4x4.CreateTranslation(0f, 0.32f, 0.32f) * shape.Place;
        shape.AddBox(Vector3.Zero, new Vector3(0.68f, 0.07f, 0.74f), Wood);
        shape.AddBox(new Vector3(0f, 0.07f, 0f), new Vector3(0.6f, 0.08f, 0.72f), Cloth);
        shape.Place = Matrix4x4.Identity;
    }

    private static void AddParasol(ShapeBuilder shape, Vector2 place)
    {
        const int Sides = 8;
        const float Radius = 1.6f;
        Vector3 top = new(place.X, 2.7f, place.Y);
        shape.AddBar(new Vector3(place.X, 0f, place.Y), top, 0.035f, Wood, sides: 8);

        for (int side = 0; side < Sides; side++)
        {
            Vector3 from = FindRim(side);
            Vector3 to = FindRim(side + 1);
            Color color = side % 2 == 0 ? RedCloth : Cloth;
            shape.AddTriangle(top, from, to, color);
            shape.AddTriangle(top, to, from, color);
        }

        Vector3 FindRim(int side)
        {
            (float sine, float cosine) = MathF.SinCos(side * MathF.Tau / Sides);
            return new Vector3(place.X + (sine * Radius), 2.15f, place.Y + (cosine * Radius));
        }
    }

    private static void AddHedgeAndTrees(ShapeBuilder shape, RandomNumbers random)
    {
        const float Beyond = 1.2f;
        const float Height = 1.5f;
        float x = TerraceLength + Beyond;
        float z = TerraceWidth + Beyond;
        shape.AddBox(new Vector3(0f, Height / 2f, z), new Vector3(x * 2f, Height, 0.9f), Hedge);
        shape.AddBox(new Vector3(-x, Height / 2f, 0f), new Vector3(0.9f, Height, z * 2f), Hedge);
        shape.AddBox(new Vector3(x, Height / 2f, 0f), new Vector3(0.9f, Height, z * 2f), Hedge);
        const int Trees = 26;

        for (int tree = 0; tree < Trees; tree++)
        {
            float angle = (tree + random.NextFloat(0f, 0.8f)) * MathF.Tau / Trees;
            float distance = random.NextFloat(22f, 34f);
            (float sine, float cosine) = MathF.SinCos(angle);
            shape.Place = Matrix4x4.CreateTranslation(sine * distance, 0f, cosine * distance);
            float height = random.NextFloat(5f, 9f);
            PlantShapes.AddRoundTree(shape, height, height * 0.75f, Color.Blend(Lawn, Hedge, random.NextFloat(0.1f, 0.8f)), random);
        }

        shape.Place = Matrix4x4.Identity;
    }

    /// <summary>A flat white house with large windows behind the terrace.</summary>
    private static void AddHouse(ShapeBuilder shape)
    {
        const float Front = -TerraceWidth - 1f;
        shape.AddBox(new Vector3(1.5f, 1.6f, Front - 3f), new Vector3(15f, 3.2f, 6f), Wall);
        shape.AddBox(new Vector3(1.5f, 3.3f, Front - 2.6f), new Vector3(16f, 0.22f, 7.4f), Stone);
        shape.AddBox(new Vector3(4.5f, 4.7f, Front - 3.6f), new Vector3(7f, 2.7f, 4.6f), Wall);
        shape.AddBox(new Vector3(4.5f, 6.12f, Front - 3.6f), new Vector3(7.6f, 0.18f, 5.2f), Stone);

        foreach (float x in (ReadOnlySpan<float>)[-3.6f, -0.9f, 1.8f, 4.5f, 7.2f])
        {
            shape.AddBox(new Vector3(x, 1.35f, Front), new Vector3(2.3f, 2.5f, 0.06f), Metal);
            shape.AddBox(new Vector3(x, 1.35f, Front + 0.02f), new Vector3(2.14f, 2.34f, 0.06f), Glass);
        }

        foreach (float x in (ReadOnlySpan<float>)[2.6f, 6.4f])
        {
            shape.AddBox(new Vector3(x, 4.8f, Front - 1.3f), new Vector3(2.1f, 1.4f, 0.06f), Glass);
        }
    }
}
