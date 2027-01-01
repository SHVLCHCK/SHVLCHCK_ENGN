// 270101_code
// 270101_documentation
using Shvlchck.Graphics;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>An image on the graphics card, with sharp dots where it is enlarged, and smooth where it is made smaller.</summary>
/// <param name="graphics">The graphics card.</param>
/// <param name="image">The image.</param>
/// <param name="isPixelArt">Whether its dots stay sharp.</param>
internal sealed class SheetTexture(GraphicsDevice graphics, Image image, bool isPixelArt) : IDisposable
{
    /// <summary>Without these copies, lines would disappear in a picture that is drawn much smaller than it is.</summary>
    private const int SmallerCopies = 3;

    private SpriteSheet? sharp;
    private SpriteSheet? smooth;

    /// <param name="scale">How many pixels of the screen one pixel of the image gets.</param>
    public SpriteSheet Get(float scale)
    {
        return isPixelArt && scale >= 1f
            ? sharp ??= new SpriteSheet(graphics.CreateTexture(image, TextureFilter.Pixelated), pixelsPerUnit: 1f)
            : smooth ??= new SpriteSheet(graphics.CreateTexture(image, TextureFilter.Smooth, SmallerCopies), pixelsPerUnit: 1f);
    }

    public void Dispose()
    {
        sharp?.Texture.Dispose();
        smooth?.Texture.Dispose();
    }
}
