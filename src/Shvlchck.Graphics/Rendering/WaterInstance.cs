// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One water on a frame, with what its look was when the game drew it.</summary>
/// <param name="Mesh">Its outline.</param>
/// <param name="Position">Where the center of the mesh is.</param>
/// <param name="Area">Where the water is in the world.</param>
/// <param name="Look">What it looks like.</param>
/// <param name="Seconds">How much time went by.</param>
/// <param name="Rings">The rings on it, or null when there are none to see.</param>
/// <param name="Blend">How far the picture is between the last two steps of the rings.</param>
/// <param name="Layer">Its draw layer.</param>
internal readonly record struct WaterInstance(
    Mesh Mesh, Vector3 Position, LevelArea Area, WaterLookPose Look, float Seconds, WaterRings? Rings, float Blend, int Layer)
{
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

        LevelArea area = water.Mesh.LevelArea ?? throw new ArgumentException(
            "The mesh of the water is not flat and level. Give all of its corners the same Y.", nameof(water));

        return new WaterInstance(
            water.Mesh,
            water.Position,
            area.Move(water.Position),
            new WaterLookPose(water.Look),
            water.Seconds,
            water.Rings is { IsCalm: false } rings ? rings : null,
            blend,
            water.Layer);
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
