// 261228_code
// 261228_documentation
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
}
