// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.TileMaps;

namespace Shvlchck.Platforming.Tests;

/// <summary>A character in a test map, and the buttons that it is told to hold.</summary>
internal sealed class TestRunner
{
    private readonly PlatformerCharacter character;
    private bool wasJumpHeld;

    public TestRunner(TileMap map, PlatformerSettings feel, float x, float y, int stepsPerSecond = TestFeel.StepsPerSecond)
    {
        Assert.Null(feel.FindMistake(stepsPerSecond));
        Assert.True(TileBox.Fits(map, feel.Box.TilesWide, feel.Box.TilesHigh, new Vector2(x, y)));
        character = new PlatformerCharacter(map, feel, new Vector2(x, y), stepsPerSecond);
    }

    public Vector2 Feet => character.Feet;

    public Vector2 Speed => character.Velocity;

    public bool IsOnGround => character.IsOnGround;

    public bool FacesRight => character.FacesRight;

    /// <summary>Goes on for some steps with the same buttons. The jump button is pressed when it was not held before.</summary>
    public TestRunner Hold(int steps, float direction = 0f, bool jump = false, float down = 0f)
    {
        for (int step = 0; step < steps; step++)
        {
            character.Step(new PlatformerInput(direction, IsJumpPressed: jump && !wasJumpHeld, IsJumpHeld: jump, down));
            wasJumpHeld = jump;
        }

        return this;
    }

    /// <summary>Goes on until something is true, and says after how many steps it was.</summary>
    public int HoldUntil(Func<bool> isDone, float direction = 0f, bool jump = false)
    {
        const int MostSteps = 3000;

        for (int steps = 0; steps < MostSteps; steps++)
        {
            if (isDone())
            {
                return steps;
            }

            Hold(1, direction, jump);
        }

        throw new InvalidOperationException($"It never happened. The character is at {Feet}.");
    }
}
