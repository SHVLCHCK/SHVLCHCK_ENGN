// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite.Upgrades;

/// <summary>
/// Everything that upgrades and worn things do by themselves while she fights: sparks that jump, ground that shakes, fire behind a roll, bees from her apron and
/// prickles when she is hurt. All of it are shots and clouds of the fight, so it hits, pushes and shows like everything else.
/// </summary>
internal sealed class HeroineTricks
{
    /// <summary>A spark begins this far beside the one from whom it jumps, so that it does not hit them again.</summary>
    private const float SparkGap = 0.05f;

    private const float FullCircle = MathF.Tau;

    private readonly Fight fight;
    private readonly Fighter heroine;
    private readonly TileMap map;

    /// <summary>Where somebody was beaten in this step, and bursts in the next one.</summary>
    private readonly List<Vector2> bursts = new(capacity: 64);

    private readonly List<Fighter> near = new(capacity: 64);
    private readonly int stepsBetweenFires;
    private readonly int stepsBetweenBees;

    private int stepsUntilFire;
    private int stepsUntilBees;
    private bool hasSwingHit;
    private int swingsThatHit;
    private int jumpsLeft;
    private (Vector2 Middle, Vector2 Body, int Number)? sparkFrom;
    private Vector2? shakesAt;
    private bool isHurt;

    /// <param name="fight">The fight.</param>
    /// <param name="heroine">She.</param>
    /// <param name="files">The files with her upgrades already in them.</param>
    /// <param name="map">The walls, through which no spark looks for the next one.</param>
    /// <param name="stepsPerSecond">How many steps the game plays in one second.</param>
    public HeroineTricks(Fight fight, Fighter heroine, FightFiles files, TileMap map, int stepsPerSecond)
    {
        this.fight = fight;
        this.heroine = heroine;
        Files = files;
        this.map = map;
        stepsBetweenFires = Math.Max((int)MathF.Round(Files.Upgrades.SecondsBetweenFires * stepsPerSecond), 1);
        stepsBetweenBees = Math.Max((int)MathF.Round(Files.Upgrades.SecondsBetweenBees * stepsPerSecond), 1);
        stepsUntilBees = stepsBetweenBees;
    }

    /// <summary>The files with everything that changes her numbers in them. They change when she wears something else.</summary>
    public FightFiles Files { get; set; }

    private HeroineExtras Extras => Files.Extras;

    /// <summary>Sends everything off. Call it between the beginning and the end of a step of the fight.</summary>
    public void Send()
    {
        if (heroine.IsBeaten || heroine.IsGone)
        {
            return;
        }

        LeaveFire();
        SendBees();
        SendSpark();

        foreach (Vector2 burst in bursts)
        {
            fight.LeaveCloud(heroine, Files.Moves, UpgradeMath.Burst, burst);
        }

        bursts.Clear();

        if (shakesAt is Vector2 place)
        {
            fight.LeaveCloud(heroine, Files.Moves, UpgradeMath.ShakenGround, place);
            shakesAt = null;
        }

        if (isHurt)
        {
            fight.LeaveCloud(heroine, Files.Moves, UpgradeMath.Prickles, heroine.Center);
            isHurt = false;
        }
    }

    /// <summary>Hears what happened. Call it after the end of a step of the fight. What follows from it comes one step later.</summary>
    /// <param name="swing">The move of her tool.</param>
    public void Listen(string swing)
    {
        foreach (FightEvent happened in fight.Events)
        {
            if (happened.Kind == FightEventKind.MoveBegan && happened.Fighter == heroine)
            {
                hasSwingHit = false;
            }
            else if (happened.Kind == FightEventKind.Hit && happened.Fighter == heroine)
            {
                isHurt = Extras.HasPrickles;
            }
            else if (happened.Kind == FightEventKind.Hit && happened.Attacker == heroine)
            {
                NoteHit(happened, swing);
            }
            else if (happened.Kind == FightEventKind.Beaten && happened.Attacker == heroine && Extras.LetsThemBurst && happened.Thing != UpgradeMath.Burst)
            {
                // Whoever is beaten by a burst does not burst, or a crowd would be gone after one blow.
                bursts.Add(happened.Fighter.Center);
            }
        }
    }

    private void NoteHit(in FightEvent hit, string swing)
    {
        if (hit.Thing is null && hit.Move == swing && !hasSwingHit)
        {
            hasSwingHit = true;
            swingsThatHit++;
            jumpsLeft = Extras.SparkJumps;
            JumpFrom(hit.Fighter);

            if (Extras.ShakesGround && swingsThatHit % Files.Upgrades.SwingsUntilShake == 0)
            {
                shakesAt = hit.Fighter.Center;
            }
        }
        else if (hit.Thing == UpgradeMath.Spark)
        {
            JumpFrom(hit.Fighter);
        }
    }

    private void JumpFrom(Fighter victim)
    {
        sparkFrom = jumpsLeft > 0 ? (victim.Center, victim.Body, victim.Number) : null;
    }

    private void SendSpark()
    {
        if (sparkFrom is not (Vector2 middle, Vector2 body, int number))
        {
            return;
        }

        sparkFrom = null;

        if (FindNext(middle, number) is Vector2 next && next != middle)
        {
            Vector2 way = Vector2.Normalize(next - middle);
            float gap = (body.Length() / 2f) + (Files.Moves.Shots![UpgradeMath.Spark].Size / 2f) + SparkGap;
            fight.SendShot(heroine, Files.Moves, UpgradeMath.Spark, middle + (way * gap), way);
            jumpsLeft--;
        }
    }

    /// <summary>Finds the nearest enemy apart from the one from whom the spark jumps.</summary>
    private Vector2? FindNext(Vector2 middle, int number)
    {
        fight.FindWithin(middle, Files.Upgrades.TilesToNextSpark, near, FightSide.Enemies);
        Vector2? next = null;
        float least = float.MaxValue;

        foreach (Fighter enemy in near)
        {
            float distance = Vector2.DistanceSquared(enemy.Center, middle);

            if (enemy.Number != number && !enemy.IsBeaten && !enemy.IsHidden && distance < least && map.IsLineFree(middle, enemy.Center))
            {
                (next, least) = (enemy.Center, distance);
            }
        }

        return next;
    }

    private void LeaveFire()
    {
        stepsUntilFire = Math.Max(stepsUntilFire - 1, 0);

        if (Extras.LeavesFire && stepsUntilFire == 0 && heroine is { Move: RoomVisit.Roll, Part: DashPart })
        {
            fight.LeaveCloud(heroine, Files.Moves, UpgradeMath.HotEarth, heroine.Feet);
            stepsUntilFire = stepsBetweenFires;
        }
    }

    /// <summary>The bees wait until somebody is near enough for them.</summary>
    private void SendBees()
    {
        stepsUntilBees = Math.Max(stepsUntilBees - 1, 0);

        if (Extras.ApronBees == 0 || stepsUntilBees > 0)
        {
            return;
        }

        fight.FindWithin(heroine.Center, Files.Moves.Shots![UpgradeMath.Bee].Tiles, near, FightSide.Enemies);

        if (near.Count == 0)
        {
            return;
        }

        for (int bee = 0; bee < Extras.ApronBees; bee++)
        {
            fight.SendShot(
                heroine, Files.Moves, UpgradeMath.Bee, heroine.Center, Vector2.Transform(heroine.Aim, Matrix3x2.CreateRotation(FullCircle * bee / Extras.ApronBees)));
        }

        stepsUntilBees = stepsBetweenBees;
    }
}
