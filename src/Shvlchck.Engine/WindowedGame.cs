// 270101_code
// 270101_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Platform;

namespace Shvlchck.Engine;

/// <summary>Connects a game to a real window, graphics card and speakers. The caller owns and disposes them.</summary>
/// <param name="game">The game, which is loaded already.</param>
/// <param name="window">The window on the desktop.</param>
/// <param name="gameWindow">What the game itself sees of the window.</param>
/// <param name="input">What the player does.</param>
/// <param name="renderer">Draws into the window.</param>
/// <param name="frame">The picture that the game draws on.</param>
/// <param name="mixer">Everything that is heard.</param>
/// <param name="soundDevice">The speakers, or null when the computer has none.</param>
/// <param name="silentSpeakers">What lets the music go on when there are no speakers, or null when there are.</param>
/// <param name="artPixelsPerUnit">How many pixels of the art make one unit of the world, or null for a game that is not pixel art.</param>
/// <param name="vibration">What passes vibration on to the gamepad.</param>
/// <param name="tellProblems">Tells the player about changed files with mistakes, or null when nobody can have changed any.</param>
internal sealed class WindowedGame(
    Game game,
    PlatformWindow window,
    GameWindow gameWindow,
    IStepInput input,
    WindowRenderer renderer,
    Frame frame,
    SoundMixer mixer,
    SoundDevice? soundDevice,
    SilentSpeakers? silentSpeakers,
    VibrationSender vibration,
    int? artPixelsPerUnit = null,
    Action? tellProblems = null)
    : IGameLoopHost
{
    /// <summary>Short enough that a minimized game still answers the system quickly.</summary>
    private static readonly TimeSpan LongestRest = TimeSpan.FromMilliseconds(100);

    public bool IsCloseRequested => (window.IsCloseRequested && !gameWindow.AsksBeforeClosing) || IsGameOver;

    public bool IsMinimized => window.IsMinimized;

    private bool IsGameOver => gameWindow.IsCloseRequested || input.IsFinished;

    public void ReadInput()
    {
        window.ProcessEvents();

        // The game asks a question first, which nobody would see in a minimized window.
        if (window.IsCloseRequested && !IsCloseRequested && window.IsMinimized)
        {
            window.Restore();
        }
    }

    public void WaitWhileMinimized()
    {
        soundDevice?.Pause();
        vibration.Stop();
        PlatformWindow.WaitForEvent(LongestRest);
    }

    public void RunStep(StepTime time)
    {
        // The game can end between two steps of the same frame.
        if (!IsGameOver)
        {
            mixer.IsSilenced = gameWindow.IsSilentWhen(window.HasFocus);
            silentSpeakers?.PlayStep();
            game.Update(time, input.Next());
            vibration.Step(time.StepSeconds, window.HasFocus);
            tellProblems?.Invoke();
        }
    }

    public void DrawFrame(float blend)
    {
        soundDevice?.Play();
        FillFrame(blend);
        renderer.Present(frame);
    }

    /// <summary>Draws the game the way the last step left it, and gives back the picture that the window shows. Only tests need it.</summary>
    public Image DrawAndRead()
    {
        FillFrame(blend: 1f);
        return renderer.PresentAndRead(frame);
    }

    private void FillFrame(float blend)
    {
        frame.Begin(blend, WindowScreenSize.Read(window, artPixelsPerUnit));
        game.Draw(frame);
        frame.ThrowIfWrong();
    }
}
