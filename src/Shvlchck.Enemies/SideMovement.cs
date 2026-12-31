// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies;

/// <summary>What the body of an enemy does in a game that is seen from the side, such as for choosing a picture.</summary>
public enum EnemyPosture
{
    /// <summary>It stands or sits.</summary>
    Standing,

    /// <summary>It walks to and fro.</summary>
    Walking,

    /// <summary>It turns around. In the middle of it, it begins to look the other way.</summary>
    Turning,

    /// <summary>It crouches, because a hop comes next.</summary>
    Crouching,

    /// <summary>It is in the air and goes up.</summary>
    Rising,

    /// <summary>It is in the air and comes down.</summary>
    Falling,

    /// <summary>It has just landed, and sits there until the next hop.</summary>
    Landed,

    /// <summary>It flies.</summary>
    Flying,
}

/// <summary>Moves one enemy through a level that is seen from the side. Walls and the ground stop it, and nothing holds it over a pit.</summary>
internal abstract class SideMovement
{
    /// <summary>How fast everybody falls faster, in tiles per second in each second.</summary>
    private const float Gravity = 40f;

    private const float FastestFall = 18f;

    private readonly int stepsToTurn;

    /// <param name="map">The map.</param>
    /// <param name="box">The size of the body.</param>
    /// <param name="secondsToTurn">How long turning around takes.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    protected SideMovement(TileMap map, BoxSize box, float secondsToTurn, int stepsPerSecond)
    {
        StepsPerSecond = stepsPerSecond;
        HalfWidth = box.TilesWide / 2f;
        Box = new TileBox(map, box.TilesWide, box.TilesHigh, Vector2.Zero);
        stepsToTurn = CountSteps(secondsToTurn);
    }

    public Vector2 Feet => Box.BottomCenter;

    public bool IsFree => Box.IsFree;

    /// <summary>Gets which way it looks. At first everybody looks to the left, where the hero of most games comes from.</summary>
    public bool FacesRight { get; private set; }

    public EnemyPosture Posture { get; private set; }

    /// <summary>Gets how many steps ago the posture began.</summary>
    public int StepsInPosture { get; private set; }

    /// <summary>Gets whether it is held by the ground, or by its wings.</summary>
    public virtual bool IsHeld => Box.IsOnGround;

    /// <summary>Gets whether an attack can begin now. Nobody attacks in the middle of a hop.</summary>
    public virtual bool CanAttack => IsHeld;

    protected TileBox Box { get; }

    protected int StepsPerSecond { get; }

    protected float HalfWidth { get; }

    /// <summary>Gets or sets how fast it goes up, in tiles per second. Below 0 it falls.</summary>
    protected float SpeedUp { get; set; }

    protected int Direction => FacesRight ? 1 : -1;

    /// <summary>Gets what it does when nothing else happens.</summary>
    protected abstract EnemyPosture CalmPosture { get; }

    public static SideMovement Create(EnemySettings settings, TileMap map, int stepsPerSecond)
    {
        return settings.Goes switch
        {
            EnemyPatrol patrol => new PatrolMovement(patrol, map, settings.Box, stepsPerSecond),
            EnemyHop hop => new HopMovement(hop, map, settings.Box, stepsPerSecond),
            EnemyFly fly => new FlyMovement(fly, map, settings.Box, stepsPerSecond),
            EnemyStand => new StandMovement(map, settings.Box, stepsPerSecond),
            _ => throw new ArgumentOutOfRangeException(nameof(settings), settings.Goes, "This way to go is not for a view from the side."),
        };
    }

    /// <summary>Begins at a place, as if it were new.</summary>
    public virtual void Begin(Vector2 feet)
    {
        Box.PlaceAt(feet);
        FacesRight = false;
        SpeedUp = 0f;
        Take(CalmPosture);
    }

    /// <summary>Says why it cannot live where it began, or gives null.</summary>
    public virtual string? FindObstacle()
    {
        return IsFree ? null : "because a wall is there";
    }

    /// <summary>Goes on by one step on its own.</summary>
    /// <param name="speedShare">How much of its speed is left. With 0 it stays where it is, but still falls.</param>
    public void Step(float speedShare)
    {
        StepsInPosture++;
        Live(speedShare);
    }

    /// <summary>Goes on by one step without doing anything. Whoever is in the air falls.</summary>
    public virtual void Rest()
    {
        Fall();
    }

