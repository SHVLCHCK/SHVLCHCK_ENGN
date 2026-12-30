// 261230_code
// 261230_documentation
namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>What covers what in a corner that is seen from above. A higher layer is in front.</summary>
internal static class DrawLayer
{
    public const int Ground = 0;

    /// <summary>
    /// All shadows are below everybody. A shadow in front of the feet of somebody else would look wrong, and the graphics card draws many
    /// of the same picture faster.
    /// </summary>
    public const int Shadows = 1;

    /// <summary>Everything that stands on the ground. <see cref="DrawOrder"/> decides what is in front of what.</summary>
    public const int Standing = 2;
}
