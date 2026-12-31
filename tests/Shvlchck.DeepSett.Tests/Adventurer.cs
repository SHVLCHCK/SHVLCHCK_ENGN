// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.DeepSett.Tests.Fighting;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;
using Shvlchck.Travel;

namespace Shvlchck.DeepSett.Tests;

/// <summary>
/// Plays the real game without a window, as a player does: on foot, with the keys, and with nothing given to it. It knows where things
/// are, fights with <see cref="PracticedPlayer"/> and <see cref="BadgerPlayer"/>, and rests at a fire when it is hurt. When it is
/// beaten it is back at the last save, and whatever it was doing stops, so that its caller can decide again what to do next.
/// </summary>
internal sealed class Adventurer : IDisposable
{
    private const int MostStepsOfAWalk = 60 * 120;
    private const int MostStepsOfAFight = 60 * 240;

    private static readonly (string Action, int Columns, int Rows)[] Directions =
        [("move-up", 0, 1), ("move-right", 1, 0), ("move-down", 0, -1), ("move-left", -1, 0)];

    private readonly GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
    private readonly HeadlessGame<DeepSettGame> game;
    private readonly Dictionary<string, AreaFile> areas;

    /// <param name="playerFiles">Where the game is saved, so that a test can go on with it later. Without it, nobody else sees it.</param>
    /// <param name="isExported">Whether it plays the game as a player gets it, without the keys for developing.</param>
    public Adventurer(PlayerFiles? playerFiles = null, bool isExported = false)
    {
        game = HeadlessGame.Start(
            start => new DeepSettGame(start), playerFiles: playerFiles ?? PlayerFiles.InMemory(), isExported: isExported);
        MusicSteps = new MusicRecording(() => (Game.Music.Player, Game.Music.Volume));
        Files = GameFiles.Read(data, stepsPerSecond: 60);
        areas = AreasFile.Read(data).Areas.ToDictionary(fileName => fileName, fileName => data.Read(fileName, AreaFile.Format));
        Play("press menu-select");
    }

    public GameFiles Files { get; }

    public DeepSettGame Game => game.Game;

    /// <summary>Gets what the songs were asked for since the beginning.</summary>
    public MusicListener Music { get; } = new();

    /// <summary>Gets in which steps the music changed since the beginning.</summary>
    public MusicRecording MusicSteps { get; }

    public double MinutesPlayed => game.StepCount / 60.0 / 60.0;

    public int TimesBeaten => Game.Run.BeatenCount;

    private AreaRun Run => Game.Run;

    private Area Area => Game.Run.Area;

    private string AreaFileName => areas.Single(area => area.Value.Name == Area.Name).Key;

    public void Dispose()
    {
        game.Dispose();
        data.Dispose();
    }

    public bool Knows(string fact)
    {
        return Game.Playthrough!.Memory.HasFact(fact);
    }

    /// <summary>Walks to a villager, and listens to the end. Where there is a choice, it takes the first answer.</summary>
    public void TalkTo(string areaFileName, string villager)
    {
        if (GoTo(areaFileName) && WalkUpTo(FindMark(villager), () => Run.CanTalkTo?.Mark == villager))
        {
            ListenToTheEnd();
        }
    }

    /// <summary>Walks to the honeyguide of this area, and listens to it.</summary>
    public void AskTheHoneyguide()
    {
        if (WalkTo(GetMiddle(FindMark(AreaMark.Honeyguide)), () => Run.CanTalkTo?.Mark == AreaMark.Honeyguide))
        {
            Play("press use\nwait 5 steps");
            Assert.True(IsTalking(), "The honeyguide said nothing.");
            ListenToTheEnd();
        }
    }

    /// <summary>Opens the chest of an area in which an item is.</summary>
    public void OpenChestWith(string areaFileName, string item)
    {
        if (GoTo(areaFileName))
        {
            Open(Area.Chests.Single(chest => chest.Value == item).Key);
        }
    }

    /// <summary>Digs where an item lies.</summary>
    public void DigUp(string areaFileName, string item)
    {
        if (GoTo(areaFileName))
        {
            Dig(Area.Buried.Single(find => find.Value == item).Key);
        }
    }

    /// <summary>Goes through the ways between the areas until it is in one of them.</summary>
    /// <returns>Whether it got there. Not when it was beaten on the way.</returns>
    public bool GoTo(string areaFileName)
    {
        while (AreaFileName != areaFileName)
        {
            if (Run.Hero.HitsLeft < Run.Hero.MostHits)
            {
                RestAtAFire();
            }

            string exit = FindFirstExit(AreaFileName, areaFileName);
            string before = Area.Name;

            if (!WalkTo(GetMiddle(FindMark(exit)), () => Area.Name != before))
            {
                return false;
            }

            Play("wait 90 steps");
        }

        return true;
    }

