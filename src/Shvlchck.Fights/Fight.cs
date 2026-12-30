// 261230_code
// 261230_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Fights;

/// <summary>A fight in real time, with any number of fighters, seen from above or from the side.</summary>
/// <remarks>
/// In each step of the game, first say what everybody wants. Then call <see cref="BeginStep"/>. If it says yes, move everybody who walks
/// or is carried, and call <see cref="EndStep"/>, which finds out who was hit. Afterward, <see cref="Events"/> has everything that
/// happened, for sounds, effects and points.<br/>
/// The fight knows no walls and no pictures. The same steps have the same result on every computer, and no step makes garbage once the
/// lists are long enough.
/// </remarks>
public sealed class Fight
{
    private readonly int stepsPerSecond;
    private readonly Func<Vector2, Vector2, bool>? isLineFree;
    private readonly List<Fighter> fighters = [];
    private readonly List<FightEvent> events = [];
    private readonly FightGrid grid = new();
    private readonly List<Fighter> found = [];
    private readonly List<(Fighter Attacker, Fighter Target, Blow Blow, string? Move)> hits = [];

    /// <summary>Those who are gone. Their objects are used again only in the step after, so that the game can still look at them.</summary>
    private readonly List<Fighter> justGone = [];
    private readonly Stack<Fighter> unused = [];
    private int lastNumber;
    private int frozenStepsLeft;
    private bool isInStep;

    /// <summary>Creates a fight without anybody.</summary>
    /// <param name="stepsPerSecond">How many steps make one second, which is <c>stepsPerSecond</c> in <c>game.json</c>.</param>
    /// <param name="isLineFree">
    /// Says whether an attack can get from one place to another, so that nobody hits through a wall. For a tile map, give
    /// <c>map.IsLineFree</c>. Null when there are no walls.
    /// </param>
    public Fight(int stepsPerSecond, Func<Vector2, Vector2, bool>? isLineFree = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        this.stepsPerSecond = stepsPerSecond;
        this.isLineFree = isLineFree;
    }

    /// <summary>Gets everybody in the fight, in the order in which they came. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<Fighter> Fighters => CollectionsMarshal.AsSpan(fighters);

    /// <summary>Gets what happened in the last step, in its order. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<FightEvent> Events => CollectionsMarshal.AsSpan(events);

    /// <summary>Gets whether the fight stands still for a moment, because a hit was heavy.</summary>
    public bool IsFrozen => frozenStepsLeft > 0;

    /// <summary>Brings somebody into the fight, who looks down at first.</summary>
    /// <param name="side">Whom they fight for.</param>
    /// <param name="settings">What they can take.</param>
    /// <param name="moves">What they can do, or null for nothing.</param>
    /// <param name="body">How wide and high the body is, in tiles. For somebody who walks, take the box of the walker.</param>
    /// <param name="feet">The middle of the lower side of the body, in tiles.</param>
    /// <returns>The fighter.</returns>
    public Fighter Add(FightSide side, FighterSettings settings, MovesFile? moves, Vector2 body, Vector2 feet)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.ThrowIfWrong();
        NumberCheck.ThrowIfNotAboveZero(body.X, nameof(body));
        NumberCheck.ThrowIfNotAboveZero(body.Y, nameof(body));
        NumberCheck.ThrowIfNotFinite(feet, nameof(feet));

