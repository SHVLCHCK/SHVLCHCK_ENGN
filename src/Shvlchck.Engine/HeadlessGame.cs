// 270101_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Core.Input;
using Shvlchck.Graphics;
using Shvlchck.Platform;

namespace Shvlchck.Engine;

/// <summary>Starts games without a window, for tests.</summary>
public static class HeadlessGame
{
    /// <summary>Starts a game without a window, and loads it. No step has run yet.</summary>
    /// <remarks>
    /// Without screenshots it needs no graphics card. With them, call this from the program's <c>Main</c> method on macOS, which
    /// allows drawing only on that thread.
    /// </remarks>
    /// <typeparam name="TGame">The game's class.</typeparam>
    /// <param name="createGame">Creates the game, such as <c>start => new MyGame(start)</c>.</param>
    /// <param name="seed">The seed of the random numbers, 0 or higher. The same seed and input give the same game.</param>
    /// <param name="canTakeScreenshots">Whether to use the graphics card, which <see cref="HeadlessGame{TGame}.TakeScreenshot"/> needs.</param>
    /// <param name="screenSize">The size of the picture, or null for the size of the window in <c>game.json</c>.</param>
    /// <param name="data">The game's data, or null for its own. The caller disposes what it gives here.</param>
    /// <param name="playerFiles">The player's files, or null for a new player whose files are forgotten at the end.</param>
    /// <param name="isExported">What <see cref="GameStart.IsExported"/> says, to test how the game is for players.</param>
    /// <param name="showsBoxes">What <see cref="GameStart.ShowsBoxes"/> says.</param>
    /// <returns>The game. Dispose it at the end.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the data has mistakes, or when screenshots are wanted and the graphics card cannot be used.
    /// </exception>
    public static HeadlessGame<TGame> Start<TGame>(
        Func<GameStart, TGame> createGame,
        int seed = GameRunner.DefaultSeed,
        bool canTakeScreenshots = false,
        ScreenSize? screenSize = null,
        GameData? data = null,
        PlayerFiles? playerFiles = null,
        bool isExported = false,
        bool showsBoxes = false)
        where TGame : Game
    {
        ArgumentNullException.ThrowIfNull(createGame);
        ArgumentOutOfRangeException.ThrowIfNegative(seed);
        GameData? ownData = data is null ? GameData.Open(typeof(TGame).Assembly) : null;

        try
        {
            GameStart start = new(data ?? ownData!, playerFiles ?? PlayerFiles.InMemory(), new RandomNumbers(seed), isExported, showsBoxes);
            return new HeadlessGame<TGame>(createGame, start, screenSize, canTakeScreenshots, ownData);
        }
        catch
        {
            ownData?.Dispose();
            throw;
        }
    }
}

