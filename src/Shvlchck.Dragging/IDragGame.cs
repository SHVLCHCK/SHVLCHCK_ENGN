// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Dragging;

/// <summary>
/// A game as <see cref="DragAndDrop{TThing, TPlace}"/> needs to know it: what can be picked up, where it can go, and what is below the
/// mouse. Dragging knows nothing else about the game, so it works for cards, an inventory or the pieces of a board game.
/// </summary>
/// <typeparam name="TThing">
/// What names a thing that can be carried, such as its number. Two things need different names. When things look the same, name each by
/// where it is, such as the number of its square.
/// </typeparam>
/// <typeparam name="TPlace">What names a place for it, such as the number of a square.</typeparam>
public interface IDragGame<TThing, TPlace>
    where TThing : struct
    where TPlace : struct
{
    /// <summary>Gets everything that can be picked up now, in the order in which the keys go through it. Empty it to stop dragging.</summary>
    IReadOnlyList<TThing> Things { get; }

    /// <summary>
    /// Gets all places, in the order in which the keys go through them. Keys leave out those that <see cref="CanDrop"/> refuses.
    /// </summary>
    IReadOnlyList<TPlace> Places { get; }

    /// <summary>Finds what the mouse would pick up.</summary>
    /// <param name="mouse">Where the mouse is on the picture, in pixels.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <returns>One of <see cref="Things"/>, or null when there is none below the mouse.</returns>
    TThing? FindThing(Vector2 mouse, ScreenSize screen);

    /// <summary>Finds the place that the mouse means.</summary>
    /// <param name="mouse">Where the mouse is on the picture, in pixels.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <returns>The place, also when it does not accept what is carried, or null when there is none.</returns>
    TPlace? FindPlace(Vector2 mouse, ScreenSize screen);

    /// <summary>Says whether a place accepts a thing. It must not change anything, because it is asked in every step.</summary>
    /// <param name="thing">The thing that is carried.</param>
    /// <param name="place">The place.</param>
    /// <returns>True when the thing can be dropped there.</returns>
    bool CanDrop(TThing thing, TPlace place);
}
