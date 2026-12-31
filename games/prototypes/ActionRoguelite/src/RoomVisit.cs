// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Digging;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>What the player wants in one step.</summary>
/// <param name="Steering">Where the player steers. Each part is from -1 to 1, and Y points away from the viewer.</param>
/// <param name="IsSwinging">Whether she shall swing her tool.</param>
/// <param name="IsRolling">Whether she shall roll.</param>
/// <param name="IsDigging">Whether she shall dig a hole.</param>
/// <param name="IsChangingTool">Whether she shall take the next tool.</param>
internal readonly record struct RoomWish(
    Vector2 Steering, bool IsSwinging = false, bool IsRolling = false, bool IsDigging = false, bool IsChangingTool = false);

/// <summary>The rules while she is in a room: she fights whoever comes out of the ground, and digs. It needs no window, and never draws.</summary>
/// <remarks>Places are those of the map: X to the right, and Y away from the viewer.</remarks>
internal sealed class RoomVisit
{
    public const string Roll = "roll";
    public const string Dig = "dig";

    /// <summary>The part of <see cref="Dig"/> with which the hole is there.</summary>
    public const string OpenHole = "open-hole";

    /// <summary>The move with which every enemy begins.</summary>
    public const string ClimbOut = "climb-out";

    private const string HeroineName = "heroine";
    private const string HiddenHeart = "hidden-heart";

    /// <summary>A stick that is pushed less than this does not turn her.</summary>
    private const float LeastSteering = 0.2f;

    private readonly FightFiles files;
    private readonly Walker walker;
    private readonly float secondsPerStep;
    private int toolNumber;
    private int lastArrival;
    private float secondsSinceWon;

    /// <param name="room">The room.</param>
    /// <param name="files">What the files say about the fight.</param>
    /// <param name="random">Decides where enemies appear, and when somebody attacks.</param>
    /// <param name="stepsPerSecond">How many steps the game plays in one second.</param>
    public RoomVisit(Room room, FightFiles files, RandomNumbers random, int stepsPerSecond)
    {
        this.files = files;
        secondsPerStep = 1f / stepsPerSecond;
        Map = room.CreateMap();
        walker = new Walker(Map, files.Heroine.Walk, room.Start, stepsPerSecond);
        Fight = new Fight(stepsPerSecond, Map.IsLineFree);
        Enemies = new EnemyGroup(Fight, files.Enemies, Map, random, stepsPerSecond);
        Waves = new EnemyWaves(Enemies, files.Waves, random, stepsPerSecond);
        Holes = new DugHoles(files.Fight.Holes, Map, secondsPerStep);
        SoftWalls = new SoftWalls(Map, Room.SoftWallMark, files.Fight.SoftWallHealth);
        Vector2 body = new(files.Heroine.Walk.Box.TilesWide, files.Heroine.Walk.Box.TilesHigh);
        Heroine = Fight.Add(FightSide.Players, files.Fight.Heroine, files.Moves, body, room.Start, HeroineName);
        lastArrival = Heroine.Number;

        foreach (Vector2 heart in room.Hearts)
        {
            _ = Enemies.Drop(HiddenHeart, heart);
        }
    }

    /// <summary>The walls. They change when a soft one breaks.</summary>
    public TileMap Map { get; }

    public Fight Fight { get; }

    public Fighter Heroine { get; }

    public EnemyGroup Enemies { get; }

    public EnemyWaves Waves { get; }

    public DugHoles Holes { get; }

    public SoftWalls SoftWalls { get; }

    /// <summary>Where she stands.</summary>
    public Vector2 Feet => Heroine.Feet;

    /// <summary>Where she stood before the last step, for smooth drawing.</summary>
    public Vector2 PreviousFeet => Heroine.PreviousFeet;

    /// <summary>Where she looks, with a length of 1. In the beginning, she looks at the viewer.</summary>
    public Vector2 Heading => Heroine.Aim;

    /// <summary>What she holds.</summary>
    public ToolEntry Tool => files.Heroine.Tools[toolNumber];

    /// <summary>Whether everybody stood still in the last step, because of a hit.</summary>
    public bool IsFrozen { get; private set; }

    /// <summary>The hole that she dug in the last step, or null.</summary>
    public DugHole? DugHole { get; private set; }

    /// <summary>Whether nobody is left who could come.</summary>
    public bool IsWon => Waves.AreOver && !Heroine.IsBeaten;

