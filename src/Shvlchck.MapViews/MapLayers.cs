// 261230_code
// 270101_documentation
namespace Shvlchck.MapViews;

/// <summary>
/// The draw layers of a map with tiles, from the farthest to the nearest. There is room between them, so that a game can put something of its
/// own in between, such as an effect at <c>MapLayers.Standing + 1</c>.
/// </summary>
public static class MapLayers
{
    /// <summary>Pictures far behind a map that is seen from the side.</summary>
    public const int FarPictures = -40;

    /// <summary>The ground of a map that is seen from the side.</summary>
    public const int SideGround = -30;

    /// <summary>The edges of that ground, such as grass that hangs over it.</summary>
    public const int SideEdges = -20;

    /// <summary>Plants and other things on that ground that only look nice.</summary>
    public const int SideThings = -10;

    /// <summary>The ground of a map that is seen from above. Everything that lies flat on it is one layer higher.</summary>
    public const int Ground = 0;

    /// <summary>What an attack will hit, and other signs on the ground, below everybody.</summary>
    public const int Warnings = 10;

    /// <summary>
    /// All shadows, below everybody. A shadow in front of somebody else's feet would look wrong, and the graphics card draws many of the same
    /// picture faster.
    /// </summary>
    public const int Shadows = 20;

    /// <summary>Everything that stands on the ground. Seen from above, <see cref="MapOrder"/> decides what is in front of what.</summary>
    public const int Standing = 30;

    /// <summary>Shots and signs above somebody's head, which are always seen, also behind a tree.</summary>
    public const int Flying = 40;
}
