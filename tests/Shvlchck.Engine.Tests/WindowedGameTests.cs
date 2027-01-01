// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Audio.Tests;
using Shvlchck.Core;
using Shvlchck.Core.Input;
using Shvlchck.Platform;
using Shvlchck.Platform.Sdl3;
using Shvlchck.Platform.Tests;

namespace Shvlchck.Engine.Tests;

/// <summary>Runs the real SDL3 library against its fake display.</summary>
[Collection(SdlTestControl.CollectionName)]
public sealed class WindowedGameTests : IDisposable
{
    private static readonly InputFile Input = new()
    {
        Actions = new Dictionary<string, IReadOnlyList<InputControl>>
        {
            ["jump"] = [InputControl.KeySpace, InputControl.MouseLeft],
            ["duck"] = [InputControl.KeyDown],
        },
    };

    private readonly PlatformSession platform;
    private readonly PlatformWindow window;
    private readonly GameWindow gameWindow;
    private readonly RecordingGame game = new();
    private readonly SoundMixer mixer = new();

    public WindowedGameTests()
    {
        SdlTestControl.UseDisplayDriver(SdlTestControl.FakeDisplay);
        platform = new PlatformSession();
        window = new PlatformWindow("Test", 320, 200);
        gameWindow = new GameWindow(window, licenses: null);
    }

    private unsafe uint WindowId => SdlPlatform.GetWindowId(window.Handle);

