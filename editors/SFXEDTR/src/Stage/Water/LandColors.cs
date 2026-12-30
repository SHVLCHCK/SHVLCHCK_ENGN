// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The colors of land around water: sand and stones at the shore, grass, rock where it is steep, and snow on mountains.</summary>
internal static class LandColors
{
    private static readonly Color Sand = new(0.7f, 0.63f, 0.5f);
    private static readonly Color DeepGround = new(0.5f, 0.49f, 0.4f);
    private static readonly Color Pebbles = new(0.62f, 0.6f, 0.55f);
    private static readonly Color Rock = new(0.5f, 0.49f, 0.48f);
    private static readonly Color Snow = new(0.95f, 0.97f, 1f);

    public static Color Grass { get; } = new(0.42f, 0.53f, 0.25f);

    public static Color DryGrass { get; } = new(0.58f, 0.58f, 0.32f);

    /// <summary>Gives the color of a place.</summary>
    /// <param name="place">Its X and Z.</param>
    /// <param name="aboveWater">How far it is above the water. Below 0 it is in the water.</param>
    /// <param name="steepness">How many units it rises for each unit along the ground.</param>
    /// <param name="snowFrom">From how far above the water on there is snow.</param>
    public static Color Find(Vector2 place, float aboveWater, float steepness, float snowFrom)
    {
        const float LowestGrass = 0.12f;
        float chance = HeightNoise.FindRough(place * 0.4f);

        if (aboveWater < LowestGrass)
        {
            return Color.Blend(Color.Blend(Pebbles, Sand, chance), DeepGround, HeightNoise.Smooth(-aboveWater / 2f));
        }

        Color green = FindGrass(place);
        Color ground = Color.Blend(Color.Blend(Pebbles, Sand, chance), green, HeightNoise.Smooth((aboveWater - LowestGrass) / 0.35f));
        Color withRock = Color.Blend(ground, Rock, HeightNoise.Smooth(((steepness - 0.55f) * 3f) + ((aboveWater - 14f) / 12f)));

        // The corners of mountains are far apart, so the edge of the snow changes only slowly from place to place. Otherwise it gets speckles.
        float edge = snowFrom + ((HeightNoise.Find(place * 0.03f) - 0.5f) * 8f);
        return Color.Blend(withRock, Snow, HeightNoise.Smooth((aboveWater - edge) / 7f));
    }

    /// <summary>Gives the color of the grass at a place.</summary>
    public static Color FindGrass(Vector2 place)
    {
        return Color.Blend(Grass, DryGrass, HeightNoise.Smooth((HeightNoise.FindRough(place * 0.4f) - 0.35f) * 2.5f));
    }

    /// <summary>Says whether one sees pebbles at a place, and not grass, rock or snow. The border between them is ragged.</summary>
    /// <param name="place">Its X and Z.</param>
    /// <param name="aboveWater">How far it is above the water.</param>
    public static bool IsPebbles(Vector2 place, float aboveWater)
    {
        return aboveWater < 0.2f + (0.22f * HeightNoise.FindRough(place * 1.1f));
    }

    /// <summary>
    /// Takes ground apart, so that the picture of pebbles is only on pebbles. The rest is drawn without a picture and gets as dark as the picture
    /// makes it on average.
    /// </summary>
    public static (MeshData Pebbles, MeshData Land) Split(MeshData ground, Func<Vector3, bool> isPebbles)
    {
        const float PictureBrightness = 0.74f;
        MeshVertex[] vertices = ground.Vertices.ToArray();
        bool[] hasPebbles = [.. vertices.Select(vertex => isPebbles(vertex.Position))];
        List<int> pebbles = [];
        List<int> land = [];

        foreach (int[] corners in ground.Indices.ToArray().Chunk(3))
        {
            (corners.Any(corner => hasPebbles[corner]) ? pebbles : land).AddRange(corners);
        }

        MeshVertex[] darker = [.. vertices.Select(vertex => vertex with { Color = Color.Blend(Color.Black, vertex.Color, PictureBrightness) })];
        return (new MeshData(vertices, [.. pebbles]), new MeshData(darker, [.. land]));
    }

    /// <summary>Gives one of the grays of rocks.</summary>
    public static Color FindGray(RandomNumbers random)
    {
        return Color.Blend(new Color(0.46f, 0.45f, 0.44f), new Color(0.66f, 0.63f, 0.58f), random.NextFloat());
    }
}
