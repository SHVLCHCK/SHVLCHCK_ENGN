// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// Changes how the whole finished picture looks: as on an old TV, in an old film, with rain on the lens and more. Use it with
/// <see cref="Frame.UseLooks"/>.
/// </summary>
/// <remarks>
/// Every look that is not null is seen, and any number of them work at once. Whatever the order is in which a game sets them, the picture
/// always goes through them in this one, from the world to the eyes of the player: <see cref="Rain"/> and <see cref="Frost"/> on the lens,
/// <see cref="Fisheye"/>, <see cref="Fringes"/>, <see cref="BigPixels"/>, <see cref="NightVision"/>, <see cref="Danger"/>, <see cref="Film"/>,
/// <see cref="Signal"/>, <see cref="Tv"/>. So an old TV can show an old film, and rain is in front of the camera and not on the TV.<br/>
/// All of them together take one more pass over the picture, however many there are. A picture without a look takes none.
/// </remarks>
public sealed class PictureLooks
{
    /// <summary>Gets or sets the rain drops on the lens, or null for none.</summary>
    public RainOnLens? Rain { get; set; }

    /// <summary>Gets or sets the frost on the lens, or null for none.</summary>
    public FrostOnLens? Frost { get; set; }

    /// <summary>Gets or sets the round view of a fisheye, or null for none.</summary>
    public FisheyeLens? Fisheye { get; set; }

    /// <summary>Gets or sets the colors that come apart, or null for none.</summary>
    public ColorFringes? Fringes { get; set; }

    /// <summary>Gets or sets the big pixels, or null for none.</summary>
    public BigPixels? BigPixels { get; set; }

    /// <summary>Gets or sets the glasses for the night, or null for none.</summary>
    public NightVision? NightVision { get; set; }

    /// <summary>Gets or sets the danger that creeps in from the edges, or null for none.</summary>
    public DangerAtEdges? Danger { get; set; }

    /// <summary>Gets or sets the old film, or null for none.</summary>
    public OldFilm? Film { get; set; }

    /// <summary>Gets or sets the broken signal, or null for none.</summary>
    public BrokenSignal? Signal { get; set; }

    /// <summary>Gets or sets the old TV, or null for none.</summary>
    public OldTv? Tv { get; set; }

    /// <summary>Gets or sets whether the looks also change what <see cref="Frame.DrawOnScreen(in Sprite)"/> draws, such as texts and menus.</summary>
    /// <remarks>False keeps them easy to read. True looks more like one real old screen.</remarks>
    public bool CoverScreen { get; set; }

    /// <summary>Gets or sets how much time went by, in seconds. What moves in a look moves with it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when it is not an ordinary number.</exception>
    public float Seconds
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Seconds));
            field = value;
        }
    }

    /// <summary>Gets or sets a number from 0 to 1 that makes the drops, scratches and so on different from those of another game.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when it is not a number from 0 to 1.</exception>
    public float Chance
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Chance));
            field = value;
        }
    }
}
