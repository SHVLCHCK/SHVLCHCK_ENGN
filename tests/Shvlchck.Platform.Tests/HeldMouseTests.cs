// 261227_code
// 261227_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform.Tests;

/// <summary>
/// Checks that SDL keeps hold of the mouse while a button is held, so that a game still hears where the mouse goes and that the
/// button was let go when both happen outside its window.
/// </summary>
/// <remarks>
/// It sends the messages of Windows to a window that nobody sees, and does not touch the real mouse. It asks Windows which window has
/// hold of the mouse, and goes no further: SDL also looks at the real mouse button, so a pretend mouse cannot leave the window. A
/// person has to try that.
/// </remarks>
[Collection(SdlTestControl.CollectionName)]
public sealed unsafe partial class HeldMouseTests
{
    private const string WindowsHandleProperty = "SDL.window.win32.hwnd";

    /// <summary>SDL_WINDOW_HIDDEN. Nobody sees the window, and it takes no focus.</summary>
    private const SdlWindowFlags HiddenWindow = (SdlWindowFlags)0x8;

    private const uint MouseMoveMessage = 0x0200;
    private const uint LeftButtonDownMessage = 0x0201;
    private const uint LeftButtonUpMessage = 0x0202;
    private const nint LeftButtonIsDown = 1;

    [Fact]
    public void TheWindowHasHoldOfTheMouseWhileAButtonIsHeld()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "It sends the messages of Windows.");
        SdlTestControl.UseDisplayDriver(SdlTestControl.WindowsDisplay);
        using PlatformSession session = new();
        SdlWindow* window = SdlPlatform.CreateWindow("Test", 320, 200, HiddenWindow);
        Assert.True(window != null);

        try
        {
            using InputDevices input = new(SdlPlatform.GetWindowId(window));
            nint handle = GetPointerProperty(GetWindowProperties(window), WindowsHandleProperty, 0);
            Assert.NotEqual(0, handle);

            SendMouse(handle, MouseMoveMessage, 100, 50, isDown: false);
            SendMouse(handle, LeftButtonDownMessage, 100, 50, isDown: true);
            HandleEvents(input);
            Assert.Equal((new Vector2(100f, 50f), 1f), (input.MousePosition, input.GetStrength(InputControl.MouseLeft)));
            Assert.Equal(handle, GetCapture());

            SendMouse(handle, LeftButtonUpMessage, 100, 50, isDown: false);
            input.EndStep();
            HandleEvents(input);
            Assert.Equal(0f, input.GetStrength(InputControl.MouseLeft));
            Assert.Equal(0, GetCapture());
        }
        finally
        {
            SdlPlatform.DestroyWindow(window);
        }
    }

    private static void HandleEvents(InputDevices input)
    {
        while (SdlPlatform.PollEvent(out SdlEvent sdlEvent))
        {
            input.Handle(sdlEvent);
        }
    }

    private static void SendMouse(nint window, uint message, short x, short y, bool isDown)
    {
        nint place = (ushort)x | ((ushort)y << 16);
        SendMessage(window, message, isDown ? LeftButtonIsDown : 0, place);
    }

    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_GetWindowProperties")]
    private static partial uint GetWindowProperties(SdlWindow* window);

    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_GetPointerProperty", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint GetPointerProperty(uint properties, string name, nint defaultValue);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial nint SendMessage(nint window, uint message, nint wordParameter, nint longParameter);

    [LibraryImport("user32.dll")]
    private static partial nint GetCapture();
}
