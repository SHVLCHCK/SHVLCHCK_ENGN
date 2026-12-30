// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics;

/// <summary>
/// How a sprite or a text shines by itself in a picture with <see cref="WorldEffects"/> or <see cref="BrightLight"/>. Without them it counts
/// only for a sprite with <see cref="Sprite.IsLit"/>, which the light then cannot make darker than this.
/// </summary>
/// <remarks>Something in front covers it as usual. A halo can still be seen around the edges of what is in front.</remarks>
/// <param name="Brightness">
/// How much of its own light it has. With 1 it always has the color of its file, however dark the world is. More than that, up to 1000, is
/// brighter than white and counts only in a picture with <see cref="BrightLight"/>.
/// </param>
/// <param name="Halo">How strong the soft light around it is, from 0 for none to 1. <see cref="WorldEffects"/> says how far it reaches.</param>
public readonly record struct Glow(float Brightness, float Halo = 0f)
{
    internal void ThrowIfImpossible()
    {
        BrightLight.ThrowIfNotBrightness(Brightness, nameof(Brightness));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
    }
}
