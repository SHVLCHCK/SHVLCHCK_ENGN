// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Games.CallASpade.Dragging;

/// <summary>What dragging has to ask the game: what can be picked up, where it can go, and what is below the mouse.</summary>
/// <typeparam name="TThing">What names a thing that can be carried.</typeparam>
/// <typeparam name="TPlace">What names a place for it.</typeparam>
internal interface IDragTable<TThing, TPlace>
    where TThing : struct, IEquatable<TThing>
    where TPlace : struct, IEquatable<TPlace>
{
    /// <summary>Everything that can be picked up now, in the order in which the keys go through it.</summary>
    IReadOnlyList<TThing> Things { get; }

    /// <summary>All places, in the order in which the keys go through them.</summary>
    IReadOnlyList<TPlace> Places { get; }

    /// <summary>Finds the thing below the mouse that can be picked up, or null.</summary>
    TThing? FindThing(Vector2 mouse, ScreenSize screen);

    /// <summary>Finds the place below the mouse, or null. It may be one that does not accept what is carried.</summary>
    TPlace? FindPlace(Vector2 mouse, ScreenSize screen);

    /// <summary>Says whether a place accepts a thing.</summary>
    bool CanDrop(TThing thing, TPlace place);
}