    /// <summary>Falls for one step, also when it could fly, because it is beaten.</summary>
    public void Fall()
    {
        StepsInPosture++;
        RiseOrFall(Box);
    }

    /// <summary>Goes on by one step in which something else moves it: a push, a dash or a jump.</summary>
    public virtual void Carry(Vector2 velocity)
    {
        StepsInPosture++;
        SpeedUp = velocity.Y;
        bool isOnGround = Box.IsOnGround && velocity.Y <= 0f;
        Box.MoveSideways(velocity.X / StepsPerSecond, staysOnGround: isOnGround);

        if (velocity.Y > 0f)
        {
            SpeedUp = Box.MoveUp(velocity.Y / StepsPerSecond) ? SpeedUp : 0f;
        }
        else if (velocity.Y < 0f && !Box.IsOnGround)
        {
            Box.MoveDown(-velocity.Y / StepsPerSecond);
        }

        SpeedUp = Box.IsOnGround ? 0f : SpeedUp;
        ChangeTo(Box.IsOnGround ? CalmPosture : velocity.Y > 0f ? EnemyPosture.Rising : EnemyPosture.Falling);
    }

    /// <summary>Looks to a side at once, such as for an attack.</summary>
    public void Face(bool right)
    {
        if (right != FacesRight)
        {
            FacesRight = right;

            // Otherwise it would turn back in the middle of it.
            if (Posture == EnemyPosture.Turning)
            {
                Take(CalmPosture);
            }
        }
    }

    /// <summary>Does what this kind does in a step.</summary>
    protected abstract void Live(float speedShare);

    protected void Take(EnemyPosture posture)
    {
        Posture = posture;
        StepsInPosture = 0;
    }

    protected void ChangeTo(EnemyPosture posture)
    {
        if (Posture != posture)
        {
            Take(posture);
        }
    }

    /// <summary>Goes on with turning around. In the middle of it, it begins to look the other way.</summary>
    /// <returns>Whether it is done.</returns>
    protected bool GoOnTurning()
    {
        if (StepsInPosture == Math.Max(1, stepsToTurn / 2))
        {
            FacesRight = !FacesRight;
        }

        return StepsInPosture >= Math.Max(1, stepsToTurn);
    }

    protected int CountSteps(float seconds)
    {
        return (int)MathF.Round(seconds * StepsPerSecond);
    }

    /// <summary>Gives the speed that gets somebody to a height.</summary>
    protected static float GetSpeedForHeight(float tiles)
    {
        return MathF.Sqrt(2f * Gravity * tiles);
    }

    protected static float GetSecondsInAir(float speedUp)
    {
        return 2f * speedUp / Gravity;
    }

    /// <summary>Moves a box up or down with the speed that the enemy has, and changes the speed as falling does.</summary>
    /// <returns>Whether the box came down on the ground, or stood there already.</returns>
    protected bool RiseOrFall(TileBox box)
    {
        float distance = SpeedUp / StepsPerSecond;
        SpeedUp = Math.Max(SpeedUp - (Gravity / StepsPerSecond), -FastestFall);

        if (distance > 0f)
        {
            SpeedUp = box.MoveUp(distance) ? SpeedUp : 0f;
            return false;
        }

        if (box.IsOnGround || !box.MoveDown(-distance))
        {
            SpeedUp = 0f;
            return true;
        }

        return false;
    }
}

/// <summary>Stands in one place.</summary>
internal sealed class StandMovement(TileMap map, BoxSize box, int stepsPerSecond) : SideMovement(map, box, secondsToTurn: 0f, stepsPerSecond)
{
    protected override EnemyPosture CalmPosture => EnemyPosture.Standing;

    protected override void Live(float speedShare)
    {
        ChangeTo(RiseOrFall(Box) ? EnemyPosture.Standing : EnemyPosture.Falling);
    }
}