        Fighter fighter = unused.Count > 0 ? unused.Pop() : new Fighter(stepsPerSecond);
        fighter.Enter(++lastNumber, side, settings, moves, body, feet);
        fighters.Add(fighter);
        return fighter;
    }

    /// <summary>
    /// Takes somebody out of the fight who was not beaten, such as one who runs away. Nothing can hit them from now on. The next step says
    /// <see cref="FightEventKind.Gone"/>.
    /// </summary>
    /// <param name="fighter">The fighter.</param>
    public void Remove(Fighter fighter)
    {
        ArgumentNullException.ThrowIfNull(fighter);

        if (!fighters.Contains(fighter))
        {
            throw new ArgumentException("This fighter is not in the fight.", nameof(fighter));
        }

        fighter.IsGone = true;
    }

    /// <summary>
    /// Begins a step: moves go on or begin, and everybody knows how fast to go. When it says no, the fight stands still for a moment after
    /// a heavy hit. Then move nobody, and do not call <see cref="EndStep"/>. What somebody asked for is not forgotten.
    /// </summary>
    /// <returns>Whether the step takes place.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the step before has not ended.</exception>
    public bool BeginStep()
    {
        if (isInStep)
        {
            throw new InvalidOperationException("The last step has not ended. Call EndStep after everybody has moved.");
        }

        events.Clear();

        if (frozenStepsLeft > 0)
        {
            frozenStepsLeft--;

            foreach (Fighter fighter in fighters)
            {
                fighter.StandStill();
            }

            return false;
        }

        isInStep = true;
        ReuseThoseGone();

        foreach (Fighter fighter in fighters)
        {
            if (fighter.IsGone || !fighter.BeginStep(this))
            {
                fighter.IsGone = true;
                justGone.Add(fighter);
                Note(new FightEvent(FightEventKind.Gone, fighter, null, null, 0, fighter.Middle));
            }
        }

        if (justGone.Count > 0)
        {
            fighters.RemoveAll(static fighter => fighter.IsGone);
        }

        grid.Fill(Fighters);
        return true;
    }

    /// <summary>Ends a step: finds out who was hit. Everybody who hits at the same moment counts, also two who hit each other.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no step has begun.</exception>
    public void EndStep()
    {
        if (!isInStep)
        {
            throw new InvalidOperationException("No step has begun. Call BeginStep first, and EndStep only when it says yes.");
        }

        isInStep = false;
        grid.Fill(Fighters);
        hits.Clear();

        foreach (Fighter attacker in fighters)
        {
            if (!attacker.IsGone && attacker.Part?.Blow is Blow blow)
            {
                FindHits(attacker, blow);
            }
        }

        foreach ((Fighter attacker, Fighter target, Blow blow, string? move) in hits)
        {
            Hit(attacker, target, blow, move);
        }
    }

    /// <summary>
    /// Finds everybody within a circle, quickly also in a large crowd. While a step goes on, it looks at where everybody was at its
    /// beginning, so that it does not matter who moves first. Whoever is beaten is not found.
    /// </summary>
    /// <param name="middle">The middle of the circle, in tiles.</param>
    /// <param name="tiles">How far it reaches. Whoever is touched by it is found.</param>
    /// <param name="found">Gets everybody who is found. It is emptied first, so that the same list can be used in each step.</param>
    /// <param name="side">Only those on this side, or null for all.</param>
    public void FindWithin(Vector2 middle, float tiles, List<Fighter> found, FightSide? side = null)
    {
        ArgumentNullException.ThrowIfNull(found);
        NumberCheck.ThrowIfNotFinite(middle, nameof(middle));
        NumberCheck.ThrowIfBelowZero(tiles, nameof(tiles));
        found.Clear();
        grid.Collect(new Rectangle(middle, middle).Grow(tiles), found);
        int kept = 0;

        for (int index = 0; index < found.Count; index++)
        {
            Fighter fighter = found[index];
            Vector2 feet = isInStep ? fighter.PreviousFeet : fighter.Feet;
            Vector2 way = Rectangle.OfBody(feet, fighter.Body).FindNearest(middle) - middle;

            if ((side is null || fighter.Side == side) && (way.X * way.X) + (way.Y * way.Y) <= tiles * tiles)
            {
                found[kept++] = fighter;
            }
        }

        found.RemoveRange(kept, found.Count - kept);
    }

    internal void Note(FightEvent happened)
    {
        events.Add(happened);
    }

    private void ReuseThoseGone()
    {
        foreach (Fighter fighter in justGone)
        {
            unused.Push(fighter);
        }

        justGone.Clear();
    }

    private void FindHits(Fighter attacker, Blow blow)
    {
        Rectangle body = attacker.Rectangle;
        found.Clear();
        grid.Collect(AreaCheck.FindBounds(blow.Area, blow.TilesAroundBody, body, attacker.Aim), found);

        foreach (Fighter target in found)
        {
            bool canHit = target != attacker && (target.Side != attacker.Side || blow.HitsOwnSide);

            if (canHit && AreaCheck.Reaches(blow.Area, blow.TilesAroundBody, body, attacker.Aim, target.Rectangle) && IsWayFree(attacker, target))
            {
                NoteReached(attacker, target, blow);
            }
        }
    }

    /// <summary>Whoever is safe can still be hit later by the same attack, but the game hears only once that it was avoided.</summary>
    private void NoteReached(Fighter attacker, Fighter target, Blow blow)
    {
        // Numbers above 0 are for hits, and the same ones below 0 for attacks that were avoided.
        if (!target.IsSafe)
        {
            if (attacker.NoteReached(target.Number))
            {
                hits.Add((attacker, target, blow, attacker.Move));
            }
        }
        else if (!attacker.HasReached(target.Number) && attacker.NoteReached(-target.Number))
        {
            Note(new FightEvent(FightEventKind.Avoided, target, attacker, attacker.Move, 0, FindPlaceOfHit(attacker, target)));
        }
    }

    /// <summary>It is enough when the middle or the nearest place of the body can be reached.</summary>
    private bool IsWayFree(Fighter attacker, Fighter target)
    {
        return isLineFree is null
            || isLineFree(attacker.Middle, target.Middle)
            || isLineFree(attacker.Middle, FindPlaceOfHit(attacker, target));
    }

    private static Vector2 FindPlaceOfHit(Fighter attacker, Fighter target)
    {
        return target.Rectangle.FindNearest(attacker.Middle);
    }

    private void Hit(Fighter attacker, Fighter target, Blow blow, string? move)
    {
        // Another hit of the same step can have beaten them, or have made them safe.
        if (target.IsBeaten || target.IsSafeAfterHit)
        {
            return;
        }

        Vector2 place = FindPlaceOfHit(attacker, target);
        target.TakeHit(blow, FindPushDirection(attacker, target, blow));
        Note(new FightEvent(FightEventKind.Hit, target, attacker, move, blow.Damage, place));

        if (target.IsBeaten)
        {
            Note(new FightEvent(FightEventKind.Beaten, target, attacker, move, 0, place));
        }

        // With a new stop for each of forty rats, a swing into a crowd would take a second.
        if (!attacker.HasFrozen)
        {
            attacker.HasFrozen = true;
            frozenStepsLeft = Math.Max(frozenStepsLeft, (int)MathF.Round(blow.FreezeSeconds * stepsPerSecond));
        }
    }

    /// <summary>Round areas push away from the attacker, and straight ones to where the attacker aims.</summary>
    private static Vector2 FindPushDirection(Fighter attacker, Fighter target, Blow blow)
    {
        if (blow.Area is BoxArea)
        {
            return new Vector2(attacker.Aim.X < 0f ? -1f : 1f, 0f);
        }

        if (blow.Area is StripArea)
        {
            return attacker.Aim;
        }

        Vector2 way = target.Middle - attacker.Middle;
        float length = AreaCheck.GetLength(way);
        return length > 0f ? way / length : attacker.Aim;
    }
}
