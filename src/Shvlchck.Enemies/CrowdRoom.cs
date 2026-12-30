// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Where somebody in a crowd can go in this step.</summary>
/// <param name="Drive">The direction that is left when nobody is in the way. It is 1 long at most.</param>
/// <param name="Aside">How fast to step aside, in tiles per second.</param>
internal readonly record struct CrowdStep(Vector2 Drive, Vector2 Aside);

/// <summary>Finds room for everybody in a crowd.</summary>
/// <remarks>
/// Three rules are enough. Whoever is too close to somebody else steps aside. Nobody walks into somebody who is nearer to the goal, but
/// goes past them: of two, exactly one is always nearer, so two who meet in a door can never both wait for the other. And whoever stands
/// at the end of a line, although there is still room on the other sides of the goal, goes around it.<br/>
/// Everybody looks at where the others were at the beginning of the step, so it does not matter who moves first.
/// </remarks>
internal sealed class CrowdRoom(Fight fight, MakingRoom settings)
{
    /// <summary>How much of making room the one does who is nearer to the goal. The other one does the rest.</summary>
    private const float ShareOfFirst = 0.2f;

    /// <summary>From here on somebody ahead is in the way. 1 is where two have exactly the room that they like.</summary>
    private const float ClosenessInTheWay = 1.1f;

    /// <summary>With less than this share of the way left, somebody stands still. Otherwise a crowd that has arrived would never be calm.</summary>
    private const float LeastDrive = 0.3f;

    /// <summary>With less than this share of the straight way left, it is better to go around, if somebody may.</summary>
    private const float DriveThatIsFine = 0.8f;

    /// <summary>How much closer than they like two must be before they step aside. It keeps those who stand from trembling.</summary>
    private const float ClosenessThatIsFine = 0.92f;

    private readonly List<Fighter> found = [];

    /// <param name="enemy">Who wants to go.</param>
    /// <param name="goal">Whom they follow, for whom everybody makes room.</param>
    /// <param name="direction">Where the enemy wants to go, one tile long, or zero.</param>
    /// <param name="wayAround">Where to go when others are in the way, one tile long, or zero for waiting.</param>
    public CrowdStep FindStep(Enemy enemy, Fighter goal, Vector2 direction, Vector2 wayAround)
    {
        Fighter fighter = enemy.Fighter;
        float reach = (MathF.Max(fighter.Body.X, fighter.Body.Y) / 2f) + (settings.TilesApart * ClosenessInTheWay);
        fight.FindWithin(fighter.PreviousFeet + new Vector2(0f, fighter.Body.Y / 2f), reach, found);
        Vector2 aside = Vector2.Zero;
        Vector2 drive = direction;
        Vector2 around = wayAround;

        foreach (Fighter other in found)
        {
            if (other == fighter || (other.Side != FightSide.Enemies && other != goal))
            {
                continue;
            }

            (Vector2 away, float closeness) = Compare(fighter, other);
            bool goesFirst = other == goal || IsNearerToGoal(other, fighter);

            if (closeness < ClosenessThatIsFine)
            {
                float share = other == goal ? 1f : goesFirst ? 1f - ShareOfFirst : ShareOfFirst;
                aside += away * ((ClosenessThatIsFine - closeness) * 4f * share);
            }

            if (goesFirst && closeness < ClosenessInTheWay)
            {
                drive = LeaveOut(drive, away);
                around = LeaveOut(around, away);
            }
        }

        float left = GetLength(drive);
        float leftAround = GetLength(around);

        // Straight on is better as long as it is almost free.
        if (left < DriveThatIsFine && leftAround > left)
        {
            drive = around;
            left = leftAround;
        }

        return new CrowdStep(left >= LeastDrive ? drive : Vector2.Zero, LimitLength(aside, 1f) * settings.TilesPerSecond);
    }

    /// <summary>Says how close two are. Bodies are often wider than high, so the distance counts in sizes of the bodies.</summary>
    /// <returns>The direction away from the other one, and the closeness, where 1 is exactly the room that they like.</returns>
    private (Vector2 Away, float Closeness) Compare(Fighter fighter, Fighter other)
    {
        Vector2 room = ((fighter.Body + other.Body) / 2f) + new Vector2(settings.TilesApart, settings.TilesApart);
        Vector2 way = fighter.PreviousFeet - other.PreviousFeet + new Vector2(0f, (fighter.Body.Y - other.Body.Y) / 2f);
        Vector2 inSizes = way / room;
        float closeness = GetLength(inSizes);
        float distance = GetLength(way);

        if (distance > 0f)
        {
            return (way / distance, closeness);
        }

        // Two at exactly the same place go to opposite sides.
        return (new Vector2(fighter.Number < other.Number ? -1f : 1f, 0f), 0f);
    }

    private static bool IsNearerToGoal(Fighter other, Fighter fighter)
    {
        return other.TilesFromGoal < fighter.TilesFromGoal
            || (other.TilesFromGoal == fighter.TilesFromGoal && other.Number < fighter.Number);
    }

    /// <summary>Leaves out the part of a way that leads toward somebody, so that only going past them is left.</summary>
    private static Vector2 LeaveOut(Vector2 drive, Vector2 away)
    {
        float toward = -((drive.X * away.X) + (drive.Y * away.Y));
        return toward > 0f ? drive + (away * toward) : drive;
    }

    private static Vector2 LimitLength(Vector2 vector, float most)
    {
        float length = GetLength(vector);
        return length > most ? vector * (most / length) : vector;
    }

    private static float GetLength(Vector2 vector)
    {
        return MathF.Sqrt((vector.X * vector.X) + (vector.Y * vector.Y));
    }
}
