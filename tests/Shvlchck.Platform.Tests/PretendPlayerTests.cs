// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform.Tests;

/// <summary>Plays in the real SDL3 library against its fake display.</summary>
[Collection(SdlTestControl.CollectionName)]
public sealed unsafe class PretendPlayerTests : IDisposable
{
    private readonly PlatformSession session;
    private readonly PlatformWindow window;
    private readonly PretendPlayer player;
    private readonly uint windowId;

    public PretendPlayerTests()
    {
        SdlTestControl.UseDisplayDriver(SdlTestControl.FakeDisplay);
        PretendPlayer.PrepareQuietWindow();
        session = new PlatformSession();
        window = new PlatformWindow("Test", 320, 200);
        player = new PretendPlayer(window);
        windowId = SdlPlatform.GetWindowId(window.Handle);
    }

    public void Dispose()
    {
        player.Dispose();
        window.Dispose();
        session.Dispose();
    }

    [Theory]
    [InlineData(InputControl.KeyL)]
    [InlineData(InputControl.KeyEscape)]
    [InlineData(InputControl.MouseLeft)]
    [InlineData(InputControl.MouseRight)]
    [InlineData(InputControl.GamepadSouth)]
    [InlineData(InputControl.GamepadBack)]
    [InlineData(InputControl.GamepadUp)]
    [InlineData(InputControl.GamepadRightTrigger)]
    [InlineData(InputControl.GamepadLeftStickLeft)]
    [InlineData(InputControl.GamepadLeftStickSteerUp)]
    [InlineData(InputControl.GamepadRightStickDown)]
    public void WhatThePretendPlayerPressesReachesTheGameUntilTheyLetGo(InputControl control)
    {
        window.ProcessEvents();
        Assert.Equal(0f, window.Input.GetStrength(control));

        player.Set(control, isDown: true);
        window.ProcessEvents();
        Assert.Equal(1f, window.Input.GetStrength(control), 0.01f);

        player.Set(control, isDown: false);
        window.Input.EndStep();
        window.ProcessEvents();
        window.Input.EndStep();
        Assert.Equal(0f, window.Input.GetStrength(control));
    }

    /// <summary>Somebody uses the computer for other things, and a click of theirs may land in the window.</summary>
    [Fact]
    public void WhatARealPersonPressesDoesNothing()
    {
        SdlEvent key = new() { Type = SdlEventType.KeyDown, WindowId = windowId, Scancode = SdlScancode.Space };

        Assert.False(SdlPretend.PushEvent(&key));
        window.ProcessEvents();

        Assert.Equal(0f, window.Input.GetStrength(InputControl.KeySpace));
    }

    [Fact]
    public void AfterwardsTheWindowListensToEverybodyAgain()
    {
        player.Dispose();

        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        window.ProcessEvents();

        Assert.Equal(1f, window.Input.GetStrength(InputControl.KeySpace));
    }

    [Theory]
    [InlineData((int)SdlEventType.KeyDown, false)]
    [InlineData((int)SdlEventType.MouseMotion, false)]
    [InlineData((int)SdlEventType.MouseWheel, false)]
    [InlineData((int)SdlEventType.DropFile, false)]
    [InlineData((int)SdlEventType.WindowFocusLost, false)]
    [InlineData((int)SdlEventType.WindowCloseRequested, true)]
    [InlineData((int)SdlEventType.Quit, true)]
    public void ARealPersonCanOnlyCloseTheWindow(int type, bool isLetThrough)
    {
        Assert.Equal(isLetThrough, PretendPlayer.IsLetThrough((SdlEventType)type, isOurs: false));
        Assert.True(PretendPlayer.IsLetThrough((SdlEventType)type, isOurs: true));
    }

    [Fact]
    public void ThePointerIsWhereThePretendPlayerPutsIt()
    {
        player.MovePointer(new Vector2(120f, 80f));
        window.ProcessEvents();

        Assert.Equal(new Vector2(120f, 80f), window.Input.MousePosition);
    }

    [Fact]
    public void ThePretendPlayerCanCloseTheWindow()
    {
        player.CloseWindow();
        window.ProcessEvents();

        Assert.True(window.IsCloseRequested);
    }
}
