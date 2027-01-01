// 270101_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.Dragging;

/// <summary>Finds which place is above, below, left or right of another one on the picture. It makes no garbage.</summary>
internal static class DragDirections
{
    /// <summary>
    /// What lies to the side counts as this much farther away. So a key to the right stays in its row, and goes to another row only when that is
    /// much nearer.
    /// </summary>
    private const float SideCounts = 3f;

    /// <summary>In pixels: whatever is less far away in the direction is beside, and not ahead.</summary>
    private const float LeastAhead = 1f;

    /// <summary>Finds the next place in the direction of the keys.</summary>
    /// <param name="map">The places.</param>
    /// <param name="from">The place where the keys are.</param>
    /// <param name="input">The keys, of which at least one goes to a side.</param>
    /// <param name="carried">The thing that the place must accept, or null for any place.</param>
    /// <returns>The place, or null when there is none.</returns>
    public static TPlace? Find<TThing, TPlace>(IDragMap<TThing, TPlace> map, TPlace from, in DragInput input, TThing? carried)
        where TThing : struct
        where TPlace : struct
    {
        Vector2 start = map.GetCenter(from, input.ScreenSize);

        // On the picture Y points down. When two keys are pressed in the same step, the one to the side counts.
        Vector2 direction = input.StepsRight != 0 ? new Vector2(input.StepsRight, 0f) : new Vector2(0f, -input.StepsUp);
        IReadOnlyList<TPlace> places = map.Places;
        TPlace? next = null;
        float least = float.MaxValue;

        for (int index = 0; index < places.Count; index++)
        {
            float way = Measure(map.GetCenter(places[index], input.ScreenSize) - start, direction);

            if (way < least && (carried is not TThing thing || map.CanDrop(thing, places[index])))
            {
                (next, least) = (places[index], way);
            }
        }

        return next;
    }

    /// <summary>
    /// Measures how far something is, or gives the largest number when it is not ahead. What is farther aside than ahead belongs to another key, so
    /// no key does something that looks like a different one.
    /// </summary>
    private static float Measure(Vector2 way, Vector2 direction)
    {
        float ahead = Vector2.Dot(way, direction);
        float aside = MathF.Abs((way.X * direction.Y) - (way.Y * direction.X));
        return ahead < LeastAhead || aside > ahead ? float.MaxValue : ahead + (aside * SideCounts);
    }
}
