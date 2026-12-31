// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>The rules while she is in a room. So far she only walks around. It needs no window, and never draws.</summary>
/// <remarks>Places are those of the map: X to the right, and Y away from the viewer.</remarks>
internal sealed class RoomVisit
{
    /// <summary>A stick that is pushed less than this does not turn her.</summary>
    private const float LeastSteering = 0.2f;

    private readonly Walker walker;

    /// <param name="map">The room.</param>
    /// <param name="heroine">How she moves.</param>
    /// <param name="start">Where she begins.</param>
    /// <param name="stepsPerSecond">How many steps the game plays in one second.</param>
    public RoomVisit(TileMap map, HeroineFile heroine, Vector2 start, int stepsPerSecond)
    {
        walker = new Walker(map, heroine.Walk, start, stepsPerSecond);
    }

    /// <summary>Where she stands.</summary>
    public Vector2 Feet => walker.Feet;

    /// <summary>Where she stood before the last step, for smooth drawing.</summary>
    public Vector2 PreviousFeet => walker.PreviousFeet;

    /// <summary>Where she looks, with a length of 1. In the beginning, she looks at the viewer.</summary>
    public Vector2 Heading { get; private set; } = -Vector2.UnitY;

    /// <summary>True in the step in which she struck sparks.</summary>
    public bool HasStruckSparks { get; private set; }

    /// <summary>Plays one step.</summary>
    /// <param name="steering">Where the player steers. Each part is from -1 to 1, and Y points away from the viewer.</param>
    /// <param name="isStriking">Whether the player wants to strike sparks.</param>
    public void Step(Vector2 steering, bool isStriking)
    {
        walker.Step(steering);
        HasStruckSparks = isStriking;

        if (steering.Length() > LeastSteering)
        {
            Heading = Vector2.Normalize(steering);
        }
    }
}
