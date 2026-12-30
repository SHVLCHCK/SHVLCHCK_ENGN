// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies;

/// <summary>What an enemy with a mind wants in this step.</summary>
/// <param name="Direction">Where to go, one tile long, or zero.</param>
/// <param name="SpeedShare">How much of its speed it uses.</param>
/// <param name="Look">Where it looks, or zero for where it looked before.</param>
/// <param name="IsFirm">Whether it does not step aside, because an attack must do what its warning showed.</param>
internal readonly record struct MindStep(Vector2 Direction, float SpeedShare, Vector2 Look, bool IsFirm);

/// <summary>Decides for enemies what to do: stroll, notice somebody, wait at a distance, attack, give up and go home.</summary>
/// <param name="map">The map, or null on open ground.</param>
/// <param name="ways">Knows the ways home.</param>
/// <param name="random">The random numbers of the game.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
/// <param name="mostAttackersAtOnce">How many can attack at the same time, or null for all.</param>
internal sealed class EnemyMinds(TileMap? map, WaysHome ways, RandomNumbers random, int stepsPerSecond, int? mostAttackersAtOnce)
{
    /// <summary>How much closer than it wants to wait somebody may come before it steps back, in tiles. Without it, it would tremble.</summary>
    private const float SlackOfWaiting = 0.75f;

    /// <summary>How much closer than it has to be it goes before it attacks, so that one step of the hero does not matter.</summary>
    private const float ShareOfAttackDistance = 0.9f;

    private const float UsualShareOfStroll = 0.4f;

    /// <summary>How many of each kind attack now, for kinds with a number of their own.</summary>
    private readonly Dictionary<string, int> attackersOfKind = [];
    private readonly BossMind bosses = new(random, stepsPerSecond);
    private int attackers;

    /// <summary>Gets or sets how fast everybody is. It makes the pauses between two attacks shorter too.</summary>
    public float Tempo { get; set; } = 1f;

    /// <summary>Counts who attacks. Those who rest after an attack no longer count.</summary>
    public void CountAttackers(ReadOnlySpan<Enemy> enemies)
    {
        attackers = 0;
        attackersOfKind.Clear();

        foreach (Enemy enemy in enemies)
        {
            if (enemy.HasMind && IsAttacking(enemy.Fighter))
            {
                NoteAttacker(enemy);
            }
        }
    }

    /// <summary>Begins to live, when it comes into the fight.</summary>
    public void Begin(Enemy enemy)
    {
        enemy.Activity = enemy.Settings.Notices is null ? EnemyActivity.Following : EnemyActivity.AtHome;
        enemy.Home = enemy.Fighter.Feet;
        enemy.StrollGoal = null;
        enemy.StepsUntilAttack = 0;
        enemy.StepsOfRest = PickRest(enemy);
        enemy.WasAttacking = false;
        enemy.HasJustNoticed = false;
        enemy.HasJustGivenUp = false;
        BossMind.Begin(enemy);
    }

    /// <summary>Lets somebody go after the hero from the beginning.</summary>
    public static void Send(Enemy enemy)
    {
        enemy.IsSent = true;
        enemy.Activity = EnemyActivity.Following;
    }

    /// <summary>Looks whether the hero is near enough or too far away. Call it once in each step, before anybody moves.</summary>
    public void LookAround(Enemy enemy, Fighter goal)
    {
        enemy.HasJustNoticed = false;
        enemy.HasJustGivenUp = false;
        enemy.StepsUntilAttack = Math.Max(enemy.StepsUntilAttack - 1, 0);

        if (enemy.Fighter.IsBeaten || enemy.Settings.Notices is not EnemyNotices notices)
        {
            return;
        }

        if (enemy.Activity != EnemyActivity.Following)
        {
            if (!goal.IsBeaten && (WasJustHit(enemy.Fighter) || Sees(enemy.Fighter, goal, notices)))
            {
                ways.GiveBack(enemy);
                enemy.StrollGoal = null;
                enemy.NextFeet = null;
                enemy.Activity = EnemyActivity.Following;
                enemy.HasJustNoticed = true;
                enemy.StepsUntilAttack = Math.Max(enemy.StepsUntilAttack, CountSteps(enemy.Settings.SecondsBetweenAttacks?.Least ?? 0f));
            }
        }
        else if (enemy.Fighter.Move is null && !enemy.Fighter.IsDazed && (goal.IsBeaten || (!enemy.IsSent && IsTooFar(enemy.Fighter, goal, notices))))
        {
            // Whoever does not walk around freely never left its home.
            enemy.Activity = enemy.Settings.Goes is EnemyWalk ? EnemyActivity.GoingHome : EnemyActivity.AtHome;
            enemy.HasJustGivenUp = true;
        }
    }