    public void Dispose()
    {
        window.Dispose();
        platform.Dispose();
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    public void OnlySomebodyWhoIsThereCanType(bool isPlayingRecording, bool isWatched, bool canType)
    {
        GameWindow typing = new(window, licenses: null, isPlayingRecording, isWatched) { Typing = TypingMode.Text };

        Assert.Equal(canType ? TypingMode.Text : TypingMode.Off, window.Typing);
        typing.Typing = TypingMode.Off;
    }

    /// <summary>A test that plays in the window must not open programs on the computer of whoever uses it.</summary>
    [Fact]
    public void AWatchedGameOpensNothing()
    {
        GameWindow watched = new(window, licenses: null, isWatched: true);

        Assert.True(watched.ShowWebPage("https://example.com"));

        Assert.Equal(["https://example.com"], watched.UnopenedWebPages);
    }

    [Fact]
    public void KeysAndButtonsReachTheGameAsActions()
    {
        WindowedGame windowedGame = Create(new LiveInput(window, new ChosenControls(Input)));

        SdlTestControl.SendKey(SdlScancode.Space, WindowId, isDown: true);
        RunStep(windowedGame);
        SdlTestControl.SendMouseButton(SdlMouseButton.Left, WindowId, isDown: true);
        SdlTestControl.SendKey(SdlScancode.Space, WindowId, isDown: false);
        RunStep(windowedGame);
        SdlTestControl.SendMouseButton(SdlMouseButton.Left, WindowId, isDown: false);
        RunStep(windowedGame);

        Assert.Equal([1f, 1f, 0f], game.JumpStrengths);
    }

    [Fact]
    public void AKeyThatWasChosenDoesNothingUntilItIsLetGo()
    {
        ChosenControls controls = new(Input);
        LiveInput input = new(window, controls);

        // The key that opened the page is still held when it begins to listen, and does not choose itself.
        SdlTestControl.SendKey(SdlScancode.Space, WindowId, isDown: true);
        Assert.Equal(1f, NextStep(input).GetStrength("jump"));
        Assert.Null(Listen(input, controls).PressedControl);
        Assert.Null(Listen(input, controls).PressedControl);

        SdlTestControl.SendMouseButton(SdlMouseButton.Left, WindowId, isDown: true);
        InputState pressed = Listen(input, controls);
        Assert.Equal(InputControl.MouseLeft, pressed.PressedControl);
        Assert.Equal(0f, pressed.GetStrength("jump"));

        InputState after = NextStep(input);
        Assert.Null(after.PressedControl);
        Assert.Equal(0f, after.GetStrength("jump"));

        SdlTestControl.SendMouseButton(SdlMouseButton.Left, WindowId, isDown: false);
        NextStep(input);
        SdlTestControl.SendMouseButton(SdlMouseButton.Left, WindowId, isDown: true);
        Assert.Equal(1f, NextStep(input).GetStrength("jump"));
    }

    [Fact]
    public void AChangedKeyDoesTheActionAndTheOldOneDoesNot()
    {
        ChosenControls controls = new(Input);
        LiveInput input = new(window, controls);
        controls.Change("jump", ControlDevice.Keyboard, [InputControl.KeyJ]);

        SdlTestControl.SendKey(SdlScancode.Space, WindowId, isDown: true);
        Assert.Equal(0f, NextStep(input).GetStrength("jump"));

        SdlTestControl.SendKey((SdlScancode)13, WindowId, isDown: true);
        Assert.Equal(1f, NextStep(input).GetStrength("jump"));
    }

    /// <summary>Typed text and shortcuts are keystrokes, and no chosen key changes them.</summary>
    [Fact]
    public void AChangedKeyChangesNothingAboutTyping()
    {
        ChosenControls controls = new(Input);
        LiveInput input = new(window, controls, gameWindow: gameWindow);
        controls.Change("jump", ControlDevice.Keyboard, [InputControl.KeyJ]);
        gameWindow.Typing = TypingMode.Text;

        SdlTestControl.SendKey((SdlScancode)13, WindowId, isDown: true);
        SdlTestControl.TypeText("j", WindowId, window.ProcessEvents);
        InputState state = NextStep(input);

        Assert.Equal([Keystroke.ForText("j")], state.Keystrokes);
        Assert.Equal(0f, state.GetStrength("jump"));
    }

    [Fact]
    public void ARecordingPlaysTheSameWhateverThePlayerChose()
    {
        ChosenControls controls = new(Input);
        InputRecorder recorder = new(controls.ActionNames, stepsPerSecond: 60, seed: 0);
        RecordingInput input = new(new LiveInput(window, controls), recorder);
        SdlTestControl.SendKey(SdlScancode.Space, WindowId, isDown: true);
        window.ProcessEvents();
        input.Next();
        SdlTestControl.SendKey(SdlScancode.Space, WindowId, isDown: false);
        window.ProcessEvents();
        input.Next();

        // Nothing but the actions is in the recording, so there is nothing that a chosen key could change.
        controls.Change("jump", ControlDevice.Keyboard, [InputControl.KeyJ]);

        Assert.Equal([1f, 0f], recorder.Finish().Play().Select(state => state.GetStrength("jump")));
    }

    [Fact]
    public void TheMouseAndTheSizeOfThePictureReachTheGame()
    {
        LiveInput input = new(window, new ChosenControls(Input));
        SdlTestControl.SendMouseMove(30f, 40f, WindowId);
        window.ProcessEvents();

        InputState state = input.Next();

        Assert.Equal(new Vector2(30f, 40f), state.MousePosition);
        Assert.Equal(new ScreenSize(320, 200), state.ScreenSize);
    }

    [Fact]
    public void ThePictureOfAWindowCanBePixelArt()
    {
        LiveInput input = new(window, new ChosenControls(Input), artPixelsPerUnit: 16);

        Assert.Equal(new ScreenSize(320, 200) { ArtPixelsPerUnit = 16 }, input.Next().ScreenSize);
    }

    [Fact]
    public void TheGameDrawsForTheSizeOfTheWindow()
    {
        ScreenSize size = WindowScreenSize.Read(window, artPixelsPerUnit: null);

        Assert.Equal(new ScreenSize(320, 200), size);
        Assert.Null(size.ArtPixelsPerUnit);
    }

    [Fact]
    public void TheGameIsToldOnceThatTheWindowLostTheFocus()
    {
        InputRecorder recorder = new(Input.Actions.Keys, stepsPerSecond: 60, seed: 0);
        WindowedGame windowedGame = Create(new RecordingInput(new LiveInput(window, new ChosenControls(Input)), recorder));
        RunStep(windowedGame);
        SdlTestControl.SendWindowEvent(SdlEventType.WindowFocusLost, WindowId);
        RunStep(windowedGame);
        RunStep(windowedGame);
        Assert.Equal([false, true, false], game.FocusLosses);

        game.FocusLosses.Clear();
        windowedGame = Create(new RecordedInput(recorder.Finish(), new InputState(Input.Actions.Keys)));

        for (int step = 0; step < 3; step++)
        {
            RunStep(windowedGame);
        }

        Assert.Equal([false, true, false], game.FocusLosses);
    }

    [Fact]
    public void ADroppedFileReachesTheGameInOneStep()
    {
        string path = typeof(WindowedGameTests).Assembly.Location;
        InputRecorder recorder = new(Input.Actions.Keys, stepsPerSecond: 60, seed: 0);
        WindowedGame windowedGame = Create(new RecordingInput(new LiveInput(window, new ChosenControls(Input)), recorder));
        RunStep(windowedGame);
        SdlTestControl.DropFile(path, WindowId, window.ProcessEvents);
        RunStep(windowedGame);
        RunStep(windowedGame);
        Assert.Equal([1], game.DroppedFiles.Select(dropped => dropped.Step));
        Assert.Equal(path, game.DroppedFiles[0].File.Path);

        game.DroppedFiles.Clear();
        windowedGame = Create(new RecordedInput(recorder.Finish(), new InputState(Input.Actions.Keys)));

        for (int step = 0; step < 3; step++)
        {
            RunStep(windowedGame);
        }

        Assert.Equal(path, Assert.Single(game.DroppedFiles).File.Path);
    }

    [Fact]
    public void ARecordedGameGetsTheSameInputAgain()
    {
        InputRecorder recorder = new(Input.Actions.Keys, stepsPerSecond: 60, seed: 0);
        WindowedGame windowedGame = Create(new RecordingInput(new LiveInput(window, new ChosenControls(Input)), recorder));
        RunStep(windowedGame);
        SdlTestControl.SendKey(SdlScancode.Space, WindowId, isDown: true);
        RunStep(windowedGame);
        SdlTestControl.SendKey(SdlScancode.Space, WindowId, isDown: false);
        RunStep(windowedGame);
        Assert.Equal([0f, 1f, 0f], game.JumpStrengths);

        game.JumpStrengths.Clear();
        windowedGame = Create(new RecordedInput(recorder.Finish(), new InputState(Input.Actions.Keys)));

        for (int step = 0; step < 3; step++)
        {
            Assert.False(windowedGame.IsCloseRequested);
            RunStep(windowedGame);
        }

        Assert.True(windowedGame.IsCloseRequested);

        // The loop may still have a step to run in the same frame.
        RunStep(windowedGame);
        Assert.Equal([0f, 1f, 0f], game.JumpStrengths);
    }

    [Fact]
    public void AGameThatClosesItselfGetsNoMoreSteps()
    {
        WindowedGame windowedGame = Create(new LiveInput(window, new ChosenControls(Input)));
        RunStep(windowedGame);
        Assert.False(windowedGame.IsCloseRequested);

        gameWindow.Close();
        RunStep(windowedGame);

        Assert.True(windowedGame.IsCloseRequested);
        Assert.Single(game.JumpStrengths);
    }

    /// <summary>The game must be as it is with speakers, where the music goes on by itself.</summary>
    [Fact]
    public void WithoutSpeakersTheMusicGoesOnWithTheSteps()
    {
        SoundMixer mixer = new();
        CountingMusic music = new([0.5f, 0.5f]);
        mixer.PlayMusic(music);
        WindowedGame windowedGame = Create(new LiveInput(window, new ChosenControls(Input)), new SilentSpeakers(mixer, stepsPerSecond: 60));

        RunStep(windowedGame);
        RunStep(windowedGame);
        gameWindow.Close();
        RunStep(windowedGame);

        Assert.Equal(2 * SoundMixer.SamplesPerSecond / 60, music.Played);
    }

    [Fact]
    public void WhatThePlayerTypesReachesTheGame()
    {
        LiveInput input = new(window, new ChosenControls(Input), gameWindow: gameWindow);
        gameWindow.Typing = TypingMode.Text;

        SdlTestControl.TypeText("ä", WindowId, window.ProcessEvents);
        SdlTestControl.TurnWheel(0f, -1f, WindowId);
        window.ProcessEvents();
        InputState state = input.Next();

        Assert.Equal([Keystroke.ForText("ä")], state.Keystrokes);
        Assert.Equal(new Vector2(0f, -1f), state.WheelTurn);
        Assert.Empty(input.Next().Keystrokes);
        Assert.Equal(Vector2.Zero, input.Next().WheelTurn);
    }

    [Fact]
    public void AProgramCanAskBeforeItCloses()
    {
        LiveInput input = new(window, new ChosenControls(Input), gameWindow: gameWindow);
        WindowedGame windowedGame = Create(input);
        gameWindow.AsksBeforeClosing = true;
        SdlTestControl.SendWindowEvent(SdlEventType.WindowCloseRequested, WindowId);
        windowedGame.ReadInput();

        Assert.False(windowedGame.IsCloseRequested);
        Assert.True(input.Next().WasCloseRequested);
        Assert.False(input.Next().WasCloseRequested);

        gameWindow.AsksBeforeClosing = false;
        SdlTestControl.SendWindowEvent(SdlEventType.WindowCloseRequested, WindowId);
        windowedGame.ReadInput();
        Assert.True(windowedGame.IsCloseRequested);
    }

    /// <summary>The person who watches a recording did none of this, and may have something of their own in the clipboard.</summary>
    [Fact]
    public void ARecordingAsksAndCopiesNothing()
    {
        GameWindow watched = new(window, licenses: null, isPlayingRecording: true) { Typing = TypingMode.Text };
        Clipboard.Write("own");

        watched.CopyText("from the recording");
        watched.AskForFile(new FileQuestion("open", FileQuestionKind.OpenFile));

        Assert.Equal("own", Clipboard.Read(100));
        Assert.Equal("from the recording", watched.CopiedText);
        Assert.False(window.FileWindows.IsOpen);
        Assert.Equal(TypingMode.Off, window.Typing);
    }

    [Fact]
    public void TheGameCanCoverTheScreen()
    {
        gameWindow.IsFullScreen = true;

        Assert.True(gameWindow.IsFullScreen);
        Assert.True(window.IsFullScreen);
    }

    [Fact]
    public void WithoutAWindowTheGameSeesWhatItAskedFor()
    {
        GameWindow noWindow = new(window: null, licenses: null);
        Assert.False(noWindow.IsFullScreen);

        noWindow.IsFullScreen = true;

        Assert.True(noWindow.IsFullScreen);
    }

    /// <summary>Steps do not draw, so this needs no graphics card.</summary>
    [Fact]
    public void AGameIsHeardAgainWhenItsWindowHasTheFocus()
    {
        mixer.IsSilenced = true;
        gameWindow.IsSilentInBackground = true;

        RunStep(Create(new LiveInput(window, new ChosenControls(Input))));

        Assert.Equal(!window.HasFocus, mixer.IsSilenced);
    }

    /// <summary>A game can read a changed file with a mistake in any step, such as at the door to another area.</summary>
    [Fact]
    public void EveryStepLooksForProblemsWithChangedFiles()
    {
        int looks = 0;
        WindowedGame windowedGame = Create(new LiveInput(window, new ChosenControls(Input)), tellProblems: () => looks++);

        RunStep(windowedGame);
        RunStep(windowedGame);

        Assert.Equal(2, looks);
    }

    private WindowedGame Create(IStepInput input, SilentSpeakers? silentSpeakers = null, Action? tellProblems = null)
    {
        return new WindowedGame(
            game, window, gameWindow, input, renderer: null!, frame: null!, mixer, soundDevice: null, silentSpeakers,
            new VibrationSender(new GamepadVibration(), motors: null), tellProblems: tellProblems);
    }

    private InputState NextStep(LiveInput input)
    {
        window.ProcessEvents();
        return input.Next();
    }

    private InputState Listen(LiveInput input, ChosenControls controls)
    {
        controls.ListenInNextStep();
        return NextStep(input);
    }

    private static void RunStep(WindowedGame windowedGame)
    {
        windowedGame.ReadInput();
        windowedGame.RunStep(new StepTime(0, 60));
    }
}
