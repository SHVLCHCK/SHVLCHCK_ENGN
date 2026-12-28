// 261228_code
// 261228_documentation
using System.Runtime.InteropServices;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform;

/// <summary>The text that programs copy and paste. Use it only while a <see cref="PlatformSession"/> is open, and on its thread.</summary>
internal static class Clipboard
{
    /// <summary>Gives the text that can be pasted, or an empty one when there is none.</summary>
    /// <param name="longest">How many characters to take at most.</param>
    public static string Read(int longest)
    {
        nint text = SdlPlatform.GetClipboardText();

        try
        {
            string whole = Marshal.PtrToStringUTF8(text) ?? "";
            return whole.Length <= longest ? whole : whole[..longest];
        }
        finally
        {
            SdlPlatform.Free(text);
        }
    }

    /// <summary>Offers text to all programs. When the system refuses, the old text stays, and the player sees it when pasting.</summary>
    public static void Write(string text)
    {
        SdlPlatform.SetClipboardText(text);
    }
}
