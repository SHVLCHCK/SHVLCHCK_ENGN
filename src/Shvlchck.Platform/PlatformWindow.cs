// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform;

/// <summary>A window on the desktop.</summary>
/// <remarks>Use it only on the thread that created the <see cref="PlatformSession"/>.</remarks>
internal sealed unsafe class PlatformWindow : IDisposable
{
    private readonly uint id;

    /// <summary>The text in the title bar that the window opened with.</summary>
    private readonly string firstTitle;

    /// <summary>Opens a window in the middle of the main display.</summary>
    /// <param name="title">The text in its title bar.</param>
    /// <param name="width">The width of its drawing area, in units of the window.</param>
    /// <param name="height">The height of its drawing area, in units of the window.</param>
    /// <param name="growsWithDisplay">Whether it opens larger when the system shows everything larger, as far as the display allows.</param>
    public PlatformWindow(string title, int width, int height, bool growsWithDisplay = false)
    {
        firstTitle = title;

        if (growsWithDisplay)
        {
            (width, height) = Grow(width, height);
        }

        Handle = SdlPlatform.CreateWindow(
            title, width, height, SdlWindowFlags.Resizable | SdlWindowFlags.HighPixelDensity);

        if (Handle == null)
        {
            throw SdlError.Create($"Could not open a {width} by {height} window.");
        }

        id = SdlPlatform.GetWindowId(Handle);
        Input = new InputDevices(id);
    }

    /// <summary>The SDL window, or null after the window is disposed.</summary>
    public SdlWindow* Handle { get; private set; }

    /// <summary>True once the player closes the window or the system asks the program to quit.</summary>
    public bool IsCloseRequested { get; private set; }

    public bool IsMinimized => SdlPlatform.GetWindowFlags(Handle).HasFlag(SdlWindowFlags.Minimized);

    /// <summary>Gets whether the keyboard and gamepads are meant for this window.</summary>
    public bool HasFocus => SdlPlatform.GetWindowFlags(Handle).HasFlag(SdlWindowFlags.InputFocus);

    /// <summary>
    /// Gets or sets whether the window covers the whole screen. When the system refuses, nothing changes.
    /// </summary>
    public bool IsFullScreen
    {
        get => SdlPlatform.GetWindowFlags(Handle).HasFlag(SdlWindowFlags.FullScreen);

        set
        {
            if (value != IsFullScreen && SdlPlatform.SetWindowFullscreen(Handle, value))
            {
                SdlPlatform.SyncWindow(Handle);
            }
        }
    }

    /// <summary>Puts a text into the title bar. When the system refuses, the old one stays.</summary>
    /// <param name="title">The text, or null for the one that the window opened with.</param>
    public void SetTitle(string? title)
    {
        SdlPlatform.SetWindowTitle(Handle, title ?? firstTitle);
    }

    /// <summary>Gets or sets what the keyboard is for.</summary>
    public TypingMode Typing
    {
        get => Input.Typing;

        set
        {
            if (value == Input.Typing)
            {
                return;
            }

            if (value == TypingMode.Text)
            {
                SdlPlatform.StartTextInput(Handle);
            }
            else if (Input.Typing == TypingMode.Text)
            {
                SdlPlatform.StopTextInput(Handle);
            }

            Input.Typing = value;
        }
    }

    /// <summary>The system's windows for files, which open in front of this one.</summary>
    public FileWindows FileWindows { get; } = new();

    /// <summary>What the player does while the window is open. <see cref="ProcessEvents"/> brings it up to date.</summary>
    public InputDevices Input { get; }

    /// <summary>Handles everything that happened since the last call.</summary>
    public void ProcessEvents()
    {
        while (SdlPlatform.PollEvent(out SdlEvent sdlEvent))
        {
            if (IsCloseEvent(sdlEvent))
            {
                IsCloseRequested = true;
            }
            else
            {
                Input.Handle(sdlEvent);
            }
        }
    }

    /// <summary>Gives the size of the drawing area in pixels. A hidden window can have no area.</summary>
    public (int Width, int Height) GetSizeInPixels()
    {
        if (!SdlPlatform.GetWindowSizeInPixels(Handle, out int width, out int height))
        {
            throw SdlError.Create("Could not find out how large the window is.");
        }

        return (width, height);
    }

    /// <summary>Gives how much larger the system shows everything where the window is, such as 1.5 for 150 percent.</summary>
    public float GetDisplayScale()
    {
        float scale = SdlPlatform.GetWindowDisplayScale(Handle);
        return scale > 0f ? scale : 1f;
    }

    /// <summary>Opens the system's window for a file or folder in front of this one.</summary>
    public void AskForFile(FileQuestion question)
    {
        FileWindows.Ask(question, Handle);
    }

    /// <summary>Forgets that the player wanted to close the window, because the program asks first.</summary>
    public void TakeBackCloseRequest()
    {
        IsCloseRequested = false;
    }

    /// <summary>Gives a minimized window its size and place back.</summary>
    public void Restore()
    {
        SdlPlatform.RestoreWindow(Handle);
    }

    /// <summary>Gives the place of the mouse in pixels, or null when it has not been over the window.</summary>
    public Vector2? GetPointerInPixels()
    {
        return Input.MousePosition * SdlPlatform.GetWindowPixelDensity(Handle);
    }

    /// <summary>Rests until something happens or the time is up. The event stays queued for <see cref="ProcessEvents"/>.</summary>
    public static void WaitForEvent(TimeSpan longestWait)
    {
        SdlPlatform.WaitEventTimeout(null, (int)longestWait.TotalMilliseconds);
    }

    public void Dispose()
    {
        if (Handle == null)
        {
            return;
        }

        Input.Dispose();
        SdlPlatform.DestroyWindow(Handle);
        Handle = null;
    }

    /// <summary>Works out how large a window opens, and leaves some room around it.</summary>
    /// <param name="width">The wanted width.</param>
    /// <param name="height">The wanted height.</param>
    /// <param name="scale">How much larger the system shows everything.</param>
    /// <param name="roomWidth">The width of the display without the taskbar.</param>
    /// <param name="roomHeight">The height of the display without the taskbar.</param>
    internal static (int Width, int Height) FitInto(int width, int height, float scale, int roomWidth, int roomHeight)
    {
        // The title bar and the edges need some of the room.
        const float UsableShare = 0.92f;
        float largest = Math.Min(roomWidth * UsableShare / width, roomHeight * UsableShare / height);
        float factor = Math.Max(Math.Min(scale, largest), Math.Min(1f, scale));
        return ((int)MathF.Round(width * factor), (int)MathF.Round(height * factor));
    }

    private static (int Width, int Height) Grow(int width, int height)
    {
        uint display = SdlPlatform.GetPrimaryDisplay();
        float scale = SdlPlatform.GetDisplayContentScale(display);
        return scale > 0f && SdlPlatform.GetDisplayUsableBounds(display, out SdlRectangle room)
            ? FitInto(width, height, scale, room.Width, room.Height)
            : (width, height);
    }

    private bool IsCloseEvent(in SdlEvent sdlEvent)
    {
        return sdlEvent.Type switch
        {
            SdlEventType.Quit => true,
            SdlEventType.WindowCloseRequested => sdlEvent.WindowId == id,
            _ => false,
        };
    }
}
