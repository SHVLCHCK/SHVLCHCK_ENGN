// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Digging;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>What the player wants in one step.</summary>
/// <param name="Steering">Where the player steers. Each part is from -1 to 1, and Y points away from the viewer.</param>
/// <param name="IsSwinging">Whether she shall swing her tool.</param>
/// <param name="IsRolling">Whether she shall roll.</param>
/// <param name="IsDigging">Whether she shall dig a hole.</param>
/// <param name="IsChangingTool">Whether she shall take the next tool.</param>
/// <param name="IsThrowing">Whether she shall use a jar.</param>
/// <param name="IsChangingJar">Whether she shall take the next kind of jars.</param>
/// <param name="IsEating">Whether she shall eat a honey cake.</param>
internal readonly record struct RoomWish(
    Vector2 Steering,
    bool IsSwinging = false,
    bool IsRolling = false,
    bool IsDigging = false,
    bool IsChangingTool = false,
    bool IsThrowing = false,
    bool IsChangingJar = false,
    bool IsEating = false);

/// <summary>How she comes into a room.</summary>
/// <param name="Ways">How many ways lead on.</param>
/// <param name="Health">How many hearts she still has, or null for all.</param>
/// <param name="Belongings">What she has with her, or null for what she has before the first night.</param>
internal readonly record struct VisitBeginning(int Ways, int? Health = null, Belongings? Belongings = null);

/// <summary>How a visit ended.</summary>
internal enum VisitEnd
{
    None,

    /// <summary>She has no hearts left.</summary>
    Beaten,

    /// <summary>She went through one of the ways, which is <see cref="RoomVisit.ChosenWay"/>.</summary>
    WentOn,

    /// <summary>She climbed the rope to the village.</summary>
    ClimbedRope,
}

/// <summary>The rules while she is in a room: she fights whoever comes out of the ground, digs, and goes on. It needs no window, and never draws.</summary>
/// <remarks>Places are those of the map: X to the right, and Y away from the viewer.</remarks>
internal sealed class RoomVisit
{
    public const string Roll = "roll";
    public const string Dig = "dig";

    /// <summary>The part of <see cref="Dig"/> with which the hole is there.</summary>
    public const string OpenHole = "open-hole";

    /// <summary>The move with which every enemy begins.</summary>
    public const string ClimbOut = "climb-out";

    /// <summary>The move of an enemy whose light has gone out, so that it calls nobody any more.</summary>
    public const string LanternOut = "lantern-out";

    /// <summary>The bricks among the things that fly to her. Everything else is a heart.</summary>
    public const string Brick = "brick";

    private const string HeroineName = "heroine";
    private const string HiddenHeart = "hidden-heart";

    /// <summary>A stick that is pushed less than this does not turn her.</summary>
    private const float LeastSteering = 0.2f;

    private readonly int stepsPerSecond;
    private FightFiles files;
    private Walker walker;
    private readonly float secondsPerStep;
    private readonly Vector2? rope;
    private readonly HeroineTricks tricks;
    private readonly Bricks bricks;
    private int lastArrival;
    private bool wasWon;
    private bool hadJar;