    /// <summary>Decides what somebody who can move wants.</summary>
    /// <param name="enemy">The enemy.</param>
    /// <param name="goal">Whom it is after.</param>
    /// <param name="wayToGoal">The direction in which the next place on the way to the goal is, or zero.</param>
    public MindStep Decide(Enemy enemy, Fighter goal, Vector2 wayToGoal)
    {
        switch (enemy.Activity)
        {
            case EnemyActivity.AtHome:
                Vector2 stroll = Stroll(enemy);
                return new MindStep(stroll, (enemy.Settings.Before as StrollBefore)?.SpeedShare ?? UsualShareOfStroll, stroll, IsFirm: false);

            case EnemyActivity.GoingHome:
                Vector2 home = GoHome(enemy);
                return new MindStep(home, 1f, home, IsFirm: false);

            default:
                return Fight(enemy, goal, wayToGoal);
        }
    }

    /// <summary>
    /// Lets somebody attack in a view from the side, who otherwise goes on as always. It looks to the side of the hero, and only shots and
    /// those who fly also aim up and down.
    /// </summary>
    public void AttackFromTheSide(Enemy enemy, Fighter goal)
    {
        Fighter fighter = enemy.Fighter;
        Vector2 toGoal = goal.Middle - fighter.Middle;

        if (fighter.Move is not null)
        {
            GoOnAttacking(enemy, goal);

            if (fighter.IsAiming)
            {
                AimFromTheSide(enemy, toGoal);
            }

            return;
        }

        if (enemy.Settings.Stages is not null)
        {
            FightAsBossFromTheSide(enemy, goal, toGoal);
            return;
        }

        RestAfterAttack(enemy);

        if (enemy.Side!.CanAttack && WantsToAttack(enemy, goal) && PickAttack(enemy, goal, Lengths.Get(toGoal)) is int attack)
        {
            enemy.AimsFreely = enemy.ShotsInAttack[attack] || enemy.Settings.Goes is EnemyFly;
            AimFromTheSide(enemy, toGoal);
            BeginAttack(enemy, attack);
        }
        else if (enemy.Settings.Goes is EnemyStand && toGoal.X != 0f)
        {
            enemy.Side.Face(right: toGoal.X > 0f);
        }
    }

    private void FightAsBossFromTheSide(Enemy enemy, Fighter goal, Vector2 toGoal)
    {
        enemy.AimsFreely = false;

        // In the air it could not see the ground on which its first move begins.
        if (!enemy.Side!.CanAttack || bosses.BeginStage(enemy, Tempo))
        {
            return;
        }

        bosses.RestAfterMove(enemy, Tempo);

        if (bosses.ChooseMove(enemy, goal) is string move)
        {
            enemy.AimsFreely = enemy.Settings.Goes is EnemyFly || HasShot(enemy, move);
            AimFromTheSide(enemy, toGoal);
            enemy.Fighter.Wish(move);
        }
        else if (enemy.Settings.Goes is EnemyStand && toGoal.X != 0f)
        {
            enemy.Side.Face(right: toGoal.X > 0f);
        }
    }

    private static bool HasShot(Enemy enemy, string move)
    {
        // A plain loop, because the ready methods make garbage.
        foreach (MovePart part in enemy.Fighter.Moves!.GetMove(move))
        {
            if (part is ShootPart)
            {
                return true;
            }
        }

        return false;
    }

    private static void AimFromTheSide(Enemy enemy, Vector2 toGoal)
    {
        bool isRight = toGoal.X == 0f ? enemy.Side!.FacesRight : toGoal.X > 0f;
        enemy.Side!.Face(isRight);
        enemy.Fighter.TurnTo(enemy.AimsFreely ? toGoal : new Vector2(isRight ? 1f : -1f, 0f));
        enemy.Fighter.NoteTarget(enemy.Fighter.Middle + toGoal);
    }

    private static bool IsAttacking(Fighter fighter)
    {
        return fighter.Part is not (null or RestPart) || fighter.WishedMove is not null;
    }

    private static bool WasJustHit(Fighter fighter)
    {
        const float AboutOneStep = 0.05f;
        return fighter.SecondsSinceHit <= AboutOneStep;
    }

