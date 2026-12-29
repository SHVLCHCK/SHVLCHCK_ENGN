// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Builds an old yard after the rain. Its water stands in the dips between the stones, at one height.</summary>
internal static class PuddleShape
{
    /// <summary>How far the ground with dips reaches to each side. Around it, the yard is flat.</summary>
    private const float HalfSize = 6.5f;
    private const float CornerDistance = 0.08f;
    private const float YardSize = 40f;

    /// <summary>How many units the eight stones of the picture cover.</summary>
    private const float PictureSize = 1.15f;

    /// <summary>How deep the deepest dip is.</summary>
    private const float Deepest = 0.075f;

    private static readonly Color Cobble = new(0.78f, 0.74f, 0.69f);
    private static readonly Color WetCobble = new(0.47f, 0.44f, 0.41f);
    private static readonly Color Wood = new(0.5f, 0.35f, 0.23f);
    private static readonly Color DarkWood = new(0.3f, 0.21f, 0.15f);
    private static readonly Color Iron = new(0.2f, 0.21f, 0.23f);
    private static readonly Color Clay = new(0.7f, 0.36f, 0.24f);
    private static readonly Color Leaves = new(0.32f, 0.5f, 0.22f);

    public static WaterPlaceShape Create(float waterHeight)
    {
        const float DeepEnough = 0.002f;
        Vector2 reach = new(HalfSize);
        return new WaterPlaceShape
        {
            Ground = CreateGround(waterHeight),
            GroundPicture = GroundPicture.PaintCobbles(),
            Things = [CreateThings()],
            Water = WaterPlaceShape.CreateSheet(reach),
            IsWater = place => FindGround(place) < waterHeight - DeepEnough,
            Corner = -reach,
            Size = reach * 2f,
        };
    }

    /// <summary>Gives the height of the ground at an X and Z. It is never above 0.</summary>
    internal static float FindGround(Vector2 place)
    {
        const float DipSize = 0.42f;
        const float DipsBegin = 0.46f;
        float toEdge = HalfSize - MathF.Max(MathF.Abs(place.X), MathF.Abs(place.Y));

        // There is always a large puddle in the middle.
        float middle = 0.34f * HeightNoise.Smooth(1f - (place.Length() / 2.1f));
        float dip = HeightNoise.FindRough((place * DipSize) + new Vector2(6.3f, 2.8f)) + middle - DipsBegin;
        return -Deepest * HeightNoise.Smooth(dip / 0.4f) * HeightNoise.Smooth(toEdge);
    }

    private static MeshData CreateGround(float waterHeight)
    {
        int cornersPerSide = (int)MathF.Round(HalfSize * 2f / CornerDistance) + 1;
        List<MeshVertex> vertices = [];
        List<int> corners = [];

        for (int row = 0; row < cornersPerSide; row++)
        {
            for (int column = 0; column < cornersPerSide; column++)
            {
                Vector2 place = new Vector2(column, row) * (HalfSize * 2f / (cornersPerSide - 1)) - new Vector2(HalfSize);
                float height = FindGround(place);

                // Stones are dark where the water was a little higher before.
                float wet = 1f - HeightNoise.Smooth((height - waterHeight) / -waterHeight);
                float dirt = 0.85f + (0.15f * HeightNoise.FindRough(place * 1.3f));
                Color color = Color.Blend(Color.Black, Color.Blend(Cobble, WetCobble, 0.25f + (0.75f * wet)), dirt);
                vertices.Add(new MeshVertex(new Vector3(place.X, height, place.Y), place / PictureSize, color));

                if (row > 0 && column > 0)
                {
                    int here = vertices.Count - 1;
                    int above = here - cornersPerSide;
                    corners.AddRange([above - 1, here - 1, here, above - 1, here, above]);
                }
            }
        }

        AddAround(vertices, corners);
        return new MeshData([.. vertices], [.. corners]);
    }

    /// <summary>Adds the flat ground on all four sides.</summary>
    private static void AddAround(List<MeshVertex> vertices, List<int> corners)
    {
        AddSide(new Vector2(-YardSize, -YardSize), new Vector2(YardSize, -HalfSize));
        AddSide(new Vector2(-YardSize, HalfSize), new Vector2(YardSize, YardSize));
        AddSide(new Vector2(-YardSize, -HalfSize), new Vector2(-HalfSize, HalfSize));
        AddSide(new Vector2(HalfSize, -HalfSize), new Vector2(YardSize, HalfSize));

        void AddSide(Vector2 from, Vector2 to)
        {
            int first = vertices.Count;
            Color color = Color.Blend(Color.Black, Color.Blend(Cobble, WetCobble, 0.25f), 0.925f);

            foreach (Vector2 place in (ReadOnlySpan<Vector2>)[new(from.X, to.Y), to, new(to.X, from.Y), from])
            {
                vertices.Add(new MeshVertex(new Vector3(place.X, 0f, place.Y), place / PictureSize, color));
            }

            corners.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }
    }

