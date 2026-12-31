// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>Reads how the player wants to go, for every space that is seen from above.</summary>
internal static class Steering
{
    /// <summary>Reads the way from the keys or the stick. It is at most one long, and Y points up.</summary>
    public static Vector2 Read(InputState input)
    {
        Vector2 way = new(
            input.GetStrength("move-right") - input.GetStrength("move-left"),
            input.GetStrength("move-up") - input.GetStrength("move-down"));
        return way.Length() > 1f ? Vector2.Normalize(way) : way;
    }
}