    private bool Sees(Fighter fighter, Fighter goal, EnemyNotices notices)
    {
        return Lengths.IsWithin(goal.Middle - fighter.Middle, notices.WithinTiles) && IsLineFree(fighter, goal);
    }

    private static bool IsTooFar(Fighter fighter, Fighter goal, EnemyNotices notices)
    {
        return notices.GivesUpBeyondTiles is float tiles && !Lengths.IsWithin(goal.Middle - fighter.Middle, tiles);
    }

    private bool IsLineFree(Fighter fighter, Fighter goal)
    {
        return map is null || map.IsLineFree(fighter.Middle, goal.Middle);
    }

    private Vector2 Stroll(Enemy enemy)
    {
        if (enemy.Settings.Before is not StrollBefore stroll)
        {
            return Vector2.Zero;
        }

        if (enemy.StrollGoal is Vector2 goal)
        {
            Vector2 way = goal - enemy.Fighter.Feet;
            bool isBlocked = enemy.Velocity == Vector2.Zero && enemy.StepsOfRest-- <= 0;

            if (!isBlocked && !Lengths.IsWithin(way, enemy.TilesPerSecond / stepsPerSecond))
            {
                return Lengths.GetDirection(way);
            }

            enemy.StrollGoal = null;
            enemy.StepsOfRest = PickRest(enemy);
        }
        else if (--enemy.StepsOfRest <= 0)
        {
            Vector2 aside = new(random.NextFloat(-stroll.Tiles, stroll.Tiles), random.NextFloat(-stroll.Tiles, stroll.Tiles));
            Vector2 place = enemy.Home + aside;
            bool isFree = ways.IsStraightWayFree(enemy, place);
            enemy.StrollGoal = isFree ? place : null;

            // On the way, this is how long it tries to get past others. Between walls, it soon tries another place.
            enemy.StepsOfRest = isFree ? stepsPerSecond / 2 : stepsPerSecond / 4;
        }

        return Vector2.Zero;
    }

    private Vector2 GoHome(Enemy enemy)
    {
        if (!ways.HasArrived(enemy))
        {
            return ways.FindDirection(enemy);
        }

        ways.GiveBack(enemy);
        enemy.Activity = EnemyActivity.AtHome;
        enemy.StepsOfRest = PickRest(enemy);
        return Vector2.Zero;
    }

    private MindStep Fight(Enemy enemy, Fighter goal, Vector2 wayToGoal)
    {
        Fighter fighter = enemy.Fighter;
        Vector2 toGoal = goal.Middle - fighter.Middle;
        Vector2 look = Lengths.GetDirection(toGoal);

        if (fighter.Move is not null)
        {
            GoOnAttacking(enemy, goal);
            return new MindStep(wayToGoal, 1f, look, IsFirm: fighter.Part is not RestPart);
        }

        if (enemy.Settings.Stages is not null)
        {
            return FightAsBoss(enemy, goal, toGoal, look, wayToGoal);
        }

        RestAfterAttack(enemy);
        bool wantsToAttack = WantsToAttack(enemy, goal);

        if (wantsToAttack && PickAttack(enemy, goal, Lengths.Get(toGoal)) is int attack)
        {
            fighter.TurnTo(look);
            BeginAttack(enemy, attack);
            return new MindStep(Vector2.Zero, 1f, look, IsFirm: true);
        }

        return new MindStep(KeepDistance(enemy, toGoal, wayToGoal, wantsToAttack), 1f, look, IsFirm: false);
    }

    /// <summary>A boss waits for nobody else, and does its moves from any distance. So no stage can hang.</summary>
    private MindStep FightAsBoss(Enemy enemy, Fighter goal, Vector2 toGoal, Vector2 look, Vector2 wayToGoal)
    {
        if (bosses.BeginStage(enemy, Tempo))
        {
            return new MindStep(Vector2.Zero, 1f, look, IsFirm: true);
        }

        bosses.RestAfterMove(enemy, Tempo);

        if (bosses.ChooseMove(enemy, goal) is string move)
        {
            enemy.Fighter.TurnTo(look);
            enemy.Fighter.Wish(move);
            return new MindStep(Vector2.Zero, 1f, look, IsFirm: true);
        }

        return new MindStep(KeepDistance(enemy, toGoal, wayToGoal, wantsToAttack: false), 1f, look, IsFirm: false);
    }

    private static void GoOnAttacking(Enemy enemy, Fighter goal)
    {
        enemy.WasAttacking = true;

        if (goal.IsBeaten && enemy.Fighter.Part is WarnPart)
        {
            enemy.Fighter.StopMove();
        }
    }

