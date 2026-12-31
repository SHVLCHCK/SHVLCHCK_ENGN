// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Dragging;

/// <summary>
/// A game whose things lie in its places, and that says where each place is on the picture. So keys can go up, down, left and right through them,
/// also through empty ones, such as through the squares of a bag and on into a chest beside it. See <see cref="DragInput.StepsRight"/>,
/// <see cref="DragInput.StepsUp"/> and <see cref="DragAndDrop{TThing, TPlace}.KeyPlace"/>.
/// </summary>
/// <typeparam name="TThing">What names a thing that can be carried. In a bag, that can be the number of its square.</typeparam>
/// <typeparam name="TPlace">What names a place for it.</typeparam>
public interface IDragMap<TThing, TPlace> : IDragGame<TThing, TPlace>
    where TThing : struct
    where TPlace : struct
{
    /// <summary>Finds what lies in a place and can be picked up.</summary>
    /// <param name="place">One of <see cref="IDragGame{TThing, TPlace}.Places"/>.</param>
    /// <returns>One of <see cref="IDragGame{TThing, TPlace}.Things"/>, or null when the place is empty.</returns>
    TThing? GetThingAt(TPlace place);

    /// <summary>Gives the middle of a place.</summary>
    /// <param name="place">One of <see cref="IDragGame{TThing, TPlace}.Places"/>.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <returns>Where it is on the picture, in pixels.</returns>
    Vector2 GetMiddle(TPlace place, ScreenSize screen);
}