/// <summary>Walks to and fro on its ground.</summary>
internal sealed class PatrolMovement(EnemyPatrol patrol, TileMap map, BoxSize box, int stepsPerSecond)
    : SideMovement(map, box, patrol.SecondsToTurn, stepsPerSecond)
{
    private readonly float distancePerStep = patrol.TilesPerSecond / stepsPerSecond;

    protected override EnemyPosture CalmPosture => EnemyPosture.Walking;

    protected override void Live(float speedShare)
    {
        // The ground can vanish below it, or a push can carry it over an edge.
        if (!RiseOrFall(Box))
        {
            return;
        }

        if (Posture == EnemyPosture.Turning)
        {
            if (GoOnTurning())
            {
                Take(EnemyPosture.Walking);
            }
        }
        else if (speedShare > 0f)
        {
            bool canGoOn = Box.HasGroundAhead(Direction, HalfWidth)
                && Box.MoveSideways(Direction * distancePerStep * speedShare, staysOnGround: true);

            if (canGoOn)
            {
                ChangeTo(EnemyPosture.Walking);
            }
            else
            {
                Take(EnemyPosture.Turning);
            }
        }
        else
        {
            ChangeTo(EnemyPosture.Standing);
        }
    }
}

/// <summary>Sits, crouches and hops. It tries every hop in its mind first, so it never hops into a wall or a pit.</summary>
internal sealed class HopMovement : SideMovement
{
    private readonly EnemyHop hop;
    private readonly float hopSpeedUp;
    private readonly float hopDistancePerStep;
    private readonly int stepsSitting;
    private readonly int stepsCrouching;

    /// <summary>What hops in its mind. One for all hops makes no garbage.</summary>
    private readonly TileBox imagined;

    private int hopsInThisDirection;
    private bool hopsForward;

    public HopMovement(EnemyHop hop, TileMap map, BoxSize box, int stepsPerSecond)
        : base(map, box, hop.SecondsToTurn, stepsPerSecond)
    {
        this.hop = hop;
        imagined = new TileBox(map, box.TilesWide, box.TilesHigh, Vector2.Zero);
        hopSpeedUp = GetSpeedForHeight(hop.TilesHigh);
        hopDistancePerStep = hop.TilesFar / GetSecondsInAir(hopSpeedUp) / stepsPerSecond;
        stepsSitting = CountSteps(hop.SecondsSitting);
        stepsCrouching = CountSteps(hop.SecondsCrouching);
    }

    public override bool CanAttack => IsHeld && !IsInAir;

    protected override EnemyPosture CalmPosture => EnemyPosture.Standing;

    private bool IsInAir => Posture is EnemyPosture.Rising or EnemyPosture.Falling;

    public override void Begin(Vector2 feet)
    {
        base.Begin(feet);
        hopsInThisDirection = 0;
        hopsForward = false;
    }

    public override void Carry(Vector2 velocity)
    {
        base.Carry(velocity);
        hopsForward = false;
    }

    protected override void Live(float speedShare)
    {
        if (IsInAir)
        {
            Hop();
        }
        else if (!RiseOrFall(Box))
        {
            // The earth below it is gone.
            hopsForward = false;
            Take(EnemyPosture.Falling);
        }
        else if (speedShare <= 0f)
        {
            ChangeTo(EnemyPosture.Standing);
        }
        else if (Posture == EnemyPosture.Turning)
        {
            if (GoOnTurning())
            {
                Take(EnemyPosture.Crouching);
            }
        }
        else if (Posture == EnemyPosture.Crouching)
        {
            if (StepsInPosture >= stepsCrouching)
            {
                TakeOff();
            }
        }
        else if (StepsInPosture >= stepsSitting)
        {
            ChooseDirection();
        }
    }

    private void ChooseDirection()
    {
        bool wantsToTurn = hopsInThisDirection >= hop.HopsOneWay || !CanHop(Direction);

        if (wantsToTurn && CanHop(-Direction))
        {
            hopsInThisDirection = 0;
            Take(EnemyPosture.Turning);
        }
        else
        {
            Take(EnemyPosture.Crouching);
        }
    }

    private void TakeOff()
    {
        // Without room on either side it hops on the spot.
        hopsForward = CanHop(Direction);
        hopsInThisDirection++;
        SpeedUp = hopSpeedUp;
        Take(EnemyPosture.Rising);
    }

    private void Hop()
    {
        if (hopsForward)
        {
            Box.MoveSideways(Direction * hopDistancePerStep, staysOnGround: false);
        }

        if (RiseOrFall(Box))
        {
            Take(EnemyPosture.Landed);
        }
        else if (Posture == EnemyPosture.Rising && SpeedUp <= 0f)
        {
            Take(EnemyPosture.Falling);
        }
    }

