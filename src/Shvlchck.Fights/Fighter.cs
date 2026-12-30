// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>Somebody who fights: the heroine, a rat, a boss, or a jar that can break.</summary>
/// <remarks>
/// <see cref="Fight.Add"/> makes one. In each step, the game says what the fighter wants with <see cref="TurnTo"/> and
/// <see cref="Wish"/>, moves whatever walks, and says with <see cref="MoveTo"/> where it is now.<br/>
/// The fight uses the object again for somebody else after the fighter is <see cref="IsGone"/>. <see cref="Number"/> is never used again.
/// </remarks>
public sealed class Fighter
{
    private readonly int stepsPerSecond;

    /// <summary>
    /// Whom the current part has reached already, by their numbers, because one attack hits everybody only once. It has room for a few from the
    /// beginning, because each enemy of a large crowd would otherwise make garbage at its first hit.
    /// </summary>
    private readonly List<int> reached = new(capacity: 4);

    private FighterSettings settings = null!;
    private IReadOnlyList<MovePart>? parts;
    private Vector2 wantedAim;

    /// <summary>The move that the player asked for first when several follow each other, such as three blows.</summary>
    private string? askedMove;
    private int partIndex;
    private int partStep;
    private int partSteps;
    private int wishStepsLeft;
    private int dazedStepsLeft;
    private int safeStepsLeft;
    private int beatenStep;
    private Vector2 push;
    private int pushStep;
    private int pushSteps;
    private int stepsSinceHit;

    /// <summary>The move that begins in the next step, because the dash ran into a wall, or null.</summary>
    private string? moveAtWall;

    internal Fighter(int stepsPerSecond)
    {
        this.stepsPerSecond = stepsPerSecond;
    }

    /// <summary>Gets a number that no other fighter of this fight ever has.</summary>
    public int Number { get; private set; }

    /// <summary>Gets who it is, such as "rat". Only reports use it. Enemies have their name in the file.</summary>
    public string? Name { get; private set; }

    /// <summary>Gets whom the fighter fights for.</summary>
    public FightSide Side { get; private set; }

    /// <summary>Gets how wide and high the body is, in tiles.</summary>
    public Vector2 Body { get; private set; }

    /// <summary>Gets the middle of the lower side of the body, in tiles.</summary>
    public Vector2 Feet { get; private set; }

    /// <summary>Gets where the feet were before this step, for smooth drawing.</summary>
    public Vector2 PreviousFeet { get; private set; }

    /// <summary>Gets the middle of the body, in tiles.</summary>
    public Vector2 Middle => Feet + new Vector2(0f, Body.Y / 2f);

    /// <summary>Gets where the fighter aims, one tile long. During a move it changes only while a <see cref="WarnPart"/> still aims.</summary>
    public Vector2 Aim { get; private set; }

    /// <summary>Gets how much health is left.</summary>
    public int Health { get; private set; }

    /// <summary>Gets how much health there was at the beginning.</summary>
    public int MostHealth => settings.Health;

    /// <summary>Gets whether no health is left. The fighter can still be seen until it is <see cref="IsGone"/>.</summary>
    public bool IsBeaten { get; private set; }

    /// <summary>Gets how much of the time after being beaten is over, from 0 to 1, such as for falling over.</summary>
    public float BeatenProgress => IsBeaten ? Math.Min((float)beatenStep / Math.Max(CountSteps(settings.BeatenSeconds), 1), 1f) : 0f;

    /// <summary>Gets whether the fighter is no longer part of the fight.</summary>
    public bool IsGone { get; internal set; }

    /// <summary>Gets whether the fighter can do nothing after a hit.</summary>
    public bool IsDazed { get; private set; }

    /// <summary>
    /// Gets whether nothing can hit the fighter, whatever the reason. For somebody who can only be hit when open, see also <see cref="IsClosed"/>.
    /// </summary>
    public bool IsSafe => IsSafeAfterHit || (Part is DashPart { SafeSeconds: float seconds } && partStep <= CountSteps(seconds));

    /// <summary>Gets whether nothing can hit the fighter because something just did. Games let the picture blink meanwhile.</summary>
    public bool IsSafeAfterHit { get; private set; }

    /// <summary>Gets whether blows bounce off now, see <see cref="FighterSettings.OnlyHitWhenOpen"/>.</summary>
    public bool IsClosed => settings.OnlyHitWhenOpen == true && Part is not RestPart { IsOpen: true };