    private void RestAfterAttack(Enemy enemy)
    {
        if (enemy.WasAttacking)
        {
            enemy.WasAttacking = false;
            enemy.StepsUntilAttack = Pick(enemy.Settings.SecondsBetweenAttacks, Tempo);
        }
    }

    private bool WantsToAttack(Enemy enemy, Fighter goal)
    {
        return enemy.Settings.Attacks is not null && enemy.StepsUntilAttack == 0 && !goal.IsBeaten && CanAttackNow(enemy);
    }

    private void BeginAttack(Enemy enemy, int attack)
    {
        enemy.Fighter.Wish(enemy.Settings.Attacks![attack].Move);
        NoteAttacker(enemy);
    }

    /// <summary>Goes closer, steps back, or stands.</summary>
    private static Vector2 KeepDistance(Enemy enemy, Vector2 toGoal, Vector2 wayToGoal, bool wantsToAttack)
    {
        // Without a distance to wait at, it goes on until it stands beside the hero.
        float waitsAt = enemy.Settings.WaitsAtTiles ?? 0f;
        float wanted = wantsToAttack ? MathF.Min(enemy.TilesOfLongestAttack * ShareOfAttackDistance, MathF.Max(waitsAt, 0.1f)) : waitsAt;

        if (!enemy.SeesGoal || !Lengths.IsWithin(toGoal, wanted))
        {
            return wayToGoal;
        }

        return waitsAt > SlackOfWaiting && Lengths.IsWithin(toGoal, waitsAt - SlackOfWaiting) && !wantsToAttack
            ? -Lengths.GetDirection(toGoal)
            : Vector2.Zero;
    }

    private bool CanAttackNow(Enemy enemy)
    {
        return attackers < (mostAttackersAtOnce ?? int.MaxValue)
            && (enemy.Settings.MostAttackersAtOnce is not int most || attackersOfKind.GetValueOrDefault(enemy.Name) < most);
    }

    private void NoteAttacker(Enemy enemy)
    {
        attackers++;

        if (enemy.Settings.MostAttackersAtOnce is not null)
        {
            attackersOfKind[enemy.Name] = attackersOfKind.GetValueOrDefault(enemy.Name) + 1;
        }
    }

    /// <summary>Picks one of the attacks that would reach the hero from here, or gives null when there is none.</summary>
    private int? PickAttack(Enemy enemy, Fighter goal, float distance)
    {
        IReadOnlyList<EnemyAttack> attacks = enemy.Settings.Attacks!;
        int count = 0;

        for (int index = 0; index < attacks.Count; index++)
        {
            count += Fits(enemy, index, goal, distance) ? 1 : 0;
        }

        int left = count > 1 ? random.NextInteger(0, count - 1) : 0;

        for (int index = 0; count > 0 && index < attacks.Count; index++)
        {
            if (Fits(enemy, index, goal, distance) && left-- == 0)
            {
                return index;
            }
        }

        return null;
    }

    private bool Fits(Enemy enemy, int attack, Fighter goal, float distance)
    {
        if (enemy.Side is not null)
        {
            return distance <= enemy.Settings.Attacks![attack].WithinTiles
                && IsLineFree(enemy.Fighter, goal)
                && (IsLevel(enemy.Fighter, goal) || enemy.ShotsInAttack[attack] || enemy.JumpsInAttack[attack] || enemy.Settings.Goes is EnemyFly);
        }

        return distance <= enemy.Settings.Attacks![attack].WithinTiles
            && (enemy.DashesInAttack[attack] ? ways.IsWayToGoalFree(enemy, goal) : IsLineFree(enemy.Fighter, goal));
    }

    /// <summary>Whether two stand at about the same height, so that an attack along the ground can reach.</summary>
    private static bool IsLevel(Fighter fighter, Fighter goal)
    {
        const float SmallStep = 0.5f;
        return goal.Feet.Y < fighter.Feet.Y + fighter.Body.Y + SmallStep && fighter.Feet.Y < goal.Feet.Y + goal.Body.Y + SmallStep;
    }

    private int PickRest(Enemy enemy)
    {
        return enemy.Settings.Before is StrollBefore stroll ? Pick(stroll.SecondsOfRest, tempo: 1f) : 0;
    }

    private int Pick(SecondsBetween? range, float tempo)
    {
        return range is null ? 0 : CountSteps(random.NextFloat(range.Least, range.Most) / tempo);
    }

    private int CountSteps(float seconds)
    {
        return (int)MathF.Round(seconds * stepsPerSecond);
    }
}
