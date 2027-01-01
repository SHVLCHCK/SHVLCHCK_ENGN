// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>A picture in which nothing moves.</summary>
/// <param name="graphics">The graphics card.</param>
/// <param name="image">The picture.</param>
/// <param name="isPixelArt">Whether its dots stay sharp.</param>
/// <param name="pixelsPerTile">How many of its pixels are as wide as a tile of a map, or null when a game decides that.</param>
internal sealed class StillPicture(GraphicsDevice graphics, Image image, bool isPixelArt, float? pixelsPerTile) : ShownPicture
{
    private SheetTexture texture = new(graphics, image, isPixelArt);

    public override Vector2 Size { get; } = new(image.Width, image.Height);

    public override float? PixelsPerTile => pixelsPerTile;

    public override bool IsPixelArt => isPixelArt;

    public override void ChangeImage(GraphicsDevice graphics, Image image)
    {
        texture.Dispose();
        texture = new SheetTexture(graphics, image, isPixelArt);
    }

    public override Sprite GetSprite(float scale)
    {
        return new Sprite(texture.Get(scale));
    }

    public override void Dispose()
    {
        texture.Dispose();
    }
}