    /// <summary>Fights the badger in its den until it gives up, or until the badger wins.</summary>
    public void DriveOffTheBadger(string areaFileName)
    {
        if (!GoTo(areaFileName))
        {
            return;
        }

        BadgerPlayer player = new(Run);
        int beaten = TimesBeaten;

        for (int step = 0; step < MostStepsOfAFight && TimesBeaten == beaten && Run.Badger is { IsDrivenOff: false }; step++)
        {
            Press(player.Choose());
        }
    }

    private void RestAtAFire()
    {
        (int Column, int Row)[] fires = [.. ListTiles().Where(tile => Area.GetMark(tile.Column, tile.Row) == AreaMark.Campfire)];

        if (fires.Length > 0 && WalkUpTo(fires[0], () => Run.CanRest))
        {
            Play("press use\nwait 10 steps");
        }
    }

    /// <summary>Gives the mark of the exit with which the shortest way to another area begins.</summary>
    private string FindFirstExit(string from, string to)
    {
        Queue<(string Area, string FirstExit)> toVisit = new(areas[from].Exits!.Select(exit => (exit.Value.LeadsTo, exit.Key)));
        HashSet<string> known = [from];

        while (toVisit.TryDequeue(out (string Area, string FirstExit) way))
        {
            if (way.Area == to)
            {
                return way.FirstExit;
            }

            if (known.Add(way.Area))
            {
                foreach (AreaExit exit in areas[way.Area].Exits?.Values ?? [])
                {
                    toVisit.Enqueue((exit.LeadsTo, way.FirstExit));
                }
            }
        }

        throw new InvalidOperationException($"No way leads from {from} to {to}.");
    }

    private void Open((int Column, int Row) tile)
    {
        if (Area.IsClosed(tile.Column, tile.Row) && WalkUpTo(tile, () => Run.CanOpen == tile))
        {
            Play("press use\nwait 10 steps");
        }
    }

    private void Dig((int Column, int Row) tile)
    {
        int beaten = TimesBeaten;

        for (int tries = 0; tries < 20 && TimesBeaten == beaten && Area.CanDig(tile.Column, tile.Row); tries++)
        {
            bool isThere = Area.Map.GetShape(tile.Column, tile.Row) == TileShape.Empty
                ? WalkTo(GetMiddle(tile), () => Run.CanDig == tile)
                : WalkUpTo(tile, () => Run.CanDig == tile);

            if (isThere)
            {
                Play("press use\nwait 60 steps");
            }
        }
    }

    /// <summary>Walks to a free tile beside another one, and pushes against what is on that one.</summary>
    private bool WalkUpTo((int Column, int Row) tile, Func<bool> isThere)
    {
        ClearTheWayTo(tile);

        foreach ((string action, int columns, int rows) in Directions)
        {
            (int Column, int Row) beside = (tile.Column - columns, tile.Row - rows);

            if (IsWalkable(beside) && CanReach(GetMiddle(beside)))
            {
                return WalkTo(GetMiddle(beside) + (new Vector2(columns, rows) * 0.45f), isThere, action);
            }
        }

        throw new InvalidOperationException($"No free tile beside {tile} in {Area.Name} can be reached from {Run.Hero.Feet}.");
    }

    /// <summary>Opens doors and digs heaps of earth that are between it and a tile, as long as it has what it needs.</summary>
    private void ClearTheWayTo((int Column, int Row) goal)
    {
        while (!IsBesideOrReached(goal))
        {
            (int Column, int Row)[] obstacles = [.. ListTiles().Where(tile => tile != goal && IsInTheWayAndCanBeRemoved(tile))
                .Where(tile => Directions.Any(side => IsReachable((tile.Column - side.Columns, tile.Row - side.Rows))))];

            if (obstacles.Length == 0)
            {
                return;
            }

            (int Column, int Row) obstacle = obstacles[0];

            if (Area.Doors.ContainsKey(obstacle))
            {
                Open(obstacle);
            }
            else
            {
                Dig(obstacle);
            }

            if (IsInTheWayAndCanBeRemoved(obstacle))
            {
                return;
            }
        }
    }

    private bool IsInTheWayAndCanBeRemoved((int Column, int Row) tile)
    {
        bool isDoorWithKey = Area.Doors.TryGetValue(tile, out string? key) && Area.IsClosed(tile.Column, tile.Row) && Game.Inventory!.Has(key);
        return isDoorWithKey
            || (Area.GetMark(tile.Column, tile.Row) == AreaMark.EarthHeap && Area.CanDig(tile.Column, tile.Row));
    }

    private bool IsBesideOrReached((int Column, int Row) goal)
    {
        return IsReachable(goal) || Directions.Any(side => IsReachable((goal.Column - side.Columns, goal.Row - side.Rows)));
    }

    private bool IsReachable((int Column, int Row) tile)
    {
        return IsWalkable(tile) && CanReach(GetMiddle(tile));
    }

    private bool IsWalkable((int Column, int Row) tile)
    {
        return Area.Map.Contains(tile.Column, tile.Row) && Area.Map.GetShape(tile.Column, tile.Row) == TileShape.Empty;
    }

