// 270101_code
// 270101_documentation
namespace Shvlchck.Graphics;

/// <summary>How a <see cref="TextureCache"/> loads its pictures, and how many it keeps.</summary>
public sealed record TextureCacheSettings
{
    /// <summary>
    /// Gets how much memory of the graphics card the pictures may take, in millions of bytes. Each pixel takes four bytes, and smaller copies a
    /// third more. So 256 is enough for about 60 pictures of 1024 by 768 pixels.
    /// </summary>
    /// <remarks>Pictures that are on the screen stay, also when they need more than this.</remarks>
    public int MostMegabytes { get; init; } = 256;

    /// <summary>Gets how many smaller copies each picture gets, as <see cref="GraphicsDevice.CreateTexture"/> says.</summary>
    public int SmallerCopies { get; init; } = 3;

    /// <summary>Gets how the pictures look when they are drawn larger, smaller or turned.</summary>
    public TextureFilter Filter { get; init; } = TextureFilter.Smooth;

    internal void ThrowIfImpossible()
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(MostMegabytes, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(SmallerCopies);
    }
}
