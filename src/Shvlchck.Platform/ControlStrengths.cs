// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Platform;

/// <summary>How far each control of one device is pressed, from 0 to 1.</summary>
/// <remarks>
/// A quick tap can start and end between two simulation steps. It is remembered until the next step, so that no press is
/// ever lost.
/// </remarks>
internal sealed class ControlStrengths
{
    private readonly float[] current = new float[ControlTable.ControlCount];

    /// <summary>The highest strength that each control rose to since the last step, or 0 when it did not rise.</summary>
    private readonly float[] raised = new float[ControlTable.ControlCount];

    public void Set(InputControl control, float strength)
    {
        int index = (int)control;

        if (strength > current[index])
        {
            raised[index] = Math.Max(raised[index], strength);
        }

        current[index] = strength;
    }

    public float Get(InputControl control)
    {
        return Math.Max(current[(int)control], raised[(int)control]);
    }

    /// <summary>Lets go of every key that writes, moves or changes something. Only F1 to F12 stay as they are.</summary>
    public void ReleaseTypingKeys()
    {
        for (InputControl key = InputControl.KeyA; key < InputControl.MouseLeft; key++)
        {
            if (key is not (>= InputControl.KeyF1 and <= InputControl.KeyF12))
            {
                current[(int)key] = 0f;
            }
        }
    }

    public void ReleaseAll()
    {
        Array.Clear(current);
    }

    /// <summary>Lets go of everything, and forgets the taps too, as if nothing had been pressed.</summary>
    public void Forget()
    {
        Array.Clear(current);
        Array.Clear(raised);
    }

    /// <summary>Forgets the taps that the step has seen.</summary>
    public void EndStep()
    {
        Array.Clear(raised);
    }
}
