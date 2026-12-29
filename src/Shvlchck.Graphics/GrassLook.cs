// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>What <see cref="Grass"/> looks like. Every number can change while it is seen, and the blades stay where they are.</summary>
/// <remarks>Lengths are in units. The usual numbers are for a meadow in meters.</remarks>
public sealed class GrassLook
{
    /// <summary>How much light comes through a blade from the other side.</summary>
    internal const float LightFromBehind = 0.45f;

    /// <summary>Gets or sets the color of the blades at the ground, where little light arrives. The alpha makes no difference.</summary>
    public Color RootColor { get; set; } = new(0.18f, 0.28f, 0.09f);

    /// <summary>Gets or sets the color of the blades at their tips. The alpha makes no difference.</summary>
    public Color TipColor { get; set; } = new(0.46f, 0.6f, 0.2f);

    /// <summary>Gets or sets the color of dry blades at their tips. The alpha makes no difference.</summary>
    public Color DryColor { get; set; } = new(0.76f, 0.68f, 0.38f);

    /// <summary>Gets or sets how many of the blades are dry, from 0 for none to 1 for all.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Dryness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Dryness));
            field = value;
        }
    } = 0.12f;

    /// <summary>Gets or sets how much of the grass there is, from 0 for none to 1 for every blade of the field.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Amount
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Amount));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how long the longest blades are.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Height
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Height));
            field = value;
        }
    } = 0.45f;

    /// <summary>Gets or sets how much shorter others are, from 0 for all the same to 1 for some that hardly come out of the ground.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float HeightDifference
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(HeightDifference));
            field = value;
        }
    } = 0.5f;

    /// <summary>Gets or sets how wide a blade is at the ground.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Width
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Width));
            field = value;
        }
    } = 0.022f;

    /// <summary>Gets or sets how far the wind bends it, from 0 for stiff to 1 for soft.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Softness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Softness));
            field = value;
        }
    } = 0.7f;

    /// <summary>Gets or sets how far blades lean to all sides without wind, from 0 for upright to 1 for hanging down.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Lean
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Lean));
            field = value;
        }
    } = 0.4f;

    /// <summary>Gets or sets how much brighter blades get when the wind bends them, from 0 to 1. It is what makes gusts visible from far away.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Shine
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Shine));
            field = value;
        }
    } = 0.5f;

    /// <summary>Gets or sets up to which distance from the viewer all blades are drawn. Beyond it there are fewer, and they are wider.</summary>
    /// <remarks>It decides most about how much the grass costs.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float FullDistance
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(FullDistance));
            field = value;
        }
    } = 10f;

    /// <summary>Gets or sets the distance from the viewer at which the last blades have sunk into the ground.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Reach
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Reach));
            field = value;
        }
    } = 90f;

    /// <summary>Gets the average color of the grass from above. Give it to the ground, for example as the <see cref="MeshInstance.Tint"/> of a white mesh.</summary>
    public Color GroundColor => GrassColors.FindAverage(this);
}