    /// <param name="room">The room.</param>
    /// <param name="waves">Who comes, or null when nobody does.</param>
    /// <param name="files">What the files say about fights.</param>
    /// <param name="random">Decides where enemies appear, and when somebody attacks.</param>
    /// <param name="stepsPerSecond">How many steps the game plays in one second.</param>
    /// <param name="beginning">How she comes in.</param>
    public RoomVisit(
        Room room, WavesFile? waves, FightFiles files, RandomNumbers random, int stepsPerSecond, VisitBeginning beginning = default)
    {
        this.files = files;
        this.stepsPerSecond = stepsPerSecond;
        Room = room;
        Belongings = beginning.Belongings ?? new Belongings(files.Carrying);
        Ground = new GroundThings(Belongings, files.Carrying.Inventory.PicksUpWithinTiles);
        JarsLeft = Belongings.HasJar ? files.Extras.Jars : 0;
        hadJar = Belongings.HasJar;
        secondsPerStep = 1f / stepsPerSecond;
        rope = room.FindPlace(RoomKinds.RopeMark);
        ThingPlace = RoomKinds.GetPromise(room.File.Kind).Contains(room.File.Kind) ? room.FindPlace(room.File.Kind) : null;
        Map = room.CreateMap();
        Ways = new RoomWays(Map, room.ChooseExits(beginning.Ways));
        walker = new Walker(Map, files.Heroine.Walk, room.Start, stepsPerSecond);
        Fight = new Fight(stepsPerSecond, IsLineFree);
        Enemies = new EnemyGroup(Fight, files.Enemies, Map, random, stepsPerSecond);
        Waves = waves is null ? null : new EnemyWaves(Enemies, waves, random, stepsPerSecond);
        Holes = new DugHoles(files.Fight.Holes, Map, secondsPerStep);
        SoftWalls = new SoftWalls(Map, Games.ActionRoguelite.Room.SoftWallMark, files.Fight.SoftWallHealth);
        Vector2 body = new(files.Heroine.Walk.Box.TilesWide, files.Heroine.Walk.Box.TilesHigh);
        Heroine = Fight.Add(FightSide.Players, files.Fight.Heroine, files.Moves, body, room.Start, HeroineName, beginning.Health);
        lastArrival = Heroine.Number;
        tricks = new HeroineTricks(Fight, Heroine, files, Map, stepsPerSecond);
        bricks = new Bricks(files.Fight.Bricks, Enemies, random);
        Calls = new CallLimits(files.Fight.MostCalls);
        Hall = room.File.Kind == RoomKinds.Hall ? new LandlordFight(room, files.Hall, Fight, Enemies, Map, Heroine, Holes, secondsPerStep) : null;
        wasWon = IsWon;

        foreach (Vector2 heart in room.Hearts)
        {
            _ = Enemies.Drop(HiddenHeart, heart);
        }
    }

    public Room Room { get; }

    /// <summary>The walls. They change when a soft one breaks, and when the ways open and close.</summary>
    public TileMap Map { get; }

    public Fight Fight { get; }

    public Fighter Heroine { get; }

    public EnemyGroup Enemies { get; }

    /// <summary>Who comes, or null in a quiet room.</summary>
    public EnemyWaves? Waves { get; }

    /// <summary>The ways that lead on.</summary>
    public RoomWays Ways { get; }

    public DugHoles Holes { get; }

    public SoftWalls SoftWalls { get; }

    /// <summary>What only the hall of the Landlord has, or null in every other room.</summary>
    public LandlordFight? Hall { get; }

    /// <summary>Who can still call others.</summary>
    public CallLimits Calls { get; }

    /// <summary>The files as they are with her upgrades and the things that she wears. Whoever draws her moves or her blows uses these.</summary>
    public FightFiles Files => files;

    /// <summary>How much room she needs.</summary>
    public BoxSize WalkBox => files.Heroine.Walk.Box;

    /// <summary>Where she stands.</summary>
    public Vector2 Feet => Heroine.Feet;

    /// <summary>Where she stood before the last step, for smooth drawing.</summary>
    public Vector2 PreviousFeet => Heroine.PreviousFeet;

    /// <summary>Where she looks, with a length of 1. In the beginning, she looks at the viewer.</summary>
    public Vector2 Heading => Heroine.Aim;

    /// <summary>What she holds.</summary>
    public ToolEntry Tool => files.Heroine.Tools[ToolNumber];

    /// <summary>Which of the tools that is, counted from 0.</summary>
    public int ToolNumber => Belongings.ToolNumber;

    /// <summary>The kind of jars that she wears.</summary>
    public JarEntry Jar => files.Heroine.Jars[JarNumber];

