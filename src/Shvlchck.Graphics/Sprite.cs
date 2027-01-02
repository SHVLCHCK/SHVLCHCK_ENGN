// 270102_code
// 270102_documentation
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

    /// <summary>
    /// Gets how the sprite is turned in every direction, after <see cref="Rotation"/>, such as a sign on a card that lies on a table. Null is for a sprite
    /// that faces the positive Z direction.
    /// </summary>
    /// <remarks>It is only for the world. Such a sprite cannot be lit, be a part of a figure or have a <see cref="Facing"/>.</remarks>
    public Quaternion? Turn { get; init; }

    /// <summary>Gets the line around the shape, or null for none. It needs a sheet with <see cref="SpriteSheet.HasSharpEdges"/>.</summary>
    public Color? Outline { get; init; }

    /// <summary>Gets how wide the line around the shape is, as a part of the height of the sprite. It can be about a tenth.</summary>
    public float OutlineWidth { get; init; }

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

    /// <summary>
    /// Creates a lit sprite that stands on the ground like something drawn from the side, such as a chest or a tree. It is as high on the picture as it
    /// was drawn, also when the camera looks down at a slant.
    /// </summary>
    /// <remarks>
    /// Draw a <see cref="SoftSpot"/> at the same place first, so that it does not seem to float. Change more with <c>with</c>, such as its tint. A
    /// person with a picture for each direction is a <c>PersonLook</c>, and one whose parts move is a <c>JointedFigure</c>.<br/>
    /// <code>
    /// spot.Draw(frame, foot, new Vector2(1.2f, 0.6f), darkness: 0.5f, camera.UpOnScreen);
    /// frame.Draw(Sprite.CreateStanding(chest, foot, height: 1.1f, camera.GetCamera(blend), frame.ScreenSize));
    /// </code>
    /// </remarks>
    /// <param name="sheet">The picture. Its lower edge stands on the ground.</param>
    /// <param name="foot">The point on the ground where it stands.</param>
    /// <param name="height">How high it is, in units of the world. Its width follows from the picture.</param>
    /// <param name="camera">The camera of the frame.</param>
    /// <param name="screen">The size of the picture, such as <see cref="Frame.ScreenSize"/>.</param>
    /// <param name="region">The part of the picture to draw, such as a piece of <see cref="PicturePieces"/>, or null for all of it.</param>
    /// <returns>The sprite.</returns>
    /// <exception cref="ArgumentException">Thrown when the screen has no size, or a part of the place is not an ordinary number.</exception>
    public static Sprite CreateStanding(SpriteSheet sheet, Vector3 foot, float height, Camera camera, ScreenSize screen, PixelRegion? region = null)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(camera);
        float stretched = height * camera.GetUprightStretch(foot, screen);
        PixelRegion part = region ?? new PixelRegion(0, 0, sheet.Texture.Width, sheet.Texture.Height);

        return new Sprite(sheet)
        {
            Region = region,
            Position = foot + (Vector3.UnitY * stretched / 2f),
            Size = new Vector2(height * part.Width / part.Height, stretched),
            Facing = SpriteFacing.Upright,
            IsLit = true,
        };
    }
}
