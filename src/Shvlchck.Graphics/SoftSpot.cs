// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// A soft dark spot on the ground below somebody or something. Lamps throw no shadows, so without it a figure would seem to float where only lamps
/// shine.
/// </summary>
/// <param name="graphics">The graphics card, which keeps the shape.</param>
public sealed class SoftSpot(GraphicsDevice graphics)
{
    private const int Sides = 32;

    /// <summary>High enough above the ground not to flicker, and too low to be seen.</summary>
    private const float AboveGround = 0.012f;

    /// <summary>How dark the spot is between its middle and its edge, as a part of the middle.</summary>
    private const float DarknessHalfway = 0.62f;

    private readonly Mesh mesh = graphics.CreateMesh(CreateShape());
    private readonly Texture white = graphics.CreateTexture(CreateWhite());

    /// <summary>Draws the spot.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="feet">Where the figure stands.</param>
    /// <param name="size">How wide the spot is from left to right, and from front to back.</param>
    /// <param name="darkness">How dark its middle is, from 0 to 1.</param>
    /// <param name="away">The direction on the ground that goes away from the viewer.</param>
    public void Draw(Frame frame, Vector3 feet, Vector2 size, float darkness, Vector3 away)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(darkness);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(darkness, 1f);
        Draw(frame, feet, size, Color.Black with { Alpha = darkness }, away);
    }

    /// <summary>Draws the spot in any color, such as for water on the ground.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="feet">The middle of the spot on the ground.</param>
    /// <param name="size">How wide the spot is from left to right, and from front to back.</param>
    /// <param name="color">The color of its middle. It gets clearer to the edge.</param>
    /// <param name="away">The direction on the ground that goes away from the viewer.</param>
    public void Draw(Frame frame, Vector3 feet, Vector2 size, Color color, Vector3 away)
    {
        ArgumentNullException.ThrowIfNull(frame);
        frame.Draw(new MeshInstance(mesh, white)
        {
            Position = feet + (Vector3.UnitY * AboveGround),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-away.X, -away.Z)),
            Scale = new Vector3(size.X / 2f, 1f, size.Y / 2f),
            Tint = color,
            IsLit = false,

            // Otherwise it could be drawn over the feet of somebody who stands behind it.
            IsBelowOthers = true,
        });
    }

    /// <summary>Two rings around a middle, which get lighter to the outside. The radius is 1.</summary>
    private static MeshData CreateShape()
    {
        List<MeshVertex> vertices = [CreateCorner(Vector2.Zero, 1f)];
        List<int> indices = [];

        for (int side = 0; side < Sides; side++)
        {
            (float sine, float cosine) = MathF.SinCos(side * MathF.Tau / Sides);
            vertices.Add(CreateCorner(new Vector2(cosine, -sine) / 2f, DarknessHalfway));
            vertices.Add(CreateCorner(new Vector2(cosine, -sine), 0f));
        }

        for (int side = 0; side < Sides; side++)
        {
            int inner = 1 + (side * 2);
            int nextInner = 1 + ((side + 1) % Sides * 2);
            indices.AddRange([0, inner, nextInner, inner, inner + 1, nextInner + 1, inner, nextInner + 1, nextInner]);
        }

        return new MeshData([.. vertices], [.. indices]);
    }

    private static MeshVertex CreateCorner(Vector2 place, float darkness)
    {
        return new MeshVertex(new Vector3(place.X, 0f, place.Y), Vector2.Zero, Color.White with { Alpha = darkness });
    }

    private static Image CreateWhite()
    {
        Image image = new(1, 1);
        image.SetPixel(0, 0, Color.White);
        return image;
    }
}