    private bool CanReach(Vector2 place)
    {
        WayFinder way = new(Area.Map, Files.Rules.Walk.Box);
        way.SetGoal(place);
        return way.CountTilesLeft(Run.Hero.Feet) != WayFinder.NoWay;
    }

    /// <param name="goal">Where to go, as the middle of her box.</param>
    /// <param name="isThere">When to stop.</param>
    /// <param name="push">What to hold once she is there, or null to try all directions in turn.</param>
    /// <returns>Whether she got there. Not when she was beaten on the way.</returns>
    private bool WalkTo(Vector2 goal, Func<bool> isThere, string? push = null)
    {
        int beaten = TimesBeaten;
        Area area = Area;

        // A way through an exit is allowed to change the area, so look at that first.
        if (!isThere() && !CanReach(goal))
        {
            ClearTheWayTo(((int)goal.X, (int)goal.Y));
        }

        WayFinder way = new(Area.Map, Files.Rules.Walk.Box);
        way.SetGoal(goal);

        for (int step = 0; step < MostStepsOfAWalk && !isThere(); step++)
        {
            // Whoever is after her has to be dealt with first, because she cannot dig or open anything before that.
            FightOffFollowers();

            if (TimesBeaten != beaten)
            {
                return false;
            }

            if (isThere())
            {
                break;
            }

            Vector2 feet = Run.Hero.Feet;
            Vector2 next = way.FindNextFeet(feet)
                ?? throw new InvalidOperationException($"No way leads from {feet} to {goal} in {area.Name}.");
            Vector2 left = next - feet;
            List<string> held = [];

            if (Math.Abs(left.X) > 0.05f)
            {
                held.Add(left.X > 0f ? "move-right" : "move-left");
            }

            if (Math.Abs(left.Y) > 0.05f)
            {
                held.Add(left.Y > 0f ? "move-up" : "move-down");
            }

            if (held.Count == 0)
            {
                held.Add(push ?? Directions[step % Directions.Length].Action);
            }

            Play($"hold {string.Join(" and ", held)} for 1 step");
        }

        Assert.True(isThere(), $"She did not get to {goal} in {area.Name}, and stands at {Run.Hero.Feet}.");
        return true;
    }

    private void FightOffFollowers()
    {
        if (!Run.Enemies.IsAnyoneAfterHero)
        {
            return;
        }

        PracticedPlayer player = new(Run, Files.Rules.Walk.Box);
        int beaten = TimesBeaten;

        for (int step = 0; step < MostStepsOfAFight && Run.Enemies.IsAnyoneAfterHero && TimesBeaten == beaten; step++)
        {
            Press(player.Choose());
        }

        // Somebody who was beaten lies for a moment before she is back at the last save.
        Play("wait 200 steps");
    }

    private void Press(in HeroInput input)
    {
        string[] held =
        [
            .. input.Steering.X > 0.3f ? ["move-right"] : input.Steering.X < -0.3f ? ["move-left"] : Array.Empty<string>(),
            .. input.Steering.Y > 0.3f ? ["move-up"] : input.Steering.Y < -0.3f ? ["move-down"] : Array.Empty<string>(),
            .. input.IsSwingPressed ? ["swing"] : Array.Empty<string>(),
            .. input.IsRollPressed ? ["roll"] : Array.Empty<string>(),
            .. input.IsUsePressed ? ["use"] : Array.Empty<string>(),
        ];
        Play(held.Length == 0 ? "wait 1 step" : $"hold {string.Join(" and ", held)} for 1 step");
    }

    private void Play(string script)
    {
        game.Play(script, afterStep: () =>
        {
            Music.Listen(Game);
            MusicSteps.Listen(game.StepCount);
        });
    }

    private bool IsTalking()
    {
        return game.GetState().ToJson().Contains("\"isTalking\": true", StringComparison.Ordinal);
    }

    private void ListenToTheEnd()
    {
        Play("press use\nwait 5 steps");

        for (int press = 0; press < 100 && IsTalking(); press++)
        {
            Play("press use\nwait 5 steps");
        }

        Assert.False(IsTalking(), "The conversation did not end.");
    }

    private (int Column, int Row) FindMark(string mark)
    {
        foreach ((int Column, int Row) tile in ListTiles())
        {
            if (Area.GetMark(tile.Column, tile.Row) == mark)
            {
                return tile;
            }
        }

        throw new InvalidOperationException($"The area {Area.Name} has no tile with the mark '{mark}'.");
    }

    private IEnumerable<(int Column, int Row)> ListTiles()
    {
        for (int column = 0; column < Area.Map.Columns; column++)
        {
            for (int row = 0; row < Area.Map.Rows; row++)
            {
                yield return (column, row);
            }
        }
    }

    private static Vector2 GetMiddle((int Column, int Row) tile)
    {
        return new Vector2(tile.Column + 0.5f, tile.Row + 0.5f);
    }
}