    /// <summary>The name of the jars that she wears, or nothing when she has none.</summary>
    public string JarName => Belongings.HasJar ? Jar.Name : "";

    /// <summary>Which kind of jars that is, counted from 0.</summary>
    public int JarNumber => Belongings.JarNumber;

    /// <summary>How many jars are left. They are full again in every room, and after every won fight.</summary>
    public int JarsLeft { get; private set; }

    /// <summary>What is in her bag and what she wears.</summary>
    public Belongings Belongings { get; }

    /// <summary>What lies on the ground, apart from hearts and the bricks that fly to her.</summary>
    public GroundThings Ground { get; }

    /// <summary>What happened last with her things.</summary>
    public CarryingNews News { get; private set; }

    /// <summary>How long ago that was.</summary>
    public float SecondsSinceNews { get; private set; }

    /// <summary>Whether it happened in the last step.</summary>
    public bool IsNewsNew { get; private set; }

    /// <summary>How many bricks she picked up in this room.</summary>
    public int BrickCount => bricks.Count;

    /// <summary>Where the chest, the lost thing or the visitor is, or null.</summary>
    public Vector2? ThingPlace { get; }

    /// <summary>Whether she opened the chest, picked up the lost thing or met the visitor.</summary>
    public bool HasFoundThing { get; private set; }

    /// <summary>Whether that happened in the last step.</summary>
    public bool HasJustFoundThing { get; private set; }

    /// <summary>How long ago it was.</summary>
    public float SecondsSinceFound { get; private set; }

    /// <summary>How long nobody has been left who could come. In a quiet room it counts from the beginning.</summary>
    public float SecondsSinceWon { get; private set; }

    /// <summary>Whether she stands at a rope that she can climb now.</summary>
    public bool IsAtRope => rope is Vector2 place && IsWon && Reaches(place);

    /// <summary>How long the visit has gone on.</summary>
    public float Seconds { get; private set; }

    /// <summary>Whether everybody stood still in the last step, because of a hit.</summary>
    public bool IsFrozen { get; private set; }

    /// <summary>The hole that she dug in the last step, or null.</summary>
    public DugHole? DugHole { get; private set; }

    /// <summary>Whether nobody is left who could come. In a quiet room it is always so.</summary>
    public bool IsWon => Waves?.AreOver != false && Hall?.IsOver != false && !Heroine.IsBeaten;

    /// <summary>How the visit ended, or none while it goes on.</summary>
    public VisitEnd End { get; private set; }

    /// <summary>The way that she took, counted from the left.</summary>
    public int ChosenWay { get; private set; }

    /// <summary>How many she beat.</summary>
    public int BeatenCount { get; private set; }

    /// <summary>Plays one step.</summary>
    /// <param name="wish">What the player wants.</param>
    /// <returns>Whether everybody moved. After a hit, all stand still for a moment.</returns>
    public bool Step(in RoomWish wish)
    {
        SoftWalls.BeginStep();
        Hall?.BeginStep();
        DugHole = null;
        HasJustFoundThing = false;
        IsNewsNew = false;

        if (IsAtRope && wish.IsSwinging)
        {
            End = VisitEnd.ClimbedRope;
            return false;
        }

        Listen(wish);
        IsFrozen = !Fight.BeginStep();

        if (IsFrozen)
        {
            return false;
        }

        if (Heroine.IsGone)
        {
            End = VisitEnd.Beaten;
            return false;
        }

        Seconds += secondsPerStep;
        Walk(wish.Steering);
        StrikeThings();
        DigHole();
        Holes.Step(Enemies.All);
        Calls.Step(Fight, files.Moves);
        CountJars();
        Waves?.Step(Heroine);
        Enemies.Step(Heroine);
        LetNewOnesClimbOut();
        Hall?.Step(walker);
        SecondsSinceNews += secondsPerStep;
        PickThingsUp();
        tricks.Send();
        Fight.EndStep();
        Hall?.EndStep();
        tricks.Listen(Tool.Swing);
        CountBeaten();
        NoteVictory();
        SecondsSinceWon = IsWon ? SecondsSinceWon + secondsPerStep : 0f;
        SecondsSinceFound += secondsPerStep;
        FindThing();
        StepWays();
        return true;
    }