/// <summary>A game that runs without a window, as fast as it can. Create it with <see cref="HeadlessGame.Start"/>.</summary>
/// <typeparam name="TGame">The game's class.</typeparam>
public sealed class HeadlessGame<TGame> : IDisposable
    where TGame : Game
{
    private readonly GameSettings settings;
    private readonly GameData? ownData;
    private readonly int seed;
    private readonly GameWindow window = new(window: null, licenses: null);
    private readonly ScreenSize screenSize;
    private readonly InputState input;
    private readonly PlatformSession? platform;
    private readonly GraphicsDevice graphics;
    private readonly ImageRenderer? renderer;
    private readonly Frame frame;
    private readonly SilentSpeakers speakers;
    private readonly ChosenFiles chosenFiles = ChosenFiles.InMemory();
    private readonly List<PlayedSound> playedSounds = [];

    private readonly GamepadVibration vibration = new();
    private readonly List<PlayedVibration> playedVibrations = [];

    /// <summary>The first vibration that was not stopped. Stops concern only those from here on.</summary>
    private int firstRunningVibration;

    /// <summary>Where the sounds that were not stopped are in the list, by the number that the mixer gave them.</summary>
    private readonly Dictionary<long, int> placesByNumber = [];

    /// <summary>The step that runs now, or the last one that did. 0 while the game loads.</summary>
    private long currentStep;

    private bool isDisposed;

    internal HeadlessGame(
        Func<GameStart, TGame> createGame, GameStart start, ScreenSize? screenSize, bool canTakeScreenshots, GameData? ownData)
    {
        this.ownData = ownData;
        seed = start.Random.Seed;
        settings = GameSettings.From(start.Data);
        this.screenSize = (screenSize ?? settings.WindowSize) with { ArtPixelsPerUnit = settings.ArtPixelsPerUnit };
        input = new InputState(settings.ActionNames, this.screenSize);
        Game = createGame(start) ?? throw new ArgumentException("createGame gave null instead of a game.", nameof(createGame));

        try
        {
            if (canTakeScreenshots)
            {
                platform = new PlatformSession();
                graphics = new GraphicsDevice(debugMode: false);
                renderer = new ImageRenderer(
                    graphics, this.screenSize, new EdgeSmoothing(settings.SmoothsEdges, Console.Error));
            }
            else
            {
                graphics = GraphicsDevice.CreateWithoutCard();
            }

            graphics.WaitsForPictures = true;
            frame = new Frame(graphics);
            SoundMixer mixer = CreateMixer();
            speakers = new SilentSpeakers(mixer, settings.StepsPerSecond);
            vibration.Asked = RememberVibration;
            vibration.Stopped = RememberVibrationStop;
            Game.Load(new GameDevices(graphics, mixer, window, vibration));
        }
        catch
        {
            CloseDevices();
            throw;
        }
    }

    /// <summary>Gets the game, so that a test can look at it.</summary>
    public TGame Game { get; }

    /// <summary>Gets how many steps have run.</summary>
    public long StepCount { get; private set; }

    /// <summary>Gets whether the game closed its window. No more steps run after that.</summary>
    public bool IsClosed => window.IsCloseRequested;

    /// <summary>Gets every effect, every spoken line and all music that the game has started so far, in order.</summary>
    /// <remarks>
    /// Nothing is heard, but a test can check that the right sound plays at the right moment. Music that the game asks for in
    /// every step is here only once, until other music starts or it is stopped and starts again.<br/>
    /// When a sound is stopped before its end, its entry gets a <see cref="PlayedSound.StoppedStep"/>.
    /// </remarks>
    public IReadOnlyList<PlayedSound> PlayedSounds => playedSounds;

    /// <summary>Gets every vibration that the game has asked for so far, in order. A real gamepad never vibrates here.</summary>
    public IReadOnlyList<PlayedVibration> PlayedVibrations => playedVibrations;

    /// <summary>Gets what the program asked with <see cref="GameWindow.AskForFile"/> so far, in order. A script answers.</summary>
    public IReadOnlyList<FileQuestion> FileQuestions => window.FileQuestions;

    /// <summary>Gets the folders that the program would have shown with <see cref="GameWindow.ShowFolder"/> so far, in order.</summary>
    public IReadOnlyList<string> OpenedFolders => window.UnopenedFolders;

    /// <summary>Gets the pages on the web that the program would have shown with <see cref="GameWindow.ShowWebPage"/> so far, in order.</summary>
    public IReadOnlyList<string> OpenedWebPages => window.UnopenedWebPages;

    /// <summary>Gets what the program wrote to files that the player chose, by their whole paths. The real files never change.</summary>
    public IReadOnlyDictionary<string, byte[]> WrittenFiles => chosenFiles.Written;

    /// <summary>Gets the text that the program copied last, or null when it copied none.</summary>
    public string? CopiedText => window.CopiedText;

    /// <summary>Gets what the keyboard is for at the moment. A script can type at any time, so a test may want to look.</summary>
    public TypingMode Typing => window.Typing;

    internal int StepsPerSecond => settings.StepsPerSecond;

    /// <summary>Runs steps with written input.</summary>
    /// <remarks>
    /// Each line is one instruction: <c>wait 30 steps</c>, <c>press launch</c>, <c>hold move-left and launch for 30 steps</c>,
    /// <c>hold move-left at 0.5 for 30 steps</c>, <c>move mouse to 640 360</c>, <c>lose focus</c> or
    /// <c>drop file songs/castle.txt</c>. A press takes two steps: one with the key down and one with it up. A mouse move, losing the
    /// focus and dropping a file take none. The path of a file can be a whole one, or begin at the current folder.<br/>
    /// For programs that let the player type there are also <c>type "Hello"</c>, <c>paste "Hello"</c>, <c>press key enter</c>,
    /// <c>press key left with shift</c>, <c>press key z with control</c> and <c>turn wheel down 2</c>, which take one step each, and
    /// <c>answer open-song with songs/castle.txt</c>, <c>cancel open-song</c> and <c>ask to close</c>, which take none.
    /// </remarks>
    /// <param name="script">The instructions.</param>
    /// <param name="afterStep">Called after every step, for example to check something that must always be true.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the script has mistakes. The message lists all of them.
    /// </exception>
    public void Play(string script, Action? afterStep = null)
    {
        ArgumentNullException.ThrowIfNull(script);
        Play(InputScript.Read(script, "script", settings.ActionNames, settings.StepsPerSecond, seed), afterStep);
    }

    /// <summary>Runs steps with recorded input.</summary>
    /// <param name="recording">What the player does. The game must have started with its seed.</param>
    /// <param name="afterStep">Called after every step, for example to check something that must always be true.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the recording was made with another seed or speed, or has an action that the game does not have.
    /// </exception>
    public void Play(InputRecording recording, Action? afterStep = null)
    {
        ArgumentNullException.ThrowIfNull(recording);
        InputPath.ThrowIfOtherSpeed(settings, recording);

        if (recording.Seed != seed)
        {
            throw new ShvlchckException(
                InputErrorCodes.RecordingFailed,
                $"The recording was made with the seed {recording.Seed}, but the game started with {seed}, so it would not be the "
                    + "same game. Give HeadlessGame.Start the seed of the recording.");
        }

        foreach (InputState stepInput in recording.Play(input, chosenFiles))
        {
            if (IsClosed)
            {
                return;
            }

            currentStep = StepCount + 1;
            speakers.PlayStep();
            StepTime time = new(StepCount, settings.StepsPerSecond);
            Game.Update(time, stepInput);
            vibration.EndStep(time.StepSeconds);
            StepCount++;
            afterStep?.Invoke();
        }
    }

    /// <summary>Asks the game for its state, which is what it adds in <see cref="Engine.Game.ReportState"/>.</summary>
    /// <returns>The state. <see cref="GameState.ToJson"/> makes it readable, and easy to compare.</returns>
    public GameState GetState()
    {
        GameState state = new();
        Game.ReportState(state);
        return state;
    }

    /// <summary>Draws the game the way the last step left it.</summary>
    /// <returns>The picture. <see cref="Image.SavePng"/> saves it.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the game was started without <c>canTakeScreenshots: true</c>.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the graphics card fails.
    /// </exception>
    public Image TakeScreenshot()
    {
        if (renderer is null)
        {
            throw new InvalidOperationException(
                "This game cannot draw, because it was started without the graphics card. Use HeadlessGame.Start(..., "
                    + "canTakeScreenshots: true).");
        }

        DrawFrame();
        return renderer.Draw(frame);
    }

    /// <summary>Ends the game. Calling it again does nothing.</summary>
    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;
        CloseDevices();
        ownData?.Dispose();
    }

    /// <summary>Lets the game draw, so that its mistakes are noticed also when nobody wants a picture.</summary>
    internal void DrawFrame()
    {
        // A blend of 1 shows the game exactly as the last step left it.
        frame.Begin(blend: 1f, screenSize);
        Game.Draw(frame);
        frame.ThrowIfWrong();
    }

    private SoundMixer CreateMixer()
    {
        return new SoundMixer { SoundStarted = RememberSound, SoundStopped = RememberStop };
    }

    private void RememberSound(StartedSound sound)
    {
        placesByNumber.Add(sound.Number, playedSounds.Count);
        playedSounds.Add(new PlayedSound(currentStep, sound.File, sound.IsMusic, sound.Volume, sound.Pan, sound.Pitch)
        {
            IsLoop = sound.IsLoop,
            IsVoice = sound.IsVoice,
        });
    }

    private void RememberStop(long soundNumber)
    {
        if (placesByNumber.Remove(soundNumber, out int index))
        {
            playedSounds[index] = playedSounds[index] with { StoppedStep = currentStep };
        }
    }

    private void RememberVibration(float slow, float quick, float seconds)
    {
        playedVibrations.Add(new PlayedVibration(currentStep, slow, quick, seconds));
    }

    private void RememberVibrationStop()
    {
        float stepSeconds = 1f / settings.StepsPerSecond;

        for (int index = firstRunningVibration; index < playedVibrations.Count; index++)
        {
            PlayedVibration played = playedVibrations[index];

            if ((currentStep - played.Step) * stepSeconds < played.Seconds - (stepSeconds / 2f))
            {
                playedVibrations[index] = played with { StoppedStep = currentStep };
            }
        }

        firstRunningVibration = playedVibrations.Count;
    }

    /// <summary>Some can still be missing when the start failed.</summary>
    private void CloseDevices()
    {
        renderer?.Dispose();
        ((IDisposable?)graphics)?.Dispose();
        platform?.Dispose();
    }
}