    private static MeshData CreateThings()
    {
        RandomNumbers random = new(seed: 882);
        ShapeBuilder shape = new();
        AddBarrel(shape, new Vector2(-2.9f, -3.6f));
        AddBarrel(shape, new Vector2(-3.7f, -3.2f));
        AddCrate(shape, new Vector3(3.1f, 0f, -3.5f), 0.8f, degrees: 12f);
        AddCrate(shape, new Vector3(4f, 0f, -3.3f), 0.7f, degrees: -20f);
        AddCrate(shape, new Vector3(3.3f, 0.8f, -3.5f), 0.55f, degrees: 31f);
        AddPlant(shape, new Vector2(-4.4f, 1.2f), random);
        AddPlant(shape, new Vector2(4.6f, 1.6f), random);
        AddPlant(shape, new Vector2(1.2f, 4.7f), random);
        AddBench(shape, new Vector2(-1.6f, 5f));
        return shape.CreateMesh();
    }

    private static void AddBarrel(ShapeBuilder shape, Vector2 place)
    {
        const float Height = 0.95f;
        const float Radius = 0.3f;
        const float Belly = 0.37f;
        Vector3 foot = new(place.X, 0f, place.Y);
        Vector3 up = Vector3.UnitY * Height;
        shape.AddCone(foot, foot + (up * 0.5f), Radius, Belly, Wood, sides: 12);
        shape.AddCone(foot + (up * 0.5f), foot + up, Belly, Radius, Wood, sides: 12);

        foreach (float share in (ReadOnlySpan<float>)[0.14f, 0.36f, 0.64f, 0.86f])
        {
            float radius = float.Lerp(Belly, Radius, MathF.Abs((share * 2f) - 1f)) + 0.012f;
            shape.AddBar(foot + (up * (share - 0.03f)), foot + (up * (share + 0.03f)), radius, Iron, sides: 12);
        }
    }

    private static void AddCrate(ShapeBuilder shape, Vector3 foot, float size, float degrees)
    {
        shape.Place = Matrix4x4.CreateRotationY(float.DegreesToRadians(degrees)) * Matrix4x4.CreateTranslation(foot);
        shape.AddBox(new Vector3(0f, size / 2f, 0f), new Vector3(size * 0.94f), Wood);
        float frame = size * 0.12f;

        foreach (float x in (ReadOnlySpan<float>)[-0.5f, 0.5f])
        {
            foreach (float other in (ReadOnlySpan<float>)[-0.5f, 0.5f])
            {
                float middle = size - frame;
                shape.AddBox(new Vector3(x * middle, size / 2f, other * middle), new Vector3(frame, size, frame), DarkWood);
                shape.AddBox(new Vector3(0f, (size / 2f) + (x * middle), other * middle), new Vector3(size, frame, frame), DarkWood);
                shape.AddBox(new Vector3(other * middle, (size / 2f) + (x * middle), 0f), new Vector3(frame, frame, size), DarkWood);
            }
        }

        shape.Place = Matrix4x4.Identity;
    }

    private static void AddPlant(ShapeBuilder shape, Vector2 place, RandomNumbers random)
    {
        Vector3 foot = new(place.X, 0f, place.Y);
        shape.AddCone(foot, foot + new Vector3(0f, 0.5f, 0f), 0.24f, 0.36f, Clay, sides: 12);
        shape.Place = Matrix4x4.CreateTranslation(place.X, 0.35f, place.Y);
        PlantShapes.AddRoundTree(shape, height: 1.5f, width: 1.1f, Color.Blend(Leaves, Color.Black, random.NextFloat(0f, 0.25f)), random);
        shape.Place = Matrix4x4.Identity;
    }

    private static void AddBench(ShapeBuilder shape, Vector2 place)
    {
        shape.Place = Matrix4x4.CreateTranslation(place.X, 0f, place.Y);

        for (int board = 0; board < 3; board++)
        {
            shape.AddBox(new Vector3(0f, 0.45f, (board - 1) * 0.15f), new Vector3(1.7f, 0.04f, 0.13f), Wood);
            shape.AddBox(new Vector3(0f, 0.62f + (board * 0.15f), 0.27f), new Vector3(1.7f, 0.12f, 0.04f), Wood);
        }

        foreach (float x in (ReadOnlySpan<float>)[-0.7f, 0.7f])
        {
            shape.AddBox(new Vector3(x, 0.22f, 0f), new Vector3(0.07f, 0.44f, 0.42f), Iron);
            shape.AddBox(new Vector3(x, 0.5f, 0.31f), new Vector3(0.07f, 1f, 0.05f), Iron);
        }

        shape.Place = Matrix4x4.Identity;
    }
}
