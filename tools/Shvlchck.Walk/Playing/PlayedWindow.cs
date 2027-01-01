// 270101_code
// 270101_documentation
using System.Collections;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Platform;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Playing;

/// <summary>Lets the person play in the real window of a game. In each step of the game, they do a little before the game goes on.</summary>
/// <remarks>So the same walk does the same in the same step each time, although the window runs with the real clock.</remarks>
internal sealed class PlayedWindow : IGameLoopHost, IDisposable
{
    /// <summary>All rules of the games begin with this number at each stop.</summary>
    public const int Seed = 1;

    private readonly IGameLoopHost game;
    private readonly GameWalk walk;
    private readonly PretendPlayer hands;
    private readonly Person person;
    private readonly RandomNumbers random;
    private readonly Queue<Stop> left;
    private readonly List<Visit> visits;
    private readonly Action<Stop> begins;
    private Visit? current;
    private Doings? doings;
    private bool isGoingHome;

    /// <param name="opened">The game in its window.</param>
    /// <param name="walk">The walk through this game.</param>
    /// <param name="random">The random numbers of the game.</param>
    /// <param name="left">The stops that are left. Each one is taken out when the person begins it.</param>
    /// <param name="visits">Gets what happened at each stop.</param>
    /// <param name="begins">Called at the beginning of each stop.</param>
    private PlayedWindow(
        OpenedGame opened, GameWalk walk, RandomNumbers random, Queue<Stop> left, List<Visit> visits, Action<Stop> begins)
    {
        this.begins = begins;
        game = opened.Host;
        this.walk = walk;
        this.random = random;
        this.left = left;
        this.visits = visits;
        hands = new PretendPlayer(opened.Window);
        person = new Person(opened, hands);
    }

    public bool IsCloseRequested => IsDone || game.IsCloseRequested;

    public bool IsMinimized => game.IsMinimized;

    private bool IsDone { get; set; }

    /// <summary>Walks through a game. When the game breaks, it is opened again for the stops that are left.</summary>
    /// <param name="walk">The walk.</param>
    /// <param name="stops">The stops that count this time.</param>
    /// <param name="playerFolder">A folder for the files of the pretend player. Saved games of a real player are never touched.</param>
    /// <param name="begins">Called at the beginning of each stop, such as to say how far the walk is.</param>
    /// <returns>What happened at each stop.</returns>
    /// <exception cref="WindowClosedException">Thrown when somebody closed the window.</exception>
    public static IReadOnlyList<Visit> Walk(GameWalk walk, IReadOnlyList<Stop> stops, string playerFolder, Action<Stop> begins)
    {
        Queue<Stop> left = new(stops);
        List<Visit> visits = [];

        while (left.Count > 0)
        {
            int before = left.Count;

            try
            {
                OpenAndWalk(walk, left, visits, playerFolder, begins);
            }
            catch (Exception exception) when (exception is not WindowClosedException && left.Count < before)
            {
                visits[^1].Problems.Add($"The game stopped with an error: {exception.Message}");
            }
        }

        return visits;
    }

    public void ReadInput()
    {
        game.ReadInput();
    }

    public void WaitWhileMinimized()
    {
        game.WaitWhileMinimized();
    }

    public void RunStep(StepTime time)
    {
        if (IsCloseRequested)
        {
            return;
        }

        GoOn();

        if (!IsDone)
        {
            // What the person did now reaches the game in this step, and not in one that depends on the speed of the computer.
            game.ReadInput();
            game.RunStep(time);
        }
    }

    public void DrawFrame(float blend)
    {
        game.DrawFrame(blend);
    }

    public void Dispose()
    {
        hands.Dispose();
    }

    private static void OpenAndWalk(GameWalk walk, Queue<Stop> left, List<Visit> visits, string playerFolder, Action<Stop> begins)
    {
        RandomNumbers random = new(Seed);
        PlayedWindow? window = null;
        PretendPlayer.PrepareQuietWindow();

        try
        {
            using GameData data = GameData.Open(walk.GameAssembly);
            GameRunner.RunWatched(
                data,
                PlayerFiles.InFolder(playerFolder),
                random,
                walk.CreateGame,
                opened => window = new PlayedWindow(opened, walk, random, left, visits, begins));
        }
        finally
        {
            window?.Dispose();
        }

        if (window is { IsDone: false, person.HasClosedWindow: false })
        {
            throw new WindowClosedException();
        }
    }

    private void GoOn()
    {
        try
        {
            while (doings?.GoOn() != true)
            {
                if (!BeginNext())
                {
                    IsDone = true;
                    return;
                }
            }
        }
        catch (LostException lost)
        {
            person.LetGo();
            current!.Problems.Add(lost.Message);

            // Without a way home the game is opened again.
            IsDone = isGoingHome;
            isGoingHome = true;
            doings = new Doings(walk.GoHome(person));
        }
    }

    private bool BeginNext()
    {
        isGoingHome = false;

        if (!left.TryDequeue(out Stop? stop))
        {
            return false;
        }

        begins(stop);
        current = new Visit(stop);
        visits.Add(current);
        doings = new Doings(Begin(current));
        return true;
    }

    private IEnumerable Begin(Visit visit)
    {
        random.Restart(Seed);
        yield return walk.Visit(visit, person);
    }
}
