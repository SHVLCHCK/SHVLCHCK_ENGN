// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>How one picture becomes the next.</summary>
public enum ChangeForm
{
    /// <summary>The new picture comes softly.</summary>
    Fade = 0,

    /// <summary>A circle with the new picture grows. With <see cref="ChangeLook.Between"/>, a circle closes and opens again.</summary>
    Circle = 1,

    /// <summary>The new picture comes from one side.</summary>
    Wipe = 2,

    /// <summary>The pixels grow until nothing can be recognized, and get smaller again.</summary>
    BigPixels = 3,

    /// <summary>The old picture runs down like wax.</summary>
    Melting = 4,

    /// <summary>The slats of a blind turn one after the other.</summary>
    Blinds = 5,

    /// <summary>A cut goes through the old picture, and both halves slide away.</summary>
    Slash = 6,

    /// <summary>The old picture burns away like paper.</summary>
    Burning = 7,

    /// <summary>The old picture breaks like glass and falls down.</summary>
    Shattering = 8,

    /// <summary>The old picture goes out as on an old TV, and the new one goes on.</summary>
    TvOff = 9,
}
