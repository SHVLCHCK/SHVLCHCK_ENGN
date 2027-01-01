// 270101_code
// 270101_documentation
using System.Reflection;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Core.Input;
using Shvlchck.Core.Portable;
using Shvlchck.Engine.Intro;
using Shvlchck.Graphics;
using Shvlchck.Platform;

namespace Shvlchck.Engine;

/// <summary>Starts games.</summary>
public static class GameRunner
{
    /// <summary>The seed when nobody chose one and the game must repeat.</summary>
    internal const int DefaultSeed = 0;

    /// <summary>Runs a game. This is all that a game's <c>Program.cs</c> needs.</summary>
    /// <remarks>
    /// It reads <c>game.json</c> and <c>input.json</c>, opens the window and runs until the player closes it. The arguments can
    /// ask for something else instead: <c>--show-boxes</c> sets <see cref="GameStart.ShowsBoxes"/>, <c>--intro</c> shows the engine's intro
    /// first, <c>--record</c> and <c>--play</c> save and show what a player does, and the run command uses <c>--headless</c> to play without
    /// a window. An exported game ignores all arguments.<br/>
    /// Call this from the program's <c>Main</c> method, because macOS allows windows only on that thread.
    /// </remarks>
    /// <typeparam name="TGame">The game's class. Its data is looked for next to the project that has this class.</typeparam>
    /// <param name="args">The arguments of the program.</param>
    /// <param name="createGame">Creates the game, such as <c>start => new MyGame(start)</c>.</param>
    /// <returns>The number that the program must return. It is 0 when everything went well.</returns>
    public static int Run<TGame>(string[] args, Func<GameStart, TGame> createGame)
        where TGame : Game
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(createGame);

