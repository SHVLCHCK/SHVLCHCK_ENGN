// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>What a change from one picture to the next looks like. Give it to <see cref="PictureChanger.Start"/>.</summary>
/// <param name="Form">How the picture changes.</param>
public readonly record struct ChangeLook(ChangeForm Form)
{
    /// <summary>Gets where it begins, from (0, 0) for the top left corner of the picture to (1, 1) for the bottom right one.</summary>
    /// <remarks>A circle, a slash and shattering use it.</remarks>
    public Vector2 Point { get; init; } = new(0.5f, 0.5f);

    /// <summary>Gets the side that changes first, with X to the right and Y up. The length makes no difference.</summary>
    /// <remarks>A wipe, blinds and burning use it. A slash cuts across it.</remarks>
    public Vector2 Side { get; init; } = new(-1f, 0f);

    /// <summary>Gets how wide the glowing border between both pictures is, from 0 for none to 1.</summary>
    public float EdgeWidth { get; init; } = 0.3f;

    /// <summary>Gets the color of the border. A lower alpha makes it weaker.</summary>
    public Color Color { get; init; } = new(1f, 0.45f, 0.1f);

    /// <summary>Gets the color where the border is brightest.</summary>
    public Color HotColor { get; init; } = new(1f, 0.95f, 0.8f);

    /// <summary>Gets a color that covers the old picture before the new one comes, or null to go straight to the new one.</summary>
    /// <remarks>A fade, a circle, a wipe and blinds use it.</remarks>
    public Color? Between { get; init; }

    /// <summary>
    /// Gets how many slats a blind has, how many columns run down in the height of the picture, how many pixels are left at most, or how fine the
    /// border of a fire is, from 1 to 64. 0 takes what looks good.
    /// </summary>
    public int Count { get; init; }

    /// <summary>Gets a number from 0 to 1 that makes this change different from others.</summary>
    public float Chance { get; init; }

    internal void ThrowIfImpossible()
    {
        if (!Enum.IsDefined(Form))
        {
            throw new ArgumentException($"Form is {Form}, but it must be one of the names of ChangeForm.", nameof(Form));
        }

        NumberCheck.ThrowIfNotPart(Point.X, nameof(Point));
        NumberCheck.ThrowIfNotPart(Point.Y, nameof(Point));
        NumberCheck.ThrowIfNotDirection(new Vector3(Side, 0f), nameof(Side));
        NumberCheck.ThrowIfNotPart(EdgeWidth, nameof(EdgeWidth));
        NumberCheck.ThrowIfOutside(Count, 0f, 64f, nameof(Count));
        NumberCheck.ThrowIfNotPart(Chance, nameof(Chance));
    }
}
