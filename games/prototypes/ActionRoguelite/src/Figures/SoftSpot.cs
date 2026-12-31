// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>
/// A soft dark spot on the ground below a figure. Lamps throw no shadows, so without it a figure would seem to float where only lamps shine.
/// </summary>
/// <param name="graphics">The graphics card, which keeps the shape.</param>
internal sealed class SoftSpot(GraphicsDevice graphics)
{
    private const int Sides = 32;

    /// <summary>
    /// See-through things are drawn from back to front by their positions. A spot lies below everybody, so its position is far behind the
    /// room, and its corners are as far in front of that. Otherwise it could be drawn over the feet of somebody who stands behind it.
    /// </summary>
    private const float FarBehind = 256f;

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
        frame.Draw(new MeshInstance(mesh, white)
        {
            Position = feet + (away * (FarBehind * size.Y / 2f)) + (Vector3.UnitY * AboveGround),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-away.X, -away.Z)),
            Scale = new Vector3(size.X / 2f, 1f, size.Y / 2f),
            Tint = Color.Black with { Alpha = darkness },
            IsLit = false,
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
        return new MeshVertex(new Vector3(place.X, 0f, place.Y + FarBehind), Vector2.Zero, Color.White with { Alpha = darkness });
    }

    private static Image CreateWhite()
    {
        Image image = new(1, 1);
        image.SetPixel(0, 0, Color.White);
        return image;
    }
}
