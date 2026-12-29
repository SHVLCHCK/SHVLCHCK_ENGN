// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One water on a frame, with what its look was when the game drew it.</summary>
/// <param name="Mesh">Its outline, or null for a sea, which has none.</param>
/// <param name="Position">Where the center of the mesh is.</param>
/// <param name="Area">Where the water is in the world.</param>
/// <param name="Look">What it looks like.</param>
/// <param name="Seconds">How much time went by.</param>
/// <param name="Rings">The rings on it, or null when there are none to see.</param>
/// <param name="Blend">How far the picture is between the last two steps of the rings.</param>
/// <param name="Layer">Its draw layer.</param>
internal readonly record struct WaterInstance(
    Mesh? Mesh, Vector3 Position, LevelArea Area, WaterLookPose Look, float Seconds, WaterRings? Rings, float Blend, int Layer)
{
    /// <summary>Gets the waves of a sea, or null for other water.</summary>
    public SeaWaves? Waves { get; init; }

    /// <summary>Gets how fast a river is, or null for other water. It was that fast when the game drew it.</summary>
    public float? RiverSpeed { get; init; }

    /// <summary>Gets the wind, which is not there when the game gave none.</summary>
    public WindUniforms Wind { get; init; }

    public float FlowSpeed => RiverSpeed ?? 0f;

    /// <summary>What decides about the shader.</summary>
    public WaterKind Kind => Waves is not null ? WaterKind.Sea
        : RiverSpeed is not null ? WaterKind.River
        : Look.LightPatterns > 0f ? WaterKind.Patterned
        : WaterKind.Still;

    /// <summary>Two waters whose heights differ by less than this share a mirror.</summary>
    private const float SameHeight = 0.001f;

    /// <exception cref="ArgumentException">Thrown when something is missing or not possible.</exception>
    public static WaterInstance Create(in Water water, float blend)
    {
        if (water.Mesh is null || water.Look is null)
        {
            throw new ArgumentException("The water has no mesh or no look. Create it with new Water(mesh, look).", nameof(water));
        }

        NumberCheck.ThrowIfNotFinite(water.Position, nameof(water.Position));
        NumberCheck.ThrowIfNotFinite(water.Seconds, nameof(water.Seconds));

        LevelArea area = water.River?.Area ?? water.Mesh.LevelArea ?? throw new ArgumentException(
            "The mesh of the water is not flat and level. Give all of its corners the same Y, or its River when it has one.", nameof(water));

        return new WaterInstance(
            water.Mesh,
            water.Position,
            area.Move(water.Position),
            new WaterLookPose(water.Look),
            water.Seconds,
            water.Rings is { IsCalm: false } rings ? rings : null,
            blend,
            water.Layer)
        {
            RiverSpeed = water.River?.Speed,
            Wind = water.Wind?.GetPose(blend).Uniforms ?? default,
        };
    }

    /// <param name="sea">The sea.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    /// <exception cref="ArgumentException">Thrown when something is missing or not possible.</exception>
    public static WaterInstance Create(in Sea sea, float blend)
    {
        if (sea.Waves is null || sea.Look is null)
        {
            throw new ArgumentException("The sea has no waves or no look. Create it with new Sea(waves, look).", nameof(sea));
        }

        NumberCheck.ThrowIfNotFinite(sea.Height, nameof(sea.Height));
        NumberCheck.ThrowIfNotFinite(sea.Seconds, nameof(sea.Seconds));

        // What is in the lowest valley is still above the water. Drops there would be painted over otherwise.
        LevelArea area = new(new Vector2(float.NegativeInfinity), new Vector2(float.PositiveInfinity), sea.Height - sea.Waves.Highest);

        return new WaterInstance(
            Mesh: null,
            new Vector3(0f, sea.Height, 0f),
            area,
            new WaterLookPose(sea.Look),
            sea.Seconds,
            sea.Rings is { IsCalm: false } rings ? rings : null,
            blend,
            sea.Layer)
        {
            Waves = sea.Waves,
            Wind = sea.Wind?.GetPose(blend).Uniforms ?? default,
        };
    }

    /// <summary>Whether a mirror at a height is right for this water.</summary>
    public bool IsAtHeight(float height)
    {
        return MathF.Abs(Area.Height - height) < SameHeight;
    }

    /// <summary>Whether a place is seen through this water, because it is on the other side of the surface than the viewer.</summary>
    public bool IsBetween(Vector3 eye, Vector3 place)
    {
        return Area.IsAboveOrBelow(place) && (eye.Y >= Area.Height) != (place.Y >= Area.Height);
    }
}

/// <summary>The kinds of water that have a shader of their own, so that each pays only for what it has.</summary>
internal enum WaterKind
{
    Still,

    /// <summary>Still water with light patterns on the ground below it.</summary>
    Patterned,
    River,
    Sea,
}
