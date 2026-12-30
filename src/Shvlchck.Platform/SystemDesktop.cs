// 261229_code
// 261229_documentation
using System.Runtime.InteropServices;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform;

/// <summary>What the desktop of the system does for a game outside of the game's own window.</summary>
internal static unsafe class SystemDesktop
{
    private const int NoId = 0;
    private const int YesId = 1;

    /// <summary>Shows an error and waits until the player closes it. It needs neither a window nor a graphics card.</summary>
    /// <returns>False when the system cannot show it, for example because nobody is signed in.</returns>
    public static bool ShowError(string title, string message)
    {
        return SdlPlatform.ShowSimpleMessageBox(SdlMessageBoxFlags.Error, title, message, window: null);
    }

    /// <summary>Shows something that the player should know, in the same way.</summary>
    /// <returns>False when the system cannot show it.</returns>
    public static bool ShowNotice(string title, string message)
    {
        return SdlPlatform.ShowSimpleMessageBox(SdlMessageBoxFlags.Information, title, message, window: null);
    }

    /// <summary>Asks the player a question with two answers, and waits. It needs neither a window nor a graphics card.</summary>
    /// <returns>Whether the answer was yes, or null when the player gave none or the system cannot ask.</returns>
    public static bool? Ask(string title, string question, string yes, string no)
    {
        nint titleText = Marshal.StringToCoTaskMemUTF8(title);
        nint questionText = Marshal.StringToCoTaskMemUTF8(question);
        nint yesText = Marshal.StringToCoTaskMemUTF8(yes);
        nint noText = Marshal.StringToCoTaskMemUTF8(no);

        try
        {
            SdlMessageBoxButton* buttons = stackalloc SdlMessageBoxButton[]
            {
                new() { Id = NoId, Text = noText },
                new() { Id = YesId, Text = yesText, Flags = SdlMessageBoxButtonFlags.PressedByReturn },
            };
            SdlMessageBox messageBox = new()
            {
                Flags = SdlMessageBoxFlags.Information,
                Title = titleText,
                Message = questionText,
                ButtonCount = 2,
                Buttons = buttons,
            };

            return SdlPlatform.ShowMessageBox(in messageBox, out int buttonId) && buttonId is (NoId or YesId)
                ? buttonId == YesId
                : null;
        }
        finally
        {
            Marshal.FreeCoTaskMem(titleText);
            Marshal.FreeCoTaskMem(questionText);
            Marshal.FreeCoTaskMem(yesText);
            Marshal.FreeCoTaskMem(noText);
        }
    }

    /// <summary>Opens a file with the program that the player uses for this kind of file, or a folder where the system shows folders.</summary>
    /// <returns>False when the system could not do it.</returns>
    public static bool OpenFile(string path)
    {
        // Windows takes a path as it is. In an address it would read letters such as ß wrongly. macOS needs an address.
        string fullPath = Path.GetFullPath(path);
        return SdlPlatform.OpenUrl(OperatingSystem.IsWindows() ? fullPath : new Uri(fullPath).AbsoluteUri);
    }

    /// <summary>Opens a page on the web in the player's browser.</summary>
    /// <param name="address">The address, which begins with http:// or https://. The caller makes sure of that.</param>
    /// <returns>False when the system could not do it.</returns>
    public static bool OpenWebPage(string address)
    {
        return SdlPlatform.OpenUrl(address);
    }
}