    /// <summary>
    /// Changes everything that she can do, because she put something on or chose an upgrade. It counts at once. Only how far away things fly to
    /// her from stays as it is until the next room.
    /// </summary>
    /// <param name="changed">The files with everything in them that she has now.</param>
    public void Change(FightFiles changed)
    {
        // A jar that she had none of before comes full.
        JarsLeft = !Belongings.HasJar ? 0
            : !hadJar ? changed.Extras.Jars
            : Math.Clamp(JarsLeft + changed.Extras.Jars - files.Extras.Jars, 0, changed.Extras.Jars);
        hadJar = Belongings.HasJar;

        if (changed.Heroine.Walk != files.Heroine.Walk)
        {
            walker = new Walker(Map, changed.Heroine.Walk, Feet, stepsPerSecond);
        }

        files = changed;
        tricks.Files = changed;
        bricks.Settings = changed.Fight.Bricks;
        Fight.Change(Heroine, changed.Fight.Heroine, changed.Moves);
    }

    /// <summary>Says whether nothing solid is between two places, neither a wall of the room nor one that moves.</summary>
    public bool IsLineFree(Vector2 from, Vector2 to)
    {
        return Hall?.Walls.IsLineFree(from, to) ?? Map.IsLineFree(from, to);
    }

    /// <summary>Puts everything in a square of the bag on the ground.</summary>
    /// <returns>Why it did not happen, or that it did.</returns>
    public MoveAnswer PutDown(SquarePlace square)
    {
        MoveAnswer answer = Belongings.Grids.Take(square, out ThingStack stack);

        if (answer == MoveAnswer.Done)
        {
            Ground.Lay(stack, Feet, isPutDown: true);
        }

        return answer;
    }

    /// <summary>Eats a honey cake out of the bag, at any time.</summary>
    /// <returns>Whether she ate one.</returns>
    public bool Eat()
    {
        if (Heroine.IsBeaten)
        {
            return false;
        }

        CarryingNewsKind kind = Heroine.Health == Heroine.MostHealth ? CarryingNewsKind.NotHungry
            : Belongings.Grids.Remove(Belongings.Bag, CarryingRules.Cake, 1) != MoveAnswer.Done ? CarryingNewsKind.NoCake
            : CarryingNewsKind.Ate;
        Tell(new CarryingNews(kind));

        if (kind == CarryingNewsKind.Ate)
        {
            Heroine.Heal(files.Extras.CakeHearts);
        }

        return kind == CarryingNewsKind.Ate;
    }

    /// <summary>Says that the bag stays shut while there is a fight.</summary>
    public void RefuseBag()
    {
        Tell(new CarryingNews(CarryingNewsKind.FightGoesOn));
    }

    private void Tell(CarryingNews news)
    {
        News = news;
        SecondsSinceNews = 0f;
        IsNewsNew = true;
    }

    private bool Reaches(Vector2 place)
    {
        return Vector2.Distance(Heroine.Middle, place) <= files.Fight.ReachesTiles;
    }

    /// <summary>After the fight, it is enough to go there.</summary>
    private void FindThing()
    {
        if (HasFoundThing || !IsWon || ThingPlace is not Vector2 place || !Reaches(place))
        {
            return;
        }

        SecondsSinceFound = 0f;
        HasFoundThing = true;
        HasJustFoundThing = true;
    }

