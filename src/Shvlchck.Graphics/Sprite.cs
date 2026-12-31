// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// A flat picture. Draw it in the world with <see cref="Frame.Draw(in Sprite)"/>, or on the screen with
/// <see cref="Frame.DrawOnScreen(in Sprite)"/>.
/// </summary>
/// <remarks>
/// A <see cref="Light"/> changes only sprites with <see cref="IsLit"/>. Others get darker with their <see cref="Tint"/>, or in a
/// picture with <see cref="WorldEffects"/>.
/// </remarks>
/// <param name="Sheet">The sheet that the picture comes from.</param>
public readonly record struct Sprite(SpriteSheet Sheet)
{
    /// <summary>Gets the part of the sheet to draw, or null for the whole sheet.</summary>
    public PixelRegion? Region { get; init; }

    /// <summary>Gets where the center of the sprite is. X points right, Y points up and Z points toward the viewer.</summary>
    /// <remarks>On the screen, Y points down and the unit is one pixel, counted from the top left corner.</remarks>
    public Vector3 Position { get; init; }

    /// <summary>Gets the width and height, or null to use the pixels and the sheet's scale.</summary>
    /// <remarks>
    /// On the screen the sheet's scale does not count, so null draws every pixel of the sheet as one pixel.<br/>
    /// A negative width mirrors the picture left to right, and a negative height top to bottom.
    /// </remarks>
    public Vector2? Size { get; init; }

    /// <summary>Gets how far the sprite is turned counterclockwise, in radians.</summary>
    public float Rotation { get; init; }

    /// <summary>Gets which way the sprite faces in the world. Without a choice it always faces the positive Z direction.</summary>
    public SpriteFacing Facing { get; init; }

    /// <summary>Gets the color that the picture is multiplied by. White changes nothing, and a lower alpha fades it.</summary>
    public Color Tint { get; init; } = Color.White;

    /// <summary>Gets whether the light of <see cref="Frame.UseLight"/> changes the sprite, with its shadows and lamps. Without a choice it does not.</summary>
    /// <remarks>
    /// Turn it on for people and things that stand in a world with depth. A sprite is flat but shows something round, so light from behind
    /// still reaches a fifth of it. Without <see cref="Frame.UseLight"/> and on the screen, it makes no difference.
    /// </remarks>
    public bool IsLit { get; init; }

    /// <summary>Gets how the sprite shines by itself in a dark world. It counts only for pictures with <see cref="WorldEffects"/> and for lit sprites.</summary>
    public Glow Glow { get; init; }

    /// <summary>
    /// Gets the figure that the sprite is a part of, such as the person whose arm it is, or null for a whole thing. It is only for the world and not for
    /// the screen.
    /// </summary>
    public SpriteFigure? PartOf { get; init; }

    /// <summary>Gets the draw layer. A higher layer always covers a lower one, whatever their positions are.</summary>
    public int Layer { get; init; }
}
