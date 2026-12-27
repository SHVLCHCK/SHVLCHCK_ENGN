// 261227_code
// 261227_documentation
namespace Shvlchck.Graphics;

/// <summary>How a sprite or a text shines by itself in a picture with <see cref="WorldEffects"/>. Without them it makes no difference.</summary>
/// <remarks>Something in front covers it as usual. A halo can still be seen around the edges of what is in front.</remarks>
/// <param name="Brightness">
/// How much of its own light it has, from 0 to 1. With 1 it always has the color of its file, however dark the world is.
/// </param>
/// <param name="Halo">How strong the soft light around it is, from 0 for none to 1. <see cref="WorldEffects"/> says how far it reaches.</param>
public readonly record struct Glow(float Brightness, float Halo = 0f)
{
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Brightness, nameof(Brightness));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
    }
}
