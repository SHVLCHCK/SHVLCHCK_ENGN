// 270101_code
// 270101_documentation
using System.Collections;
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Platform;

namespace Shvlchck.Walk.Playing;

/// <summary>Plays a game in its window: presses, moves the mouse, looks at the screen and waits for what has to come.</summary>
/// <remarks>Everything that takes time is for <see cref="Doings"/>. What the person holds reaches the game in the next step.</remarks>
/// <param name="game">The game in its window.</param>
/// <param name="hands">What presses the keys and buttons.</param>
internal sealed class Person(OpenedGame game, PretendPlayer hands)
{
    private readonly HashSet<InputControl> held = [];

    /// <summary>The keys and buttons of the game.</summary>
    public ChosenControls Controls => game.Controls;

    /// <summary>Whether the person closed the window themself.</summary>
    public bool HasClosedWindow { get; private set; }

    /// <summary>The size of the picture in the window.</summary>
    public ScreenSize ScreenSize
    {
        get
        {
            (int width, int height) = game.Window.GetSizeInPixels();
            return new ScreenSize(width, height);
        }
    }

    /// <summary>Presses something, holds it and lets it go.</summary>
    /// <param name="control">The key or button.</param>
    /// <param name="steps">For how many steps of the game to hold it.</param>
    public IEnumerable Press(InputControl control, int steps = 4)
    {
        yield return Hold(control);
        yield return Wait(steps - 1);
        hands.Set(control, isDown: false);
        held.Remove(control);
        yield return null;
    }

    /// <summary>Presses something and keeps it down until <see cref="LetGo"/>.</summary>
    public IEnumerable Hold(InputControl control)
    {
        hands.Set(control, isDown: true);
        held.Add(control);
        yield return null;
    }

    /// <summary>Points at a place in the window.</summary>
    /// <param name="pixel">The place from the top left corner, in pixels.</param>
    public IEnumerable PointAt(Vector2 pixel)
    {
        // A menu only follows a mouse that moves, and the first event in a window only says where the mouse is.
        hands.MovePointer(pixel + Vector2.One);
        yield return null;
        hands.MovePointer(pixel);
        yield return null;
    }

    public static IEnumerable Wait(int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            yield return null;
        }
    }

    /// <summary>Waits until the screen shows something, and not for a fixed time.</summary>
    /// <param name="isThere">Looks at what the game says about its screen.</param>
    /// <param name="what">What it is, for the message when it does not come.</param>
    /// <param name="mostSteps">After how many steps the person gives up.</param>
    public IEnumerable WaitFor(Func<JsonNode, bool> isThere, string what, int mostSteps = 180)
    {
        for (int step = 0; step < mostSteps; step++)
        {
            if (isThere(Look()))
            {
                yield break;
            }

            yield return null;
        }

        throw new LostException($"{what} did not come within {mostSteps} steps.");
    }

    /// <summary>Lets go of everything, so that nothing stays held when something went wrong.</summary>
    public void LetGo()
    {
        foreach (InputControl control in held)
        {
            hands.Set(control, isDown: false);
        }

        held.Clear();
    }

    public void CloseWindow()
    {
        hands.CloseWindow();
        HasClosedWindow = true;
    }

    /// <summary>Gives what the game says about its screen now.</summary>
    public JsonNode Look()
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }

    /// <summary>Takes a picture of the window, and of nothing else on the screen.</summary>
    public Image TakePicture()
    {
        return game.TakePicture();
    }
}
