// 270101_code
// 270101_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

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
    private readonly List<Fighter> fighters = [];
    private readonly List<FightEvent> events = [];
    private readonly FightGround ground;
    private readonly FlyingShots shots;
    private readonly LeftClouds clouds;
    private readonly BodyContacts contacts;
    private readonly List<PendingHit> hits = [];
    private readonly List<Weapon> weapons = [];

    /// <summary>The files of moves that were checked already, because looking through one for each rat would make garbage.</summary>
    private readonly List<MovesFile> checkedMoves = [];

    /// <summary>
    /// Those who are gone. Their objects are used again only in the step after, so that the game can still look at them, and not as long as
    /// a shot or a cloud of theirs is there.
    /// </summary>
    private readonly List<Fighter> gone = [];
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
    /// <param name="isSeenFromTheSide">
    /// Whether up is up, as in a game in which somebody jumps. Then pushes go to the side and throw somebody up a little, moves can jump, and
    /// somebody can fall on top of somebody else. In a view from above, up is only another direction.
    /// </param>
    public Fight(int stepsPerSecond, Func<Vector2, Vector2, bool>? isLineFree = null, bool isSeenFromTheSide = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        IsSeenFromTheSide = isSeenFromTheSide;
        this.stepsPerSecond = stepsPerSecond;
        ground = new FightGround(isLineFree);
        clouds = new LeftClouds(this, ground, hits, stepsPerSecond);
        shots = new FlyingShots(this, ground, clouds, hits, stepsPerSecond);
        contacts = new BodyContacts(this, ground, hits, stepsPerSecond);
    }

    /// <summary>Gets whether the fight is seen from the side, where up is up. Otherwise it is seen from above.</summary>
    public bool IsSeenFromTheSide { get; }

    /// <summary>Gets everybody in the fight, in the order in which they came. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<Fighter> Fighters => CollectionsMarshal.AsSpan(fighters);

    /// <summary>Gets all shots that fly, in the order in which they were sent off. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<Shot> Shots => shots.All;

    /// <summary>Gets all clouds, from the oldest to the newest. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<Cloud> Clouds => clouds.All;

    /// <summary>Gets all weapons that fire by themselves, in the order in which they were added. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<Weapon> Weapons => CollectionsMarshal.AsSpan(weapons);

    /// <summary>Gets what happened in the last step, in its order. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<FightEvent> Events => CollectionsMarshal.AsSpan(events);

    /// <summary>Gets whether the fight stands still for a moment, because a hit was heavy.</summary>
    public bool IsFrozen => frozenStepsLeft > 0;

    /// <summary>Gets whether the last <see cref="BeginStep"/> said no. Then nothing has moved since the step before.</summary>
    internal bool StandsStill { get; private set; }

    /// <summary>Brings somebody into the fight, who looks down at first, or to the right in a fight that is seen from the side.</summary>
    /// <param name="side">Whom they fight for.</param>
    /// <param name="settings">What they can take.</param>
    /// <param name="moves">What they can do, or null for nothing.</param>
    /// <param name="body">How wide and high the body is, in tiles. For somebody who walks, take the box of the walker.</param>
    /// <param name="feet">The middle of the lower side of the body, in tiles.</param>
    /// <param name="name">Who it is, for reports, or null.</param>
    /// <param name="health">
    /// How much health is left at the beginning, such as for a hero who comes from another room with fewer hearts. Null is all of it.
    /// </param>
    /// <returns>The fighter.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the body has no size, or the health is below 1 or above what the settings say.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the settings make no sense, the place is not an ordinary one, or something works only in a fight that is seen from the side.
    /// </exception>
    public Fighter Add(
        FightSide side, FighterSettings settings, MovesFile? moves, Vector2 body, Vector2 feet, string? name = null, int? health = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.ThrowIfWrong();
        NumberCheck.ThrowIfNotAboveZero(body.X, nameof(body));
        NumberCheck.ThrowIfNotAboveZero(body.Y, nameof(body));
        NumberCheck.ThrowIfNotFinite(feet, nameof(feet));
        ThrowIfOnlyForTheSide(settings, moves);

        if (health is int left)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(left, 1, nameof(health));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(left, settings.HealthOfStages?[0] ?? settings.Health, nameof(health));
        }

        contacts.NoteSettings(settings);

        Fighter fighter = unused.Count > 0 ? unused.Pop() : new Fighter(stepsPerSecond, IsSeenFromTheSide);
        fighter.Enter(++lastNumber, name, side, settings, moves, body, feet, health);
        fighters.Add(fighter);
        return fighter;
    }

    /// <summary>
    /// Gives somebody other settings and other moves, such as a hero who puts on heavy boots. Whoever it is stays where they are. A move that goes
    /// on ends as it began, and the next one is one of the new ones.
    /// </summary>
    /// <param name="fighter">Who changes.</param>
    /// <param name="settings">
    /// What they can take from now on. With more health than before, the new part is empty, see <see cref="Fighter.Heal"/>. With less, what is
    /// too much is lost.
    /// </param>
    /// <param name="moves">What they can do from now on, or null for nothing. It needs the shots and clouds of the move that goes on.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the settings make no sense, or have stages. A boss with stages goes through its fight with the settings of its beginning.
    /// </exception>
    public void Change(Fighter fighter, FighterSettings settings, MovesFile? moves)
    {
        ArgumentNullException.ThrowIfNull(fighter);
        ArgumentNullException.ThrowIfNull(settings);
        settings.ThrowIfWrong();
        ThrowIfOnlyForTheSide(settings, moves);

        if (fighter.StageCount > 1 || settings.HealthOfStages is not null)
        {
            throw new ArgumentException("Somebody with stages cannot get other settings during the fight.", nameof(settings));
        }

        contacts.NoteSettings(settings);
        fighter.Change(settings, moves);
    }

    /// <summary>
    /// Takes somebody out of the fight who was not beaten, such as one who runs away. Nothing can hit them from now on. The next step says
    /// <see cref="FightEventKind.Gone"/>.
    /// </summary>
    /// <param name="fighter">The fighter.</param>
    /// <exception cref="ArgumentException">Thrown when this fighter is not in the fight.</exception>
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
    /// Gives somebody a weapon that fires by itself, beside whatever they do. One fighter can have several, and also the same one twice. It
    /// goes when its owner does.
    /// </summary>
    /// <param name="owner">Who gets it.</param>
    /// <param name="file">The file with the weapons.</param>
    /// <param name="name">The name of the weapon in the file.</param>
    /// <returns>The weapon.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such weapon, or a weapon cannot do its move.</exception>
    public Weapon AddWeapon(Fighter owner, WeaponsFile file, string name)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(file);
        WeaponSettings settings = file.GetWeapon(name);
        MovesFile moves = file.Moves
            ?? throw new ArgumentException("The weapons have no moves. Read them with WeaponsFile.Load, or set 'Moves'.", nameof(file));

        if (!fighters.Contains(owner))
        {
            throw new ArgumentException("This fighter is not in the fight.", nameof(owner));
        }

        if (WeaponsFile.FindObstacle(moves.GetMove(settings.Move)) is string obstacle)
        {
            throw new ArgumentException($"The move '{settings.Move}' of the weapon '{name}' {obstacle}.", nameof(name));
        }

        ThrowIfOnlyForTheSide(owner.Settings, moves);
        Weapon weapon = new(name, settings, moves, owner, stepsPerSecond);
        weapons.Add(weapon);
        return weapon;
    }

    /// <summary>Takes a weapon away. What it has sent off already flies on.</summary>
    /// <param name="weapon">The weapon.</param>
    /// <exception cref="ArgumentException">Thrown when this weapon is not in the fight.</exception>
    public void RemoveWeapon(Weapon weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);

        if (!weapons.Remove(weapon))
        {
            throw new ArgumentException("This weapon is not in the fight.", nameof(weapon));
        }
    }

    /// <summary>
    /// Sends a shot off from any place, without a move. It is for what the game itself lets happen, such as a spark that jumps from somebody
    /// who was hit to the next one. Call it between <see cref="BeginStep"/> and <see cref="EndStep"/>. Its events have the name of the shot as
    /// their move. Whoever stands where it begins is hit at once, so begin beside them when it should pass them by.
    /// </summary>
    /// <param name="owner">Whose shot it is. It hits only those of another side, unless its settings say otherwise.</param>
    /// <param name="moves">The file with the shot.</param>
    /// <param name="shot">The name of the shot in the file.</param>
    /// <param name="place">Where it begins, in tiles.</param>
    /// <param name="direction">Where it flies. Its length does not matter, but it cannot be 0.</param>
    /// <exception cref="ArgumentException">Thrown when there is no such shot, or the direction is 0.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no step has begun.</exception>
    public void SendShot(Fighter owner, MovesFile moves, string shot, Vector2 place, Vector2 direction)
    {
        ThrowIfNotReadyFor(owner, moves);
        float length = AreaCheck.GetLength(direction);

        if (!(length > 0f))
        {
            throw new ArgumentException("A shot needs a direction, so its two numbers cannot both be 0.", nameof(direction));
        }

        shots.Send(owner, moves, shot, place, direction / length);
    }

    /// <summary>
    /// Leaves a cloud at any place, without a move, such as fire behind somebody who rolls. A cloud that grows in no time and stays for a moment
    /// is a blow around a place. Call it between <see cref="BeginStep"/> and <see cref="EndStep"/>. Its events have the name of the cloud as
    /// their move.
    /// </summary>
    /// <param name="owner">Whose cloud it is. It hurts only those of another side, unless its settings say otherwise.</param>
    /// <param name="moves">The file with the cloud.</param>
    /// <param name="cloud">The name of the cloud in the file.</param>
    /// <param name="place">Its middle, in tiles.</param>
    /// <exception cref="ArgumentException">Thrown when there is no such cloud.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no step has begun.</exception>
    public void LeaveCloud(Fighter owner, MovesFile moves, string cloud, Vector2 place)
    {
        ThrowIfNotReadyFor(owner, moves);
        clouds.Leave(owner, cloud, moves.GetCloud(cloud), cloud, place);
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
        StandsStill = frozenStepsLeft > 0;

        if (StandsStill)
        {
            frozenStepsLeft--;

            foreach (Fighter fighter in fighters)
            {
                fighter.StandStill();
            }

            shots.StandStill();

            return false;
        }

        isInStep = true;
        ReuseThoseGone();
        bool hasLostSomebody = false;

        foreach (Fighter fighter in fighters)
        {
            if (fighter.IsGone || !fighter.BeginStep(this))
            {
                fighter.IsGone = true;
                gone.Add(fighter);
                hasLostSomebody = true;
                Note(new FightEvent(FightEventKind.Gone, fighter, null, null, 0, fighter.Center));
            }
        }

        if (hasLostSomebody)
        {
            fighters.RemoveAll(static fighter => fighter.IsGone);
        }

        BeginStepOfWeapons();
        ground.Fill(fighters);
        return true;
    }

    /// <summary>Ends a step: lets shots fly, and finds out who was hit. Everybody who hits at the same moment counts, also two who hit each other.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no step has begun.</exception>
    public void EndStep()
    {
        if (!isInStep)
        {
            throw new InvalidOperationException("No step has begun. Call BeginStep first, and EndStep only when it says yes.");
        }

        isInStep = false;
        ground.FillWhenAsked(fighters);
        hits.Clear();

        foreach (Fighter attacker in fighters)
        {
            if (!attacker.IsGone && attacker.Part is MovePart part)
            {
                Attack(attacker.Attack, part, attacker.IsPartNew);

                if (part is DashPart dash)
                {
                    attacker.NoteWall(dash);
                }
            }
        }

        foreach (Weapon weapon in weapons)
        {
            if (!weapon.Owner.IsGone && weapon.Part is MovePart part)
            {
                Attack(weapon.Attack, part, weapon.IsPartNew);
            }
        }

        SweepShotsAway();
        contacts.Step(fighters);
        shots.Step();
        clouds.Step();

        foreach (PendingHit hit in hits)
        {
            Hit(hit);
        }
    }

    /// <summary>
    /// Finds everything that a fighter who warns will hit, with the same numbers that decide who is hit, so that a warning on the ground
    /// always shows exactly that. It ends at walls. A shot that follows somebody is shown as if it flew straight.
    /// </summary>
    /// <param name="fighter">The fighter.</param>
    /// <param name="areas">Gets the areas. It is emptied first, and stays empty when the fighter does not warn.</param>
    public void FindWarnedAreas(Fighter fighter, List<HitArea> areas)
    {
        ArgumentNullException.ThrowIfNull(fighter);
        ArgumentNullException.ThrowIfNull(areas);
        areas.Clear();

        if (fighter.Part is WarnPart)
        {
            HitAreaFinder.AddWarned(fighter.Attack, fighter.Parts!, fighter.PartIndex, ground, areas);
        }

        foreach (Weapon weapon in weapons)
        {
            if (weapon.Owner == fighter && weapon.Part is WarnPart)
            {
                HitAreaFinder.AddWarned(weapon.Attack, weapon.Parts, weapon.PartIndex, ground, areas);
            }
        }
    }

    /// <summary>Gives the area that a fighter hits right now, or null when the fighter hits nobody.</summary>
    /// <param name="fighter">The fighter.</param>
    /// <returns>The area of a strike, or the body during a dash that hurts.</returns>
    public static HitArea? FindHitArea(Fighter fighter)
    {
        ArgumentNullException.ThrowIfNull(fighter);
        return fighter.Part?.Blow is Blow blow ? HitAreaFinder.FindCurrent(fighter, fighter.Aim, blow) : null;
    }

    /// <summary>Gives the area that a weapon hits right now, or null when it hits nobody. Its shots are in <see cref="Shots"/>.</summary>
    /// <param name="weapon">The weapon.</param>
    /// <returns>The area of a strike.</returns>
    public static HitArea? FindHitArea(Weapon weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        return weapon.Part?.Blow is Blow blow ? HitAreaFinder.FindCurrent(weapon.Owner, weapon.Aim, blow) : null;
    }

    /// <summary>
    /// Adds all fighters, shots, clouds and weapons to the state of the game, for a run without a window. Call it from <c>ReportState</c> of the game,
    /// with a group of its own such as <c>state.AddGroup("fight")</c>.
    /// </summary>
    /// <param name="state">The group that gets them.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        FightReport.Write(this, state);
    }

    /// <summary>
    /// Finds everybody within a circle, quickly also in a large crowd. While a step goes on, it looks at where everybody was at its
    /// beginning, so that it does not matter who moves first. Whoever is beaten is not found.
    /// </summary>
    /// <param name="center">The middle of the circle, in tiles.</param>
    /// <param name="tiles">How far it reaches. Whoever is touched by it is found.</param>
    /// <param name="found">Gets everybody who is found. It is emptied first, so that the same list can be used in each step.</param>
    /// <param name="side">Only those on this side, or null for all.</param>
    public void FindWithin(Vector2 center, float tiles, List<Fighter> found, FightSide? side = null)
    {
        ArgumentNullException.ThrowIfNull(found);
        NumberCheck.ThrowIfNotFinite(center, nameof(center));
        NumberCheck.ThrowIfBelowZero(tiles, nameof(tiles));
        found.Clear();
        ground.Collect(new Rectangle(center, center).Grow(tiles), found);
        int kept = 0;

        for (int index = 0; index < found.Count; index++)
        {
            Fighter fighter = found[index];
            Vector2 feet = isInStep ? fighter.PreviousFeet : fighter.Feet;
            Vector2 way = Rectangle.OfBody(feet, fighter.Body).FindNearest(center) - center;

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

    /// <summary>Finds the nearest one of another side who can be seen and is no thing.</summary>
    /// <param name="fighter">Who looks.</param>
    /// <param name="tiles">How far.</param>
    internal Fighter? FindNearestOpponent(Fighter fighter, float tiles)
    {
        Fighter? nearest = null;
        float least = tiles;

        foreach (Fighter other in fighters)
        {
            bool isOpponent = other.Side != fighter.Side && other.Side != FightSide.Things;

            if (isOpponent && !other.IsBeaten && !other.IsGone && !other.IsHidden)
            {
                float distance = AreaCheck.GetLength(other.Center - fighter.Center);
                (nearest, least) = distance < least ? (other, distance) : (nearest, least);
            }
        }

        return nearest;
    }

    private void ThrowIfNotReadyFor(Fighter owner, MovesFile moves)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(moves);

        if (!isInStep)
        {
            throw new InvalidOperationException("No step has begun. Send shots and leave clouds between BeginStep and EndStep.");
        }

        if (owner.IsGone || !fighters.Contains(owner))
        {
            throw new ArgumentException("This fighter is not in the fight.", nameof(owner));
        }
    }

    private void BeginStepOfWeapons()
    {
        for (int index = weapons.Count - 1; index >= 0; index--)
        {
            if (weapons[index].Owner.IsGone || weapons[index].Owner.Number != weapons[index].OwnerNumber)
            {
                weapons.RemoveAt(index);
            }
        }

        foreach (Weapon weapon in weapons)
        {
            weapon.BeginStep(this);
        }
    }

    private void ThrowIfOnlyForTheSide(FighterSettings settings, MovesFile? moves)
    {
        if (IsSeenFromTheSide)
        {
            return;
        }

        if (settings.NeedsSideView)
        {
            throw new ArgumentException(DescribeSideView("'canBeJumpedOn' or 'jumpsOn'"), nameof(settings));
        }

        if (moves is null || checkedMoves.Contains(moves))
        {
            return;
        }

        if (moves.FindWhatNeedsSideView() is string part)
        {
            throw new ArgumentException(DescribeSideView(part), nameof(moves));
        }

        checkedMoves.Add(moves);
    }

    private static string DescribeSideView(string what)
    {
        return $"This fighter has {what}, which only works in a fight that is seen from the side. Create the fight with "
            + "'isSeenFromTheSide: true', or remove it from the file.";
    }

    private void ReuseThoseGone()
    {
        for (int index = gone.Count - 1; index >= 0; index--)
        {
            if (gone[index].ThingCount == 0)
            {
                unused.Push(gone[index]);
                gone.RemoveAt(index);
            }
        }
    }

    private void Attack(in Attack attack, MovePart part, bool isPartNew)
    {
        if (part.Blow is Blow blow)
        {
            FindHits(attack, blow);
        }

        if (part is ShootPart shoot && isPartNew)
        {
            shots.Fire(attack, shoot);
        }
        else if (part is LeavePart leave && isPartNew)
        {
            clouds.Leave(attack.Attacker, leave.Cloud, attack.Moves.GetCloud(leave.Cloud), attack.Move, attack.Attacker.Center);
        }
    }

    private void SweepShotsAway()
    {
        if (shots.All.IsEmpty)
        {
            return;
        }

        foreach (Fighter striker in fighters)
        {
            if (!striker.IsGone && striker.Part is StrikePart strike)
            {
                shots.SweepWith(striker, striker.Aim, strike.Area);
            }
        }

        foreach (Weapon weapon in weapons)
        {
            if (!weapon.Owner.IsGone && weapon.Part is StrikePart strike)
            {
                shots.SweepWith(weapon.Owner, weapon.Aim, strike.Area);
            }
        }
    }

    private void FindHits(in Attack attack, Blow blow)
    {
        Fighter attacker = attack.Attacker;
        Rectangle body = attacker.Rectangle;

        foreach (Fighter target in ground.FindNear(AreaCheck.FindBounds(blow.Area, blow.TilesAroundBody, body, attack.Aim)))
        {
            bool canHit = target != attacker && (target.Side != attacker.Side || blow.HitsOwnSide);

            if (canHit && AreaCheck.Reaches(blow.Area, blow.TilesAroundBody, body, attack.Aim, target.Rectangle)
                && ground.CanReach(attacker.Center, target))
            {
                NoteReached(attack, target, blow);
            }
        }
    }

    /// <summary>
    /// Whoever is safe or closed can still be hit later by the same attack, but the game hears only once that it was avoided or bounced off.
    /// </summary>
    private void NoteReached(in Attack attack, Fighter target, Blow blow)
    {
        Fighter attacker = attack.Attacker;

        // Numbers above 0 are for hits, and the same ones below 0 for attacks that did not count.
        if (target.CanBeHit)
        {
            if (attack.Marks.NoteReached(target.Number))
            {
                Vector2 direction = FindPushDirection(attack, target, blow);
                hits.Add(new PendingHit(attacker, target, blow, attack.Move, Thing: null, attacker.Center, direction, attack.Marks));
            }
        }
        else if (!attack.Marks.HasReached(target.Number) && attack.Marks.NoteReached(-target.Number))
        {
            FightEventKind kind = target.IsClosed ? FightEventKind.Blocked : FightEventKind.Avoided;
            Note(new FightEvent(kind, target, attacker, attack.Move, 0, target.Rectangle.FindNearest(attacker.Center)));
        }
    }

    private void Hit(in PendingHit hit)
    {
        (Fighter attacker, Fighter target, Blow blow, string? move, string? thing, _, Vector2 direction, AttackMarks? marks) = hit;

        // Another hit of the same step can have beaten them, or have made them safe.
        if (target.IsBeaten || target.IsSafeAfterHit)
        {
            return;
        }

        Vector2 place = hit.Place;
        int stage = target.Stage;
        target.TakeHit(blow, direction);
        Note(new FightEvent(FightEventKind.Hit, target, attacker, move, blow.Damage, place, thing));

        if (target.IsBeaten)
        {
            Note(new FightEvent(FightEventKind.Beaten, target, attacker, move, 0, place, thing));
        }
        else if (target.Stage != stage)
        {
            Note(new FightEvent(FightEventKind.StageBegan, target, attacker, move, 0, target.Center, thing));
        }

        // With a new stop for each of forty rats, a swing into a crowd would take a second.
        if (blow.FreezeSeconds > 0f && marks is { HasFrozen: false })
        {
            marks.HasFrozen = true;
            frozenStepsLeft = Math.Max(frozenStepsLeft, (int)MathF.Round(blow.FreezeSeconds * stepsPerSecond));
        }
    }

    /// <summary>Round areas push away from the attacker, and straight ones to where the attacker aims.</summary>
    private static Vector2 FindPushDirection(in Attack attack, Fighter target, Blow blow)
    {
        if (blow.Area is BoxArea)
        {
            return new Vector2(attack.Aim.X < 0f ? -1f : 1f, 0f);
        }

        if (blow.Area is StripArea)
        {
            return attack.Aim;
        }

        return FightGround.FindDirection(attack.Attacker.Center, target.Center, otherwise: attack.Aim);
    }
}
