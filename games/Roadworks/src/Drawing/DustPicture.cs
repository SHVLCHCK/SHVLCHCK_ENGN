// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Effects;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Drawing;

/// <summary>Draws dust as soft round spots that grow and fade.</summary>
internal sealed class DustPicture : IDisposable
{
    private const int TextureSize = 48;

    /// <summary>How fast a spot appears, as a share of its time. Without it, spots would pop up.</summary>
    private const float AppearingShare = 0.08f;

    private readonly DustLook look;
    private readonly Texture spot;
    private readonly SpriteSheet sheet;

    public DustPicture(GraphicsDevice graphics, DustLook look)
    {
        this.look = look;
        spot = graphics.CreateTexture(CreateSpot());
        sheet = new SpriteSheet(spot, pixelsPerUnit: TextureSize);
    }

    public void Dispose()
    {
        spot.Dispose();
    }

    public void Draw(Frame frame, DustCloud dust, float blend)
    {
        foreach (DustPuff puff in dust.Puffs)
        {
            float share = puff.Age / look.Seconds;
            float strength = MathF.Min(share / AppearingShare, 1f) * (1f - share) * (1f - share);
            frame.Draw(new Sprite(sheet)
            {
                Position = Vector3.Lerp(puff.PreviousPosition, puff.Position, blend),
                Size = new Vector2(float.Lerp(look.Size, look.EndSize, MathF.Sqrt(share))),
                Rotation = puff.Turn,
                Facing = SpriteFacing.Camera,
                Tint = puff.Color with { Alpha = puff.Color.Alpha * strength },
            });
        }
    }

    /// <summary>A white spot that is solid in its middle and gone at its edge.</summary>
    private static Image CreateSpot()
    {
        Image image = new(TextureSize, TextureSize);

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                Vector2 place = (new Vector2(x + 0.5f, y + 0.5f) / TextureSize * 2f) - Vector2.One;
                float solid = MathF.Max(1f - place.LengthSquared(), 0f);
                image.SetPixel(x, y, Color.White with { Alpha = solid * solid });
            }
        }

        return image;
    }
}
