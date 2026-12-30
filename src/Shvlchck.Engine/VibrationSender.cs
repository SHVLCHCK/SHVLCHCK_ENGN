// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Engine;

/// <summary>Passes on to real motors what a game asks a <see cref="GamepadVibration"/> for.</summary>
/// <param name="vibration">What the game asks.</param>
/// <param name="motors">
/// Sets the slow and the quick motor, or null when nothing may be felt, such as while a recording plays. It must be called in
/// every step in which something vibrates, because the motors stop by themselves shortly afterwards.
/// </param>
internal sealed class VibrationSender(GamepadVibration vibration, Action<float, float>? motors)
{
    private bool isRunning;

    /// <summary>Call it after each step of the game.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    /// <param name="hasFocus">Whether the window has the focus. Without it, nothing is felt and everything ends.</param>
    public void Step(float stepSeconds, bool hasFocus)
    {
        if (!hasFocus)
        {
            vibration.Stop();
        }

        (float slow, float quick) = vibration.EndStep(stepSeconds);
        Send(slow, quick);
    }

    /// <summary>Ends everything at once, such as when the window is minimized or the game ends.</summary>
    public void Stop()
    {
        vibration.Stop();
        Send(0f, 0f);
    }

    private void Send(float slow, float quick)
    {
        bool shouldRun = slow > 0f || quick > 0f;

        // Motors that stand still are told so only once.
        if (shouldRun || isRunning)
        {
            motors?.Invoke(slow, quick);
        }

        isRunning = shouldRun;
    }
}
