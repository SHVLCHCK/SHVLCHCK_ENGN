// 261230_code
// 261230_documentation
using Shvlchck.Videos;

namespace Shvlchck.Engine.Intro;

/// <summary>The window in which the intro is shown, and the person in front of it.</summary>
internal interface IIntroScreen
{
    bool IsCloseRequested { get; }

    bool IsMinimized { get; }

    /// <summary>Handles what happened since the last call, and says whether the player pressed something.</summary>
    bool ReadInput();

    /// <summary>Shows a picture, and waits for the display.</summary>
    void Show(VideoPicture picture);

    /// <summary>Shows the last picture once more, or black before the first one, and waits for the display.</summary>
    void ShowAgain();

    /// <summary>Waits a moment while the window is minimized.</summary>
    void Rest();
}