    /// <summary>
    /// Gets how long the last hit was ago, in seconds, or infinity when there was none, such as for a white flash. It stands still while
    /// the fight does.
    /// </summary>
    public float SecondsSinceHit => stepsSinceHit == int.MaxValue ? float.PositiveInfinity : (float)stepsSinceHit / stepsPerSecond;

    /// <summary>Gets the name of the move that goes on, or null.</summary>
    public string? Move { get; private set; }

    /// <summary>Gets the part of the move that goes on, or null.</summary>
    public MovePart? Part => parts?[partIndex];

    /// <summary>Gets which part of the move goes on, counted from 0.</summary>
    public int PartIndex => partIndex;

    /// <summary>Gets whether a warning still turns toward the target. It says no in its last moments, and without a warning.</summary>
    public bool IsAiming => Part is WarnPart warn && partSteps - partStep >= CountSteps(warn.StopsAimingBefore ?? 0f);

    /// <summary>Gets how much of the part is over at the end of this step, from 0 to 1.</summary>
    public float PartProgress => parts is null ? 0f : (float)partStep / partSteps;

    /// <summary>Gets how long the move has lasted at the end of this step, in seconds, such as for choosing a picture.</summary>
    public float SecondsInMove { get; private set; }

    /// <summary>
    /// Gets whether something else than walking moves the fighter in this step: a dash or a push. Then move it by <see cref="Velocity"/>,
    /// such as with <c>Walker.Glide</c>.
    /// </summary>
    public bool IsCarried { get; private set; }

    /// <summary>Gets how far a dash or a push would carry the fighter in one second, in tiles. Without one it is zero.</summary>
    public Vector2 Velocity { get; private set; }

    /// <summary>Gets how much of the walking speed is left in this step. It is 1 without a move, and 0 for somebody who is dazed.</summary>
    public float SpeedShare
    {
        get
        {
            if (IsCarried || IsDazed || IsBeaten || IsGone)
            {
                return 0f;
            }

            return Part?.SpeedShareLeft ?? 1f;
        }
    }

    /// <summary>Gets the move that was asked for and did not begin yet, or null.</summary>
    public string? WishedMove { get; private set; }

    internal MovesFile? Moves { get; private set; }

    internal IReadOnlyList<MovePart>? Parts => parts;

    /// <summary>Gets whether a blow would count now.</summary>
    internal bool CanBeHit => !IsSafe && !IsClosed;

    /// <summary>Gets whether the part has begun in this step, which is when shots fly off.</summary>
    internal bool IsPartNew => partStep == 1;

    /// <summary>Gets or sets how many shots and clouds of this fighter there are. As long as there are any, nobody else gets the object.</summary>
    internal int ThingCount { get; set; }

    internal Rectangle Rectangle => Rectangle.OfBody(Feet, Body);

    /// <summary>Gets or sets how far it is to whomever the fighter follows, in about tiles. In a crowd, whoever is nearer goes first.</summary>
    internal float TilesFromGoal { get; set; }

    /// <summary>Gets whether this attack has let the fight stand still already. Once is enough, however many it hits.</summary>
    internal bool HasFrozen { get; set; }

    /// <summary>
    /// Asks for a move. It begins in the next <see cref="Fight.BeginStep"/>, or as soon as the current move allows it. A press that comes
    /// too early is remembered for as long as the settings say. A new wish replaces the one before.
    /// </summary>
    /// <param name="move">The name of the move.</param>
    /// <exception cref="ArgumentException">Thrown when the fighter does not know the move. The message lists those that it knows.</exception>
    public void Wish(string move)
    {
        if (Moves is null)
        {
            throw new ArgumentException($"There is no move '{move}', because this fighter was added without moves.", nameof(move));
        }

        // Only for the message when there is none.
        _ = Moves.GetMove(move);
        WishedMove = move;
        wishStepsLeft = 1 + CountSteps(settings.RememberSeconds ?? 0f);
    }

