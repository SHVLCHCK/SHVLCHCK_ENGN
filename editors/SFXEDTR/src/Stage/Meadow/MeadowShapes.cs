// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Builds what stands in a meadow and moves in the wind. A trunk and its leaves are two shapes, because only leaves tremble.</summary>
internal static class MeadowShapes
{
    /// <summary>How high a tree is before its copies get their own size.</summary>
    public const float TreeHeight = 6f;
    public const float BushHeight = 1.3f;

    /// <summary>How deep a trunk goes into the ground, so that no gap shows on a slope.</summary>
    private const float Depth = 0.5f;

    private const float TurnOfNext = 2.399963f;
    private static readonly Color BarkColor = new(0.36f, 0.27f, 0.19f);

    /// <summary>Makes a trunk with a few branches.</summary>
    public static MeshData CreateTrunk()
    {
        const int Branches = 5;
        ShapeBuilder shape = new();
        Vector3 fork = new(0f, TreeHeight * 0.42f, 0f);
        shape.AddCone(new Vector3(0f, -Depth, 0f), fork, 0.24f, 0.15f, BarkColor);
        shape.AddCone(fork, new Vector3(0f, TreeHeight * 0.8f, 0f), 0.15f, 0.05f, BarkColor, sides: 6);

        for (int branch = 0; branch < Branches; branch++)
        {
            (float sine, float cosine) = MathF.SinCos(branch * TurnOfNext);
            Vector3 from = new(0f, TreeHeight * float.Lerp(0.34f, 0.52f, branch / (Branches - 1f)), 0f);
            shape.AddCone(from, from + new Vector3(cosine * 1.2f, 1.15f, sine * 1.2f), 0.08f, 0.03f, BarkColor, sides: 5);
        }

        return shape.CreateMesh();
    }

    /// <summary>Makes the leaves of a tree. They are white, and each copy brings its color.</summary>
    public static MeshData CreateCrown()
    {
        const int Bunches = 11;
        ShapeBuilder shape = new();
        RandomNumbers random = new(5);

        for (int bunch = 0; bunch < Bunches; bunch++)
        {
            float share = (bunch + 0.5f) / Bunches;
            (float sine, float cosine) = MathF.SinCos(bunch * TurnOfNext);
            float reach = 1.45f * MathF.Sqrt(MathF.Sin(((share * 0.8f) + 0.12f) * MathF.PI)) * random.NextFloat(0.75f, 1f);
            Vector3 middle = new(cosine * reach, TreeHeight * float.Lerp(0.44f, 0.86f, share), sine * reach);
            AddBunch(shape, middle, random.NextFloat(0.85f, 1.15f), leaves: 260, leafLength: 0.3f, random);
        }

        return shape.CreateMesh();
    }

    /// <summary>Makes a bush of leaves from the ground up. It is white too.</summary>
    public static MeshData CreateBush()
    {
        const int Bunches = 5;
        ShapeBuilder shape = new();
        RandomNumbers random = new(9);

        for (int bunch = 0; bunch < Bunches; bunch++)
        {
            (float sine, float cosine) = MathF.SinCos(bunch * TurnOfNext);
            float reach = bunch == 0 ? 0f : 0.55f;
            Vector3 middle = new(cosine * reach, bunch == 0 ? 0.75f : random.NextFloat(0.36f, 0.5f), sine * reach);
            AddBunch(shape, middle, random.NextFloat(0.45f, 0.55f), leaves: 170, leafLength: 0.17f, random);
        }

        return shape.CreateMesh();
    }

    /// <summary>Paints a flag with three stripes and a round sign.</summary>
    public static Image PaintFlag(Color outside, Color middle)
    {
        const int Width = 192;
        const int Height = 128;
        Image image = new(Width, Height);

        for (int index = 0; index < Width * Height; index++)
        {
            Vector2 place = new((index % Width) + 0.5f, (index / Width) + 0.5f);
            bool isStripe = MathF.Abs((place.Y / Height) - 0.5f) < 1f / 6f;
            float fromSign = Vector2.Distance(place, new Vector2(Width * 0.34f, Height / 2f)) / Height;
            Color color = fromSign < 0.2f ? middle : fromSign < 0.26f || !isStripe ? outside : middle;
            image.SetPixel(index % Width, index / Width, color);
        }

        return image;
    }

    /// <summary>Adds a dark ball with many leaves around it, which take the light as if they were the ball.</summary>
    private static void AddBunch(ShapeBuilder shape, Vector3 middle, float radius, int leaves, float leafLength, RandomNumbers random)
    {
        const float CoreShare = 0.8f;
        const float Flatness = 0.8f;
        Vector3 radii = new(radius, radius * Flatness, radius);
        shape.AddBall(middle, radii * CoreShare, Gray(0.55f), Gray(0.86f), sides: 8);

        for (int leaf = 0; leaf < leaves; leaf++)
        {
            // All sides are equally likely, and none is beside its neighbor.
            float up = 1f - (2f * (leaf + 0.5f) / leaves);
            (float sine, float cosine) = MathF.SinCos((leaf * TurnOfNext) + random.NextFloat(-0.3f, 0.3f));
            float aside = MathF.Sqrt(1f - (up * up));
            Vector3 outward = new(aside * cosine, up, aside * sine);
            Vector3 root = middle + (outward * radii * random.NextFloat(CoreShare * 0.95f, 1f));
            Vector3 any = new(random.NextFloat(-1f, 1f), random.NextFloat(-1f, 0.6f), random.NextFloat(-1f, 1f));
            Vector3 along = Vector3.Normalize(outward + (any * 0.9f)) * (leafLength * random.NextFloat(0.7f, 1.2f));
            Vector3 across = Vector3.Normalize(Vector3.Cross(along, outward + (any * 0.5f) + new Vector3(0.01f, 0.02f, 0f))) * (leafLength * 0.3f);
            shape.AddLeaf(root, along, across, outward, Gray(float.Lerp(0.7f, 1f, (up + 1f) / 2f) * random.NextFloat(0.82f, 1f)));
        }
    }

    private static Color Gray(float light)
    {
        return new Color(light, light, light);
    }
}