    /// <summary>Whether the player can begin again after winning.</summary>
    public bool CanBeginAgain => IsWon && secondsSinceWon >= files.Fight.SecondsAfterWin;

    /// <summary>Whether the room shall begin again, because she was beaten, or because the player wants it after winning.</summary>
    public bool IsOver { get; private set; }

    /// <summary>How many she beat.</summary>
    public int BeatenCount { get; private set; }

    /// <summary>Plays one step.</summary>
    /// <param name="wish">What the player wants.</param>
    /// <returns>Whether everybody moved. After a hit, all stand still for a moment.</returns>
    public bool Step(in RoomWish wish)
    {
        SoftWalls.BeginStep();
        DugHole = null;
        Listen(wish);
        IsOver |= CanBeginAgain && wish.IsSwinging;
        IsFrozen = !Fight.BeginStep();

        if (IsFrozen)
        {
            return false;
        }

        IsOver |= Heroine.IsGone;

        if (IsOver)
        {
            return false;
        }

        Walk(wish.Steering);
        StrikeSoftWalls();
        DigHole();
        Holes.Step(Enemies.All);
        Waves.Step(Heroine);
        Enemies.Step(Heroine);
        LetNewOnesClimbOut();
        Heroine.Heal(Enemies.PickedUp.Length);
        Fight.EndStep();
        CountBeaten();
        secondsSinceWon = IsWon ? secondsSinceWon + secondsPerStep : 0f;
        return true;
    }

    /// <summary>The fight remembers what the player wishes, also while everybody stands still.</summary>
    private void Listen(in RoomWish wish)
    {
        if (wish.IsChangingTool)
        {
            toolNumber = (toolNumber + 1) % files.Heroine.Tools.Count;
        }

        if (wish.Steering.Length() > LeastSteering)
        {
            Heroine.TurnTo(wish.Steering);
        }

        if (wish.IsSwinging)
        {
            Heroine.Wish(Tool.Swing);
        }

        if (wish.IsDigging)
        {
            Heroine.Wish(Dig);
        }

        // Getting away is the most urgent, so it counts when two buttons are pressed at once.
        if (wish.IsRolling)
        {
            Heroine.Wish(Roll);
        }
    }

    /// <summary>A roll or a push carries her, and during most moves she is slower.</summary>
    private void Walk(Vector2 steering)
    {
        if (Heroine.IsCarried)
        {
            _ = walker.Glide(Heroine.Velocity, helpsAroundCorners: true);
        }
        else if (Heroine.SpeedShare < 1f)
        {
            walker.StepWithoutTurning(steering, Heroine.SpeedShare);
        }
        else
        {
            walker.Step(steering);
        }

        Heroine.MoveTo(walker.Feet);
    }

    /// <summary>A blow counts for a soft wall in the step in which it begins to hit.</summary>
    private void StrikeSoftWalls()
    {
        if (HasBegun<StrikePart>() is StrikePart strike && Fight.FindHitArea(Heroine) is HitArea area && SoftWalls.Strike(area, strike.Damage))
        {
            Enemies.UpdateAfterMapChange();
        }
    }

    private void DigHole()
    {
        if (HasBegun<OwnPart>() is { Name: OpenHole })
        {
            DugHole = Holes.Dig(Heroine);
        }
    }

    /// <summary>Gives the part of a move that she began in this step, if it is of this kind.</summary>
    private TPart? HasBegun<TPart>()
        where TPart : MovePart
    {
        foreach (FightEvent happened in Fight.Events)
        {
            if (happened.Kind == FightEventKind.PartBegan && happened.Fighter == Heroine)
            {
                return Heroine.Part as TPart;
            }
        }

        return null;
    }

    /// <summary>Everybody comes out of the ground, also the small ones out of a big clod. So nobody attacks in the moment in which they appear.</summary>
    private void LetNewOnesClimbOut()
    {
        int newest = lastArrival;

        foreach (Enemy enemy in Enemies.All)
        {
            if (enemy.Fighter.Number > lastArrival)
            {
                enemy.Fighter.Interrupt(ClimbOut);
                newest = Math.Max(newest, enemy.Fighter.Number);
            }
        }

        lastArrival = newest;
    }

    private void CountBeaten()
    {
        foreach (FightEvent happened in Fight.Events)
        {
            BeatenCount += happened.Kind == FightEventKind.Beaten && happened.Fighter != Heroine ? 1 : 0;
        }
    }
}