        return DevelopmentOptions.AreIncluded
            ? RunForDevelopment(args, createGame)
            : new ExportedGame().Run(typeof(TGame).Assembly, data => PlayExported(typeof(TGame).Assembly, data, createGame));
    }

    private static int RunForDevelopment<TGame>(string[] args, Func<GameStart, TGame> createGame)
        where TGame : Game
    {
        try
        {
            GameArguments arguments = GameArguments.Parse(args);
            using GameData data = GameData.Open(typeof(TGame).Assembly);

            if (arguments is HeadlessArguments headless)
            {
                return new HeadlessRun(headless, data, Console.Out, Console.Error).Run(createGame);
            }

            RunInWindow(arguments, data, createGame);
            return GameExitCode.Success;
        }
        catch (WrongArgumentsException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return GameExitCode.WrongUsage;
        }
        catch (ShvlchckException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return GameExitCode.Failed;
        }
    }

    private static void RunInWindow<TGame>(GameArguments arguments, GameData data, Func<GameStart, TGame> createGame)
        where TGame : Game
    {
        GameSettings settings = GameSettings.From(data);

        switch (arguments)
        {
            case RecordArguments record:
                Record(data, settings, createGame, record.RecordingPath, arguments.ShowsBoxes);
                break;

            case PlayBackArguments playBack:
                InputRecording recording = InputPath.Load(playBack.InputPath, settings, seed: null);
                InputState input = new(settings.ActionNames, settings.WindowSize);
                RunInWindow(
                    createGame(CreateRepeatableStart(data, recording.Seed, arguments.ShowsBoxes)),
                    data,
                    settings,
                    (_, _) => new RecordedInput(recording, input),
                    isPlayingRecording: true);
                break;

            default:
                GameFile game = data.ReadGameFile();
                PlayerFiles files = PlayerFiles.ForGame(game);
                EngineIntro? intro = arguments is PlayArguments { ShowsIntro: true }
                    ? EngineIntro.ForDevelopment(typeof(TGame).Assembly, game, files, data)
                    : null;
                Play(data, settings, files, createGame, arguments.ShowsBoxes, intro: intro);
                break;
        }
    }

    /// <summary>Runs an exported game. Its files can be beside it, and its player can have changed the game's own.</summary>
    private static void PlayExported(Assembly program, GameData data, Func<GameStart, Game> createGame)
    {
        // The game's own file says where the player's files are, whatever somebody changed.
        GameFile game = data.ReadGameFile();
        PlayerFiles files = new PlayerFilesOpener(SystemDesktop.ShowNotice, SystemDesktop.Ask)
            .Open(PlayerFiles.ForExportedGame(game, ProgramPlace.FindCurrent(), data), game.Title);
        ChangedFilesGuard guard = new(data, game.Title, SystemDesktop.ShowNotice);
        EngineIntro? intro = EngineIntroSwitch.IsIncluded ? EngineIntro.ForExportedGame(program, game, files, data) : null;
        guard.Run(() => Play(data, GameSettings.From(data), files, createGame, tellProblems: guard.TellProblems, intro: intro));
    }

    /// <summary>Runs the game for someone who wants to play, with the player's own files.</summary>
    private static void Play(
        GameData data,
        GameSettings settings,
        PlayerFiles files,
        Func<GameStart, Game> createGame,
        bool showsBoxes = false,
        Action? tellProblems = null,
        EngineIntro? intro = null)
    {
        GameStart start = new(
            data, files, new RandomNumbers(ChooseSeed()), isExported: !DevelopmentOptions.AreIncluded, showsBoxes);
        RunInWindow(createGame(start), data, settings, CreateLiveInput, tellProblems: tellProblems, intro: intro);

        IStepInput CreateLiveInput(PlatformWindow window, GameWindow gameWindow)
        {
            return new LiveInput(window, start.Controls, settings.ArtPixelsPerUnit, gameWindow);
        }
    }

    /// <summary>Runs the game and writes down what the player does.</summary>
    internal static void Record(GameData data, GameSettings settings, Func<GameStart, Game> createGame, string path, bool showsBoxes = false)
    {
        int seed = ChooseSeed();
        InputRecorder recorder = new(settings.ActionNames, settings.StepsPerSecond, seed);
        GameStart start = CreateRepeatableStart(data, seed, showsBoxes);

        new RecordingSession(path, Console.Error).Run(recorder, () => RunInWindow(
            createGame(start),
            data,
            settings,
            (window, gameWindow) => new RecordingInput(
                new LiveInput(window, start.Controls, settings.ArtPixelsPerUnit, gameWindow), recorder)));
    }

    /// <summary>Runs a game in its window for a test that plays there as a person would, with the real loop, its clock and the real input.</summary>
    /// <remarks>
    /// Nothing is heard, and the game opens no other programs and copies nothing. Only the program <c>tools/Shvlchck.Walk</c> and tests call
    /// this, so an exported game does not have it.
    /// </remarks>
    /// <param name="data">The game's data.</param>
    /// <param name="files">Where the files of the player are. Never give it those of a real player.</param>
    /// <param name="random">The random numbers, which the test can start again.</param>
    /// <param name="createGame">Creates the game.</param>
    /// <param name="watch">Gets the game when it is loaded, and gives what the loop controls in place of it.</param>
    internal static void RunWatched(
        GameData data, PlayerFiles files, RandomNumbers random, Func<GameStart, Game> createGame, Func<OpenedGame, IGameLoopHost> watch)
    {
        GameSettings settings = GameSettings.From(data);
        GameStart start = new(data, files, random, isExported: false);
        RunInWindow(
            createGame(start),
            data,
            settings,
            (window, gameWindow) => new LiveInput(window, start.Controls, settings.ArtPixelsPerUnit, gameWindow),
            watch: (game, window, host) => watch(new OpenedGame(game, window, host, start.Controls)));
    }

    private static void RunInWindow(
        Game game,
        GameData data,
        GameSettings settings,
        Func<PlatformWindow, GameWindow, IStepInput> createInput,
        bool isPlayingRecording = false,
        Action? tellProblems = null,
        EngineIntro? intro = null,
        Func<Game, PlatformWindow, WindowedGame, IGameLoopHost>? watch = null)
    {
        // An exported game leaves out everything that depends on this.
        bool isWatched = DevelopmentOptions.AreIncluded && watch is not null;

        // These close in the opposite order, which SDL needs: the devices, then the window, then SDL itself.
        using PlatformSession platform = new();
        using PlatformWindow window = new(settings.Title, settings.WindowWidth, settings.WindowHeight, settings.WindowGrowsWithDisplay);
        using GraphicsDevice graphics = new(debugMode: false);
        using WindowRenderer renderer = new(graphics, window, new EdgeSmoothing(settings.SmoothsEdges, Console.Error));

        if (EngineIntroSwitch.IsIncluded && intro is not null)
        {
            intro.PlayOnce(window, renderer);

            if (window.IsCloseRequested)
            {
                return;
            }
        }

        SoundMixer mixer = new();
        using SoundDevice? soundDevice = isWatched ? null : Speakers.TryOpen(mixer, Console.Error);
        SilentSpeakers? silentSpeakers = soundDevice is null ? new SilentSpeakers(mixer, settings.StepsPerSecond) : null;

        LicenseNotices? licenses = isWatched ? null : LicenseNotices.For(game.GetType().Assembly, data.ReadGameFile().Id);
        GameWindow gameWindow = new(window, licenses, isPlayingRecording, isWatched);
        GamepadVibration vibration = new();
        game.Load(new GameDevices(graphics, mixer, gameWindow, vibration));

        // Whoever watches a recording did not play it, so their gamepad stays still.
        VibrationSender sender = new(vibration, isPlayingRecording ? null : window.Input.Vibrate);
        WindowedGame windowedGame = new(
            game,
            window,
            gameWindow,
            createInput(window, gameWindow),
            renderer,
            new Frame(graphics),
            mixer,
            soundDevice,
            silentSpeakers,
            sender,
            settings.ArtPixelsPerUnit,
            tellProblems);

        try
        {
            IGameLoopHost host = DevelopmentOptions.AreIncluded && watch is not null ? watch(game, window, windowedGame) : windowedGame;

            // A watcher lets go of the window before it closes.
            using IDisposable? watcher = isWatched ? host as IDisposable : null;
            new GameLoop(host, TimeProvider.System, settings.StepsPerSecond).Run();
        }
        finally
        {
            sender.Stop();
        }
    }

    /// <summary>The player's own files could be different each time, so a game that must repeat never sees them. Only development repeats games.</summary>
    private static GameStart CreateRepeatableStart(GameData data, int seed, bool showsBoxes)
    {
        return new GameStart(data, PlayerFiles.InMemory(), new RandomNumbers(seed), isExported: false, showsBoxes);
    }

    /// <summary>The one place where chance enters the engine. Everything else follows from this number.</summary>
    private static int ChooseSeed()
    {
        return Random.Shared.Next();
    }
}