    /// <summary>
    /// Aims somewhere else. During a move, or while the fighter is dazed, it counts only from the next move on, so that nobody can turn an
    /// attack that has begun. Only a <see cref="WarnPart"/> turns with it while it <see cref="IsAiming"/>.
    /// </summary>
    /// <param name="direction">The direction, with any length. Y points up. With zero, nothing changes.</param>
    public void TurnTo(Vector2 direction)
    {
        NumberCheck.ThrowIfNotFinite(direction, nameof(direction));
        float length = AreaCheck.GetLength(direction);

        if (length > 0f)
        {
            wantedAim = direction / length;

            if ((Move is null && !IsDazed && !IsBeaten) || IsAiming)
            {
                Aim = wantedAim;
            }
        }
    }

    /// <summary>Says where the fighter is now. Call it in each step in which the fighter moved, before <see cref="Fight.EndStep"/>.</summary>
    /// <param name="feet">The middle of the lower side of the body, in tiles.</param>
    public void MoveTo(Vector2 feet)
    {
        NumberCheck.ThrowIfNotFinite(feet, nameof(feet));
        Feet = feet;
    }

    /// <summary>Stops the move that goes on, such as when a warning makes no sense anymore. A wish is forgotten too.</summary>
    public void StopMove()
    {
        EndMove();
        WishedMove = null;
    }

    internal void Enter(
        int number, string? name, FightSide side, FighterSettings chosenSettings, MovesFile? chosenMoves, Vector2 body, Vector2 feet)
    {
        Number = number;
        Name = name;
        Side = side;
        settings = chosenSettings;
        Moves = chosenMoves;
        Body = body;
        Feet = feet;
        PreviousFeet = feet;
        Aim = new Vector2(0f, -1f);
        wantedAim = Aim;
        Health = settings.Health;
        IsBeaten = false;
        IsGone = false;
        IsDazed = false;
        IsSafeAfterHit = false;
        IsCarried = false;
        Velocity = Vector2.Zero;
        WishedMove = null;
        wishStepsLeft = 0;
        dazedStepsLeft = 0;
        safeStepsLeft = 0;
        beatenStep = 0;
        pushStep = 0;
        pushSteps = 0;
        stepsSinceHit = int.MaxValue;
        TilesFromGoal = float.MaxValue;
        EndMove();
    }

