// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.Graphics;

namespace Shvlchck.FightViews;

/// <summary>
/// Turns an area that an attack hits into something to draw, so that a warning on the ground has exactly the size and the place that count.
/// </summary>
public static class HitAreaPainting
{
    /// <summary>
    /// Makes the painting for an area of a fight whose tiles are the units of the world. Give it colors and a layer of the game, and in
    /// <see cref="Painting.Detail"/> how full it is, such as <see cref="Fighter.PartProgress"/>.
    /// </summary>
    /// <param name="area">The area, such as one from <see cref="Fight.FindWarnedAreas"/>.</param>
    /// <returns>The painting, in white.</returns>
    public static Painting Create(in HitArea area)
    {
        (PaintingPattern pattern, Vector2 size, Vector2 middle) = area.Shape switch
        {
            HitAreaShape.Circle => (PaintingPattern.Circle, new Vector2(2f * area.Tiles), area.Place),
            HitAreaShape.Slice => (PaintingPattern.Slice, new Vector2(2f * area.Tiles), area.Place),

            // A strip begins at its place, but a painting is put at its middle.
            _ => (PaintingPattern.Strip, new Vector2(area.Tiles, area.TilesWide), area.Place + (area.Direction * (area.Tiles / 2f))),
        };

        return new Painting(pattern, size)
        {
            Position = new Vector3(middle, 0f),
            Rotation = MathF.Atan2(area.Direction.Y, area.Direction.X),
            Opening = float.DegreesToRadians(area.Degrees),
        };
    }
}
