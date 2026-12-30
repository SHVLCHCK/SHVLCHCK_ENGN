// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform.Tests;

/// <summary>Sends pretend typing through the real SDL3 library. The fake display has a clipboard of its own.</summary>
[Collection(SdlTestControl.CollectionName)]
public sealed unsafe class TypingTests : IDisposable
{
    private readonly PlatformSession session;
    private readonly PlatformWindow window;
    private readonly uint windowId;

    public TypingTests()
    {
        SdlTestControl.UseDisplayDriver(SdlTestControl.FakeDisplay);
        SdlTestControl.UseOnlyPretendGamepads();
        session = new PlatformSession();
        window = new PlatformWindow("Test", 320, 200);
        windowId = SdlPlatform.GetWindowId(window.Handle);
    }

    public void Dispose()
    {
        window.Dispose();
        session.Dispose();
    }

    [Fact]
    public void AGameThatNeverAsksGetsNoKeystrokes()
    {
        SdlTestControl.SendTyping(SdlScancode.Return, 0, SdlKeyModifiers.None, windowId);

        Assert.Empty(ReadKeystrokes());
        Assert.Equal(1f, window.Input.GetStrength(InputControl.KeyEnter));
    }

    [Fact]
    public void TypedTextKeepsEveryLetter()
    {
        window.Typing = TypingMode.Text;

        SdlTestControl.TypeText("äéß🙂", windowId, window.ProcessEvents);

        Assert.Equal([Keystroke.ForText("äéß🙂")], ReadKeystrokes());
        window.Input.EndStep();
        Assert.Empty(ReadKeystrokes());
    }