    private void PickThingsUp()
    {
        foreach (DroppedThing thing in Enemies.PickedUp)
        {
            if (thing.Name == Brick)
            {
                PickBrickUp();
            }
            else
            {
                Heroine.Heal(1);
            }
        }

        Ground.Step(Heroine.Middle);

        foreach (ThingStack taken in Ground.Taken)
        {
            Tell(new CarryingNews(CarryingNewsKind.Took, taken.Thing, taken.Count));
        }

        if (Ground.WasRefused)
        {
            Tell(new CarryingNews(CarryingNewsKind.BagIsFull));
        }
    }

    /// <summary>A brick that has no room in the bag falls down again beside her.</summary>
    private void PickBrickUp()
    {
        if (Belongings.Grids.Add(Belongings.Bag, new ThingStack(Brick)) == MoveAnswer.Done)
        {
            bricks.PickUp();
        }
        else
        {
            Ground.Lay(new ThingStack(Brick), Feet, isRefused: true);
            Tell(new CarryingNews(CarryingNewsKind.BagIsFull));
        }
    }

    /// <summary>A jar is used up when the move begins, and not when the player asks for it.</summary>
    private void CountJars()
    {
        foreach (FightEvent happened in Fight.Events)
        {
            if (happened.Kind == FightEventKind.MoveBegan && happened.Fighter == Heroine && happened.Move == Jar.Move)
            {
                JarsLeft--;
            }
        }
    }

    /// <summary>The jars are full again when a fight is won, and tea brings hearts back.</summary>
    private void NoteVictory()
    {
        if (IsWon && !wasWon)
        {
            JarsLeft = Belongings.HasJar ? files.Extras.Jars : 0;
            Heroine.Heal(files.Extras.HeartsAfterFight);
        }

        wasWon = IsWon;
    }

    private void StepWays()
    {
        bool shallBeOpen = Waves is null || (IsWon ? SecondsSinceWon >= files.Fight.SecondsUntilWaysOpen : Seconds < files.Fight.SecondsUntilWaysClose);

        if (shallBeOpen != Ways.AreOpen)
        {
            Ways.Set(shallBeOpen);
            Enemies.UpdateAfterMapChange();
        }

        if (Ways.Find(Feet) is int way && !Heroine.IsBeaten)
        {
            End = VisitEnd.WentOn;
            ChosenWay = way;
        }
    }

    /// <summary>The fight remembers what the player wishes, also while everybody stands still.</summary>
    private void Listen(in RoomWish wish)
    {
        if (wish.IsChangingTool && !Belongings.TakeNextTool())
        {
            Tell(new CarryingNews(CarryingNewsKind.NoOtherTool));
        }

        if (wish.IsChangingJar && !Belongings.TakeNextJar())
        {
            Tell(new CarryingNews(CarryingNewsKind.NoOtherJar));
        }

        if (wish.IsEating)
        {
            _ = Eat();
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

        if (wish.IsThrowing && JarsLeft > 0)
        {
            Heroine.Wish(Jar.Move);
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

    /// <summary>A blow counts for a soft wall and for the bell in the step in which it begins to hit.</summary>
    private void StrikeThings()
    {
        if (HasBegun<StrikePart>() is not StrikePart strike || Fight.FindHitArea(Heroine) is not HitArea area)
        {
            return;
        }

        Hall?.Strike(area);

        if (SoftWalls.Strike(area, strike.Damage))
        {
            Enemies.UpdateAfterMapChange();
            bricks.LeaveFrom(SoftWalls);
        }
    }

    private void DigHole()
    {
        if (HasBegun<OwnPart>() is { Name: OpenHole })
        {
            DugHole = Holes.Dig(Heroine);
        }

        if (DugHole is DugHole hole)
        {
            bricks.LeaveFrom(hole);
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
            if (happened.Kind == FightEventKind.Beaten && happened.Fighter != Heroine)
            {
                BeatenCount++;

                // In the hall, new clods come for as long as she likes, and nobody shall stay there to collect bricks.
                if (Hall is null)
                {
                    bricks.LeaveFrom(happened.Fighter);
                }
            }
        }
    }
}
