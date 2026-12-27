// 261226_code
// 261226_documentation
using Shvlchck.TileMaps;

namespace Shvlchck.TopDown;

/// <summary>Finds maps out of which somebody could walk.</summary>
internal static class OpenMap
{
    public static void ThrowIfOpen(TileMap map, string name)
    {
        if (!map.IsSolidAboveAndBelow)
        {
            throw new ArgumentException(
                "The map is open at the top and the bottom, which is for games that are seen from the side. Set its IsSolidAboveAndBelow to "
                    + "true first.",
                name);
        }
    }
}