    [Fact]
    public void WhileTypingTheKeysSteerNothingElse()
    {
        window.Typing = TypingMode.Text;
        SdlTestControl.SendTyping(SdlScancode.Space, ' ', SdlKeyModifiers.None, windowId);
        SdlTestControl.SendTyping(SdlScancode.F12, 0, SdlKeyModifiers.None, windowId);
        window.ProcessEvents();

        Assert.Equal(0f, window.Input.GetStrength(InputControl.KeySpace));
        Assert.Equal(1f, window.Input.GetStrength(InputControl.KeyF12));

        // The key is still down when the typing ends, and must not act until it is pressed anew.
        window.Typing = TypingMode.Off;
        window.Input.EndStep();
        SdlTestControl.SendTyping(SdlScancode.Space, ' ', SdlKeyModifiers.None, windowId, isRepeat: true);
        window.ProcessEvents();
        Assert.Equal(0f, window.Input.GetStrength(InputControl.KeySpace));

        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: false);
        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        window.ProcessEvents();
        Assert.Equal(1f, window.Input.GetStrength(InputControl.KeySpace));
    }

    [Fact]
    public void KeysForControlsStillDoActions()
    {
        window.Typing = TypingMode.Controls;
        SdlTestControl.SendTyping(SdlScancode.Space, ' ', SdlKeyModifiers.Shift, windowId);

        Assert.Equal([Keystroke.ForKey(EditingKey.Space, hasShift: true)], ReadKeystrokes());
        Assert.Equal(1f, window.Input.GetStrength(InputControl.KeySpace));
    }

    [Fact]
    public void ShortcutsUseTheLettersOfTheKeyboard()
    {
        window.Typing = TypingMode.Controls;
        SdlKeyModifiers control = OperatingSystem.IsMacOS() ? SdlKeyModifiers.Command : SdlKeyModifiers.Control;

        // On a German keyboard, the z is where others have the y.
        SdlTestControl.SendTyping((SdlScancode)28, 'z', control, windowId);
        SdlTestControl.SendTyping((SdlScancode)28, 'z', control | SdlKeyModifiers.Shift, windowId, isRepeat: true);

        // The right Alt key arrives as Control with Alt and writes characters such as @.
        SdlTestControl.SendTyping((SdlScancode)20, 'q', control | SdlKeyModifiers.Alt, windowId);

        Assert.Equal([Keystroke.ForShortcut('z'), Keystroke.ForShortcut('z', hasShift: true, isRepeat: true)], ReadKeystrokes());
    }

    [Fact]
    public void CopiedTextIsPasted()
    {
        window.Typing = TypingMode.Text;
        SdlKeyModifiers control = OperatingSystem.IsMacOS() ? SdlKeyModifiers.Command : SdlKeyModifiers.Control;
        Clipboard.Write("Größe\nZoë");

        SdlTestControl.SendTyping((SdlScancode)25, 'v', control, windowId);
        SdlTestControl.SendTyping(SdlScancode.Insert, 0, SdlKeyModifiers.Shift, windowId);

        Assert.Equal([Keystroke.ForPaste("Größe\nZoë"), Keystroke.ForPaste("Größe\nZoë")], ReadKeystrokes());
    }

    [Fact]
    public void TheKeypadWritesDigitsOnlyWithNumLock()
    {
        window.Typing = TypingMode.Text;
        SdlTestControl.SendTyping(SdlScancode.Keypad4, 0, SdlKeyModifiers.NumLock, windowId);
        SdlTestControl.SendTyping(SdlScancode.Keypad4, 0, SdlKeyModifiers.None, windowId);

        Assert.Equal([Keystroke.ForKey(EditingKey.Left)], ReadKeystrokes());
    }

    [Fact]
    public void TheWheelAddsUpWithinAStep()
    {
        SdlTestControl.TurnWheel(0f, 1f, windowId);
        SdlTestControl.TurnWheel(0.5f, 1f, windowId);
        SdlTestControl.TurnWheel(0f, 5f, windowId + 1);
        window.ProcessEvents();

        Assert.Equal(new Vector2(0.5f, 2f), window.Input.WheelTurn);
        window.Input.EndStep();
        Assert.Equal(Vector2.Zero, window.Input.WheelTurn);
    }

    /// <summary>SDL answers from a thread of its own on Windows, so this does the same.</summary>
    [Fact]
    public void AnAnswerFromAnotherThreadWaitsInTheQueue()
    {
        FileWindows windows = window.FileWindows;
        FileQuestion question = new("open", FileQuestionKind.OpenFile) { FilesName = "Songs", Endings = [".song", ".txt"] };
        nint handle = GCHandle.ToIntPtr(GCHandle.Alloc(new FileWindows.WaitingQuestion(windows, question)));

        Thread thread = new(() => Answer(handle, "C:\\Größe.song"));
        thread.Start();
        thread.Join();

        Assert.True(windows.TryTakeAnswer(out FileWindowAnswer answer));
        Assert.Equal(new FileWindowAnswer("open", "C:\\Größe.song", null), answer);
        Assert.False(windows.TryTakeAnswer(out _));
        Assert.False(windows.IsOpen);
    }

    [Fact]
    public void ANewFileGetsTheEndingButNeverReplacesAnotherOneUnasked()
    {
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName().Replace(".", "", StringComparison.Ordinal));
        FileQuestion question = new("save", FileQuestionKind.SaveFile) { FilesName = "Songs", Endings = [".song"] };

        Assert.Equal(path + ".song", FileWindows.CreateAnswer(question, path).Path);
        Assert.Equal(path + ".txt", FileWindows.CreateAnswer(question, path + ".txt").Path);
        Assert.Null(FileWindows.CreateAnswer(question, null).Path);

        File.WriteAllText(path + ".song", "");

        try
        {
            FileWindowAnswer answer = FileWindows.CreateAnswer(question, path);
            Assert.Null(answer.Path);
            Assert.Contains("There is already a file named", answer.Problem);
        }
        finally
        {
            File.Delete(path + ".song");
        }
    }

    [Theory]
    [InlineData(1f, 1920, 1040, 1280, 720)]
    [InlineData(1.5f, 2560, 1400, 1920, 1080)]
    [InlineData(2f, 2560, 1400, 2290, 1288)]
    [InlineData(1f, 1024, 700, 1280, 720)]
    public void AWindowGrowsAsFarAsTheScreenAllows(float scale, int roomWidth, int roomHeight, int width, int height)
    {
        Assert.Equal((width, height), PlatformWindow.FitInto(1280, 720, scale, roomWidth, roomHeight));
    }

    /// <summary>SDL does not know that there is a real keyboard, because the engine keeps it from asking.</summary>
    [Fact]
    public void NoKeyboardAppearsOnTheScreen()
    {
        Assert.Equal("0", SdlTestControl.ReadHint(SdlPlatform.ScreenKeyboardHint));
    }

    private static void Answer(nint handle, string path)
    {
        nint text = Marshal.StringToCoTaskMemUTF8(path);
        byte** paths = stackalloc byte*[2] { (byte*)text, null };
        delegate* unmanaged[Cdecl]<nint, byte**, int, void> takeAnswer = &FileWindows.TakeAnswer;
        takeAnswer(handle, paths, 0);
        Marshal.FreeCoTaskMem(text);
    }

    private IReadOnlyList<Keystroke> ReadKeystrokes()
    {
        window.ProcessEvents();
        return window.Input.Keystrokes;
    }
}
