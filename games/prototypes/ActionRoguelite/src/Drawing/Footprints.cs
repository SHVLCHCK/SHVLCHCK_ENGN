// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Presses her feet into soft ground in the moments in which they come down.</summary>
internal sealed class Footprints
{
    /// <summary>How far each foot is from the middle, in tiles.</summary>
    private const float Aside = 0.09f;

    private readonly EffectMarks marks;

    /// <param name="fileName">The effect with the marks.</param>
    /// <param name="data">The game's data.</param>
    public Footprints(string fileName, GameData data)
    {
        marks = EffectMarks.Read(data, fileName);
        marks.SetUp(Memory);
    }

    /// <summary>What the ground remembers.</summary>
    public GroundMemory Memory { get; } = new();

    /// <summary>Plays one step.</summary>
    /// <param name="visit">What happens in the room.</param>
    /// <param name="footDown">The foot that came down: true for the left one, false for the right one, and null for none.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(RoomVisit visit, bool? footDown, float seconds)
    {
        Vector2 feet = RoomShapes.ToGround(visit.Feet);
        Memory.Follow(feet);

        if (footDown is bool isLeft)
        {
            Vector2 forward = RoomShapes.ToGround(visit.Heading);
            Vector2 toLeft = new(forward.Y, -forward.X);
            Vector2 foot = feet + (toLeft * (isLeft ? Aside : -Aside));
            marks.Press(Memory, foot - forward, foot, isLeft);
        }

        Memory.Step(seconds);
    }
}
