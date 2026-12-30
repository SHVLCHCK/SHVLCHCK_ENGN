// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Core.Input;

/// <summary>What happened just before one step and is nearly always nothing. Mostly programs for making things use it.</summary>
internal sealed record ToolInput
{
    public static ToolInput Nothing { get; } = new();

    public IReadOnlyList<Keystroke> Keystrokes { get; init; } = [];

    /// <summary>How far the mouse wheel was turned, in notches. X points right and Y points up.</summary>
    public Vector2 WheelTurn { get; init; }

    public IReadOnlyList<FileAnswer> FileAnswers { get; init; } = [];

    public bool IsCloseRequested { get; init; }

    /// <summary>What went down while the program listened for any key or button, or null.</summary>
    public InputControl? PressedControl { get; init; }
}