    /// <summary>Tries a hop without moving the enemy.</summary>
    private bool CanHop(int direction)
    {
        imagined.PlaceAt(Feet);
        float lowest = Feet.Y - hop.TilesHigh;
        float realSpeed = SpeedUp;
        SpeedUp = hopSpeedUp;
        bool canGoOn = true;
        bool isDown = false;

        while (canGoOn && !isDown)
        {
            canGoOn = imagined.MoveSideways(direction * hopDistancePerStep, staysOnGround: false);
            isDown = RiseOrFall(imagined);
            canGoOn &= imagined.BottomCenter.Y >= lowest;
        }

        SpeedUp = realSpeed;
        return canGoOn;
    }
}

/// <summary>Flies to and fro around its home. Its way follows only from the time, until something pushes it away from there.</summary>
internal sealed class FlyMovement : SideMovement
{
    /// <summary>How fast it flies back to its way after a push or an attack, in tiles per second.</summary>
    private const float SpeedBack = 3f;

    private readonly EnemyFly fly;
    private readonly int stepsForRound;
    private readonly int stepsToTurn;
    private Vector2 home;
    private int stepInRound;
    private bool isOnWay;

    public FlyMovement(EnemyFly fly, TileMap map, BoxSize box, int stepsPerSecond)
        : base(map, box, fly.SecondsToTurn, stepsPerSecond)
    {
        this.fly = fly;
        stepsForRound = Math.Max(4, CountSteps(fly.SecondsForRound));
        stepsToTurn = CountSteps(fly.SecondsToTurn);
    }

    public override bool IsHeld => true;

    protected override EnemyPosture CalmPosture => EnemyPosture.Flying;

    public override void Begin(Vector2 feet)
    {
        base.Begin(feet);
        home = feet;
        stepInRound = 0;
        isOnWay = true;
    }

    public override string? FindObstacle()
    {
        string? obstacle = base.FindObstacle();

        for (int step = 0; step < stepsForRound && obstacle is null; step++)
        {
            Box.PlaceAt(home + FindShift(step));
            obstacle = IsFree ? null : $"because a wall is in its way at {Feet}. It flies {fly.TilesToEachSide} tiles to each side";
        }

        Box.PlaceAt(home);
        return obstacle;
    }

    public override void Rest()
    {
        // It stays in the air.
    }

    public override void Carry(Vector2 velocity)
    {
        base.Carry(velocity);
        SpeedUp = 0f;
        isOnWay = false;
        ChangeTo(EnemyPosture.Flying);
    }

    protected override void Live(float speedShare)
    {
        if (speedShare <= 0f)
        {
            return;
        }

        if (!isOnWay)
        {
            FlyBack();
            return;
        }

        stepInRound = (stepInRound + 1) % stepsForRound;
        Box.PlaceAt(home + FindShift(stepInRound));

        if (Posture == EnemyPosture.Turning)
        {
            if (GoOnTurning())
            {
                Take(EnemyPosture.Flying);
            }
        }
        else if (IsNearTurn())
        {
            Take(EnemyPosture.Turning);
        }
        else if (stepInRound % (stepsForRound / 2) == 0)
        {
            // An attack can have turned it around. At its home it is always clear where it flies.
            Face(right: stepInRound != 0);
        }
    }

    private void FlyBack()
    {
        Vector2 way = home + FindShift(stepInRound) - Feet;
        float most = SpeedBack / StepsPerSecond;

        if (Lengths.IsWithin(way, most))
        {
            Box.PlaceAt(home + FindShift(stepInRound));
            isOnWay = true;
            return;
        }

        Vector2 part = Lengths.GetDirection(way) * most;
        Face(right: part.X > 0f);
        Box.MoveSideways(part.X, staysOnGround: false);

        if (part.Y > 0f)
        {
            Box.MoveUp(part.Y);
        }
        else if (part.Y < 0f && !Box.IsOnGround)
        {
            Box.MoveDown(-part.Y);
        }
    }

    /// <summary>Gives how far it is away from its home. It begins there and flies to the left first.</summary>
    private Vector2 FindShift(int step)
    {
        double round = (double)step / stepsForRound;
        return new Vector2(-SineWaves.GetHeight(round) * fly.TilesToEachSide, SineWaves.GetHeight(round * fly.WavesInRound) * fly.TilesUpAndDown);
    }

    /// <summary>The middle of turning around is where it changes its direction, a quarter and three quarters into the round.</summary>
    private bool IsNearTurn()
    {
        int start = (stepInRound + (stepsToTurn / 2)) % (stepsForRound / 2);
        return start == stepsForRound / 4;
    }
}
