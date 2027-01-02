// 270101_code
// 261231_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Fights;

/// <summary>All shots of a fight.</summary>
internal sealed class FlyingShots(Fight fight, FightGround ground, LeftClouds clouds, List<PendingHit> hits, int stepsPerSecond)
{
    private readonly List<Shot> shots = [];
    private readonly Stack<Shot> unused = [];
    private int lastNumber;

    public ReadOnlySpan<Shot> All => CollectionsMarshal.AsSpan(shots);

    public void StandStill()
    {
        foreach (Shot shot in shots)
        {
            shot.StandStill();
        }
    }

    public void Fire(in Attack attack, ShootPart part)
    {
        Fighter owner = attack.Attacker;

        for (int index = 0; index < (part.Count ?? 1); index++)
        {
            Begin(
                owner, attack.Moves, part.Shot, attack.Move, part.FindBeginning(owner.Feet, owner.Body), GetDirection(part, attack.Aim, index));
        }
    }

    /// <summary>Sends one shot off from any place. Its name is also the name of its move.</summary>
    public void Send(Fighter owner, MovesFile moves, string name, Vector2 place, Vector2 direction)
    {
        Begin(owner, moves, name, move: name, place, direction);
    }

    /// <summary>Gives the direction of one of the shots that a part sends off.</summary>
    public static Vector2 GetDirection(ShootPart part, Vector2 aim, int index)
    {
        const float FullCircle = 360f;
        int count = part.Count ?? 1;

        if (count == 1)
        {
            return aim;
        }

        float degrees = part.Degrees ?? 0f;

        // In a ring the last one would otherwise fly on top of the first one.
        float turn = degrees >= FullCircle ? index * FullCircle / count : ((float)index / (count - 1) * degrees) - (degrees / 2f);
        return Turning.By(aim, turn > FullCircle / 2f ? turn - FullCircle : turn);
    }

    /// <summary>Takes away every shot that a strike sweeps away.</summary>
    public void SweepWith(Fighter striker, Vector2 aim, FightArea area)
    {
        foreach (Shot shot in shots)
        {
            bool canSweep = !shot.HasEnded && shot.Settings.CanBeSweptAway == true && shot.Side != striker.Side;

            if (canSweep
                && AreaCheck.Reaches(area, 0f, striker.Rectangle, aim, FindBody(shot))
                && ground.IsLineFree(striker.Center, shot.Place))
            {
                shot.HasEnded = true;
                fight.Note(new FightEvent(FightEventKind.ShotSweptAway, shot.Owner, striker, shot.Move, 0, shot.Place, shot.Name));
            }
        }
    }

    public void Step()
    {
        foreach (Shot shot in shots)
        {
            if (!shot.HasEnded)
            {
                Fly(shot);
            }
        }

        ForgetThoseEnded();
    }

    private void Begin(Fighter owner, MovesFile moves, string name, string move, Vector2 place, Vector2 direction)
    {
        ShotSettings settings = moves.GetShot(name);
        Fighter? target = settings.TurnsDegreesPerSecond is null ? null : fight.FindNearestOpponent(owner, settings.Tiles);
        Shot shot = unused.Count > 0 ? unused.Pop() : new Shot();
        shot.Begin(++lastNumber, name, settings, owner, moves, move, place, direction, target);
        owner.ThingCount++;
        shots.Add(shot);
        fight.Note(new FightEvent(FightEventKind.ShotFired, owner, owner, move, 0, shot.Place, shot.Name));
    }

    private static Rectangle FindBody(Shot shot)
    {
        return new Rectangle(shot.Place, shot.Place).Grow(shot.Radius);
    }


    private void Fly(Shot shot)
    {
        shot.StandStill();

        if (shot.Settings.TurnsDegreesPerSecond is float degrees)
        {
            shot.TurnToTarget(AreaCheck.GetDirection(MathF.Min(degrees / stepsPerSecond, 180f)));
        }

        // Many short ways, so that a fast shot never jumps over somebody.
        float tiles = MathF.Min(shot.Settings.TilesPerSecond / stepsPerSecond, shot.TilesLeft);
        int count = Math.Max((int)MathF.Ceiling(tiles / shot.Radius), 1);
        shot.UseUp(tiles);

        for (int index = 0; index < count && !shot.HasEnded; index++)
        {
            Vector2 before = shot.Place;
            shot.Fly(tiles / count);

            if (!ground.IsLineFree(before, shot.Place))
            {
                End(shot, before);
            }
            else if (FindHit(shot))
            {
                End(shot, shot.Place);
            }
        }

        if (!shot.HasEnded && shot.TilesLeft <= 0f)
        {
            End(shot, shot.Place);
        }
    }

    /// <summary>Finds the nearest one whom a shot touches. Whoever is safe lets it fly on.</summary>
    private bool FindHit(Shot shot)
    {
        Blow blow = shot.Settings.Blow;
        Fighter? nearest = null;
        float least = float.MaxValue;

        foreach (Fighter target in ground.FindNear(FindBody(shot)))
        {
            bool canHit = target != shot.Owner && (target.Side != shot.Side || blow.HitsOwnSide);
            float distance = AreaCheck.GetLength(target.Rectangle.FindNearest(shot.Place) - shot.Place);

            if (canHit && distance <= shot.Radius && ground.CanReach(shot.Place, target))
            {
                if (target.CanBeHit)
                {
                    (nearest, least) = distance < least ? (target, distance) : (nearest, least);
                }
                else if (target.IsClosed)
                {
                    // It bounces off, so it is over.
                    fight.Note(new FightEvent(FightEventKind.Blocked, target, shot.Owner, shot.Move, 0, shot.Place, shot.Name));
                    return true;
                }
                else if (shot.NoteAvoided(target.Number))
                {
                    fight.Note(new FightEvent(FightEventKind.Avoided, target, shot.Owner, shot.Move, 0, shot.Place, shot.Name));
                }
            }
        }

        if (nearest is null)
        {
            return false;
        }

        hits.Add(new PendingHit(shot.Owner, nearest, blow, shot.Move, shot.Name, shot.Place, shot.Direction));
        return true;
    }

    private void End(Shot shot, Vector2 place)
    {
        shot.HasEnded = true;
        fight.Note(new FightEvent(FightEventKind.ShotEnded, shot.Owner, shot.Owner, shot.Move, 0, place, shot.Name));

        if (shot.Settings.Leaves is string cloud)
        {
            clouds.Leave(shot.Owner, cloud, shot.Moves.GetCloud(cloud), shot.Move, place);
        }
    }

    private void ForgetThoseEnded()
    {
        int kept = 0;

        foreach (Shot shot in shots)
        {
            if (shot.HasEnded)
            {
                shot.Owner.ThingCount--;
                unused.Push(shot);
            }
            else
            {
                CollectionsMarshal.AsSpan(shots)[kept++] = shot;
            }
        }

        shots.RemoveRange(kept, shots.Count - kept);
    }
}
