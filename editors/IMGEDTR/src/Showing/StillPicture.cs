// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Drawing;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>A picture in which nothing moves.</summary>
/// <param name="graphics">The graphics card.</param>
/// <param name="image">The picture.</param>
/// <param name="isPixelArt">Whether its dots stay sharp.</param>
/// <param name="pixelsPerTile">How many of its pixels are as wide as a tile of a map, or null when a game decides that.</param>
internal sealed class StillPicture(GraphicsDevice graphics, Image image, bool isPixelArt, float? pixelsPerTile) : ShownPicture
{
    /// <summary>
    /// The empty pixels around the picture. A texture goes on at its other side, so without them the top of a wall would show faintly below
    /// the wall, most of all where the picture is drawn smaller than it is.
    /// </summary>
    private const int Border = 8;

    private SheetTexture texture = new(graphics, AddBorder(image), isPixelArt);

    public override Vector2 Size { get; } = new(image.Width, image.Height);

    public override float? PixelsPerTile => pixelsPerTile;

    public override bool IsPixelArt => isPixelArt;

    public override void ChangeImage(GraphicsDevice graphics, Image image)
    {
        texture.Dispose();
        texture = new SheetTexture(graphics, AddBorder(image), isPixelArt);
    }

    public override Sprite GetSprite(float scale)
    {
        return new Sprite(texture.Get(scale)) { Region = new PixelRegion(Border, Border, image.Width, image.Height) };
    }

    public override void Dispose()
    {
        texture.Dispose();
    }

    private static Image AddBorder(Image image)
    {
        Image larger = new(image.Width + (2 * Border), image.Height + (2 * Border));
        Images.Cover(larger, image, Border, Border);
        return larger;
    }
}
