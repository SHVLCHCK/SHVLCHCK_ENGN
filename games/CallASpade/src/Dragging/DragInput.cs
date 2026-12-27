// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Games.CallASpade.Dragging;

/// <summary>What the player does in one step, for dragging.</summary>
internal readonly record struct DragInput
{
    /// <summary>Where the mouse is in pixels, or null when it was never over the window.</summary>
    public Vector2? Mouse { get; init; }

    public bool HasMouseMoved { get; init; }

    /// <summary>The size of the picture that <see cref="Mouse"/> is on.</summary>
    public ScreenSize ScreenSize { get; init; }

    /// <summary>True when the mouse button went down in this step.</summary>
    public bool IsGrabPressed { get; init; }

    /// <summary>True when the mouse button was let go in this step.</summary>
    public bool IsGrabReleased { get; init; }

    /// <summary>1 to go to the next thing or place with the keys, -1 to go to the one before, or 0.</summary>
    public int Steps { get; init; }

    /// <summary>True when a key picks up or drops.</summary>
    public bool IsChoosePressed { get; init; }

    /// <summary>True when a key or another mouse button puts the thing back.</summary>
    public bool IsBackPressed { get; init; }

    /// <summary>True when the mouse is over the picture. While a button is held, it can also be outside.</summary>
    public bool IsMouseInside => Mouse is Vector2 mouse
        && mouse.X >= 0f && mouse.Y >= 0f && mouse.X < ScreenSize.Width && mouse.Y < ScreenSize.Height;
}
