// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.CommonGround.Green;

/// <summary>What the player wants in one step.</summary>
/// <param name="Way">Where the heroine goes. It is at most one long, and Y points up.</param>
/// <param name="IsSwinging">Whether she shall swing her shovel.</param>
/// <param name="IsRolling">Whether she shall roll.</param>
/// <param name="ChangeOfCrowd">1 for the next larger crowd, -1 for the next smaller one, or 0.</param>
internal readonly record struct GreenWish(Vector2 Way, bool IsSwinging = false, bool IsRolling = false, int ChangeOfCrowd = 0);

/// <summary>The rules of the green: a heroine with a shovel, and as many rats around her as the player wants. It draws nothing.</summary>
internal sealed class GreenField
{
    public const string Swing = "swing";
    public const string Roll = "roll";
    private const string Rat = "rat";
    private const string HeroineMark = "heroine";
    private const string ArrivalMark = "arrival";

    private readonly CrowdOfRats crowd;
    private readonly RandomNumbers random;
    private readonly int stepsPerSecond;
    private readonly Walker walker;
    private readonly Vector2[] arrivals;
    private readonly List<Vector2> freePlaces = [];
    private int sizeIndex;
    private float arriving;

    /// <param name="data">The game's data.</param>
    /// <param name="random">Decides where rats appear.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public GreenField(GameData data, RandomNumbers random, int stepsPerSecond)
    {
        this.random = random;
        this.stepsPerSecond = stepsPerSecond;
        GreenFile file = data.Read(GreenFile.FileName, GreenFile.Format);
        crowd = file.Rats;
        sizeIndex = crowd.Sizes.ToList().IndexOf(crowd.StartsWith);
        Map = TileMap.Load(data, GreenFile.FileName, file.Map, "map");
        Map.IsSolidAboveAndBelow = true;
        arrivals = [.. Map.Marks.Where(mark => mark.Name == ArrivalMark).Select(mark => mark.BottomCenter)];
        TileMark? start = Map.Marks.FirstOrDefault(mark => mark.Name == HeroineMark);

        if (sizeIndex < 0 || arrivals.Length == 0 || start is null)
        {
            throw DataMistake.In(
                GreenFile.FileName, $"'startsWith' has to be one of the 'sizes', and the map needs the marks '{HeroineMark}' and '{ArrivalMark}'.");
        }

        Moves = MovesFile.Load(data, GreenFile.MovesFileName);
        Fight = new Fight(stepsPerSecond, Map.IsLineFree);
        Rats = new EnemyGroup(Fight, EnemiesFile.Load(data, GreenFile.EnemiesFileName), Map, random, stepsPerSecond);
        walker = new Walker(Map, file.Walk, start.BottomCenter, stepsPerSecond);
        Vector2 body = new(file.Walk.Box.TilesWide, file.Walk.Box.TilesHigh);
        Heroine = Fight.Add(FightSide.Players, file.Heroine, Moves, body, walker.Feet);
        FindFreePlaces();
        FillAtOnce();
    }

    public TileMap Map { get; }

    public MovesFile Moves { get; }

    public Fight Fight { get; }

    public Fighter Heroine { get; }

    public EnemyGroup Rats { get; }

    /// <summary>How many rats there should be.</summary>
    public int WantedCount => crowd.Sizes[sizeIndex];

    /// <summary>How many rats were driven off.</summary>
    public int BeatenCount { get; private set; }

    /// <summary>Goes on by one step.</summary>
    /// <returns>Whether everybody moved. After a heavy hit, all stand still for a moment.</returns>
    public bool Step(in GreenWish wish)
    {
        Listen(wish);

        if (!Fight.BeginStep())
        {
            return false;
        }

        MoveHeroine(wish.Way);
        Rats.Step(Heroine);
        KeepCount();
        Fight.EndStep();
        CountBeaten();
        return true;
    }

    /// <summary>The fight remembers what the player wishes, also while everybody stands still.</summary>
    private void Listen(in GreenWish wish)
    {
        sizeIndex = Math.Clamp(sizeIndex + wish.ChangeOfCrowd, 0, crowd.Sizes.Count - 1);

        if (wish.Way != Vector2.Zero)
        {
            Heroine.TurnTo(wish.Way);
        }

        if (wish.IsSwinging)
        {
            Heroine.Wish(Swing);
        }

        if (wish.IsRolling)
        {
            Heroine.Wish(Roll);
        }
    }

    private void MoveHeroine(Vector2 way)
    {
        if (Heroine.IsCarried)
        {
            walker.Glide(Heroine.Velocity, helpsAroundCorners: true);
        }
        else if (Heroine.SpeedShare < 1f)
        {
            walker.StepWithoutTurning(way, Heroine.SpeedShare);
        }
        else
        {
            walker.Step(way);
        }

        Heroine.MoveTo(walker.Feet);
    }

    /// <summary>Lets new rats come from the edges while there are too few, and takes away the last ones while there are too many.</summary>
    private void KeepCount()
    {
        int count = Rats.All.Length;

        if (count > WantedCount)
        {
            Fight.Remove(Rats.All[^1].Fighter);
        }

        arriving = count < WantedCount ? arriving + (crowd.ArriveInSecond / stepsPerSecond) : 0f;

        for (; arriving >= 1f; arriving--)
        {
            Vector2 place = random.Pick(arrivals);

            if (Vector2.Distance(place, Heroine.Feet) >= crowd.TilesFromHeroine)
            {
                Rats.Add(Rat, place);
            }
        }
    }

    private void CountBeaten()
    {
        foreach (FightEvent happened in Fight.Events)
        {
            BeatenCount += happened.Kind == FightEventKind.Beaten ? 1 : 0;
        }
    }

    private void FindFreePlaces()
    {
        const float InsideTile = 0.3f;

        for (int row = 0; row < Map.Rows; row++)
        {
            for (int column = 0; column < Map.Columns; column++)
            {
                Vector2 place = new(column + 0.5f, row + InsideTile);

                if (Map.GetShape(column, row) == TileShape.Empty && Vector2.Distance(place, Heroine.Feet) >= crowd.TilesFromHeroine)
                {
                    freePlaces.Add(place);
                }
            }
        }
    }

    /// <summary>At the beginning the rats are everywhere, so that nobody has to wait for them.</summary>
    private void FillAtOnce()
    {
        random.Shuffle(freePlaces);

        for (int index = 0; index < WantedCount; index++)
        {
            Rats.Add(Rat, freePlaces[index % freePlaces.Count]);
        }
    }
}
