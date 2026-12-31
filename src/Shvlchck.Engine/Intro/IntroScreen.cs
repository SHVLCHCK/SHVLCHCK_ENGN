// 261230_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Platform;
using Shvlchck.Videos;

namespace Shvlchck.Engine.Intro;

/// <summary>Shows the intro in the window of the game. The caller owns and disposes the window.</summary>
/// <param name="window">The window.</param>
/// <param name="renderer">Draws into the window.</param>
/// <param name="painter">Draws the pictures.</param>
/// <param name="mixer">What is heard.</param>
/// <param name="isSilentInBackground">Whether the player wants to hear nothing while they use another program.</param>
internal sealed class IntroScreen(
    PlatformWindow window, WindowRenderer renderer, VideoPainter painter, SoundMixer mixer, bool isSilentInBackground)
    : IIntroScreen
{
    /// <summary>Short enough that a minimized window still answers the system quickly.</summary>
    private static readonly TimeSpan LongestRest = TimeSpan.FromMilliseconds(100);

    public bool IsCloseRequested => window.IsCloseRequested;

    public bool IsMinimized => window.IsMinimized;

    public bool ReadInput()
    {
        window.ProcessEvents();
        mixer.IsSilenced = isSilentInBackground && !window.HasFocus;
        bool wasSomethingPressed = window.Input.WasSomethingPressed;
        window.Input.EndStep();
        return wasSomethingPressed;
    }

    public void Show(VideoPicture picture)
    {
        renderer.Present(
            painter, new VideoPlanes(new ScreenSize(picture.Width, picture.Height), picture.Brightness, picture.Blue, picture.Red));
    }

    public void ShowAgain()
    {
        renderer.Present(painter);
    }

    public void Rest()
    {
        PlatformWindow.WaitForEvent(LongestRest);
    }
}