    /// <summary>The picture stands still too while the fight does.</summary>
    internal void StandStill()
    {
        PreviousFeet = Feet;
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="fight">The fight, which hears what began.</param>
    /// <returns>False when the fighter was beaten and its time is over.</returns>
    internal bool BeginStep(Fight fight)
    {
        PreviousFeet = Feet;
        stepsSinceHit += stepsSinceHit == int.MaxValue ? 0 : 1;
        IsDazed = CountDown(ref dazedStepsLeft);
        IsSafeAfterHit = CountDown(ref safeStepsLeft);

        if (IsBeaten && beatenStep++ >= CountSteps(settings.BeatenSeconds))
        {
            return false;
        }

        if (moveAtWall is string move)
        {
            BeginMove(fight, move, move, Aim);
        }
        else if (parts is not null)
        {
            GoOnWithMove(fight);
        }

        TryBeginWish(fight);
        ChooseVelocity();
        return true;
    }

    /// <summary>
    /// Finds out whether a dash ran into a wall, once everybody has moved. Whoever slides along a wall still gets more than half of the way.
    /// </summary>
    internal void NoteWall(DashPart dash)
    {
        if (dash.AtWall is string move)
        {
            Vector2 way = Feet - PreviousFeet;
            float along = (way.X * Aim.X) + (way.Y * Aim.Y);
            moveAtWall = along * stepsPerSecond * 2f < AreaCheck.GetLength(Velocity) ? move : null;
        }
    }

    /// <summary>Says whether the current attack has reached somebody already.</summary>
    internal bool HasReached(int number)
    {
        return reached.Contains(number);
    }

    /// <summary>Notes that the current attack reached somebody.</summary>
    /// <returns>False when it had reached them before.</returns>
    internal bool NoteReached(int number)
    {
        if (HasReached(number))
        {
            return false;
        }

        reached.Add(number);
        return true;
    }

    /// <summary>Takes a hit. The caller has made sure that it counts.</summary>
    /// <param name="blow">What the attack does.</param>
    /// <param name="direction">Where a push goes, one tile long.</param>
    internal void TakeHit(Blow blow, Vector2 direction)
    {
        Health = Math.Max(Health - blow.Damage, 0);
        IsBeaten = Health == 0;
        stepsSinceHit = 0;
        safeStepsLeft = CountSteps(settings.WhenHit.SafeSeconds ?? 0f);
        IsSafeAfterHit = safeStepsLeft > 0;

        if (Move is not null && !settings.WhenHit.StopsMove && !IsBeaten)
        {
            return;
        }

        EndMove();
        WishedMove = IsBeaten ? null : WishedMove;
        dazedStepsLeft = CountSteps(blow.DazedSeconds ?? settings.WhenHit.DazedSeconds);
        IsDazed = dazedStepsLeft > 0;
        push = direction * ((blow.Push?.Tiles ?? 0f) * (settings.WhenHit.PushShare ?? 1f));
        pushStep = 0;
        pushSteps = blow.Push is null ? 0 : Math.Max(CountSteps(blow.Push.Seconds), 1);
    }

    private static bool CountDown(ref int stepsLeft)
    {
        if (stepsLeft == 0)
        {
            return false;
        }

        stepsLeft--;
        return true;
    }

    private int CountSteps(float seconds)
    {
        return (int)MathF.Round(seconds * stepsPerSecond);
    }

    private void GoOnWithMove(Fight fight)
    {
        SecondsInMove += 1f / stepsPerSecond;

        if (partStep < partSteps)
        {
            partStep++;
        }
        else if (partIndex + 1 < parts!.Count)
        {
            BeginPart(fight, partIndex + 1);
        }
        else
        {
            EndMove();
        }
    }

    private void TryBeginWish(Fight fight)
    {
        if (WishedMove is not string wish)
        {
            return;
        }

        if (FindMoveToBegin(wish) is string move)
        {
            WishedMove = null;
            BeginMove(fight, move, move == wish ? wish : askedMove!, wantedAim);
        }
        else if (--wishStepsLeft <= 0)
        {
            WishedMove = null;
        }
    }

    /// <summary>Finds the move that a wish begins right now, or gives null when it has to wait.</summary>
    private string? FindMoveToBegin(string wish)
    {
        if (IsBeaten || IsDazed)
        {
            return null;
        }

        if (Part is RestPart { Next: string next } && wish == askedMove)
        {
            return next;
        }

        // A plain loop, because the ready methods make garbage.
        bool canBegin = Part is null;

        for (int index = 0; !canBegin && index < (Part!.StopsFor?.Count ?? 0); index++)
        {
            canBegin = Part.StopsFor![index] == wish;
        }

        return canBegin ? wish : null;
    }

    private void BeginMove(Fight fight, string move, string asked, Vector2 aim)
    {
        parts = Moves!.GetMove(move);
        Move = move;
        askedMove = asked;
        moveAtWall = null;
        Aim = aim;
        SecondsInMove = 1f / stepsPerSecond;

        // Whoever begins something new is no longer pushed.
        pushSteps = 0;
        fight.Note(new FightEvent(FightEventKind.MoveBegan, this, null, move, 0, Middle));
        BeginPart(fight, 0);
    }

    private void BeginPart(Fight fight, int index)
    {
        partIndex = index;
        partStep = 1;
        partSteps = Math.Max(CountSteps(parts![index].Seconds), 1);
        reached.Clear();
        HasFrozen = false;
        fight.Note(new FightEvent(FightEventKind.PartBegan, this, null, Move, 0, Middle));
    }

    private void EndMove()
    {
        parts = null;
        Move = null;
        askedMove = null;
        moveAtWall = null;
        partIndex = 0;
        partStep = 0;
        SecondsInMove = 0f;
        reached.Clear();
        Aim = wantedAim;
    }

    private void ChooseVelocity()
    {
        if (Part is DashPart dash)
        {
            float share = dash.GetShareOfWay((float)partStep / partSteps) - dash.GetShareOfWay((float)(partStep - 1) / partSteps);
            Velocity = Aim * (share * dash.Tiles * stepsPerSecond);
            IsCarried = true;
        }
        else if (pushStep < pushSteps)
        {
            // A push gets slower until it stands still. What is left of the way is the square of what is left of the time.
            float before = (float)(pushSteps - pushStep) / pushSteps;
            float after = (float)(pushSteps - ++pushStep) / pushSteps;
            Velocity = push * (((before * before) - (after * after)) * stepsPerSecond);
            IsCarried = true;
        }
        else
        {
            Velocity = Vector2.Zero;
            IsCarried = false;
        }
    }
}
