// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>A sprite that wobbles like jelly. Its foot stays where it is. Draw it with <see cref="Frame.Draw(in Jelly)"/> in place of the sprite.</summary>
/// <remarks>
/// At rest, it looks exactly like the sprite. The pixels of a sprite whose texture is <see cref="TextureFilter.Pixelated"/> stay whole while it
/// wobbles, and all of them stay in the rows of the sprite. The sprite cannot be turned.
/// </remarks>
/// <param name="Sprite">The sprite.</param>
/// <param name="Wobble">How it moves.</param>
public readonly record struct Jelly(Sprite Sprite, JellyWobble Wobble)
{
    internal void ThrowIfImpossible()
    {
        if (Wobble is null)
        {
            throw new ArgumentException("The jelly has no wobble. Create it with new Jelly(sprite, wobble).", nameof(Wobble));
        }

        if (Sprite.Rotation != 0f)
        {
            throw new ArgumentException("A jelly stands on its foot, so its sprite cannot be turned. Set Rotation to 0.", nameof(Sprite));
        }
    }
}
