// 261231_code
// 261231_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies;

/// <summary>
/// Any number of enemies. They go around walls, and make room for each other. What else they do is in their file: some always follow, and
/// others notice somebody, wait for their turn, attack, and give up.
/// </summary>
/// <remarks>
/// Call <see cref="Step"/> once in each step of the fight, between <see cref="Fight.BeginStep"/> and <see cref="Fight.EndStep"/>. It moves
/// all of them, also those who are pushed.<br/>
/// The same seed and the same steps have the same result on every computer. No step makes garbage once the lists are long enough.
/// </remarks>
public sealed class EnemyGroup
{
    /// <summary>How often each of them looks for its way. To look in every step would cost much and change little.</summary>
    private const float SecondsBetweenLooks = 0.1f;

    private readonly Fight fight;
    private readonly EnemiesFile file;
    private readonly TileMap? map;
    private readonly RandomNumbers random;
    private readonly int stepsPerSecond;
    private readonly int stepsBetweenLooks;
    private readonly CrowdRoom room;
    private readonly List<Enemy> enemies = [];
    private readonly Dictionary<string, Stack<Enemy>> unused = [];

    /// <summary>One for each size of box, because a wide enemy does not fit through every gap.</summary>
    private readonly Dictionary<BoxSize, WayFinder> wayFinders = [];
    private readonly EnemyMinds minds;
    private readonly WaysHome waysHome;
    private readonly MakingRoom makesRoom;

    /// <summary>What moves everybody in a view from the side, or null in one from above.</summary>
    private readonly SideGroup? side;

    /// <summary>Whether any kind has a mind. A crowd without minds shall not pay for them.</summary>
    private readonly bool hasMinds;

    /// <summary>Whether any move calls others.</summary>
    private readonly bool hasCalls;
    private readonly DroppedThings things;

    /// <summary>What comes into the fight in this step, because somebody was beaten who becomes others.</summary>
    private readonly List<(EnemySplit Split, Vector2 Feet, int Wave)> splits = [];
    private int stepCount;

    /// <summary>How much ground the crowd needs, as the square of the radius of a circle.</summary>
    private float squareOfCrowd;
    private float roomOfGoal;

    /// <summary>The middle of all who see the goal, in tiles.</summary>
    private Vector2 middleOfCrowd;

    /// <summary>How far from the goal the last one would be, if they stood on all sides of it, in tiles.</summary>
    private float tilesOfFullCircle;

    /// <summary>Creates a group without anybody.</summary>
    /// <param name="fight">The fight that they take part in.</param>
    /// <param name="file">The kinds of enemies.</param>
    /// <param name="map">
    /// The map with the walls. Seen from above, it must be closed on all sides, so set <see cref="TileMap.IsSolidAboveAndBelow"/> first. Null for
    /// open ground, where everybody goes straight. A view from the side always needs a map.
    /// </param>
    /// <param name="random">The random numbers of the game.</param>
    /// <param name="stepsPerSecond">How many steps make one second, which is <c>stepsPerSecond</c> in <c>game.json</c>.</param>
    /// <exception cref="ArgumentException">Thrown when the fight is seen from the side and the file is for a view from above, or the other way around.</exception>
    public EnemyGroup(Fight fight, EnemiesFile file, TileMap? map, RandomNumbers random, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(fight);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);

        ThrowIfViewsDiffer(fight, file, map);

        this.fight = fight;
        this.file = file;
        makesRoom = file.MakesRoom ?? new MakingRoom { TilesApart = 0f, TilesPerSecond = 0f };
        this.map = map;
        this.random = random;
        this.stepsPerSecond = stepsPerSecond;
        stepsBetweenLooks = Math.Max((int)MathF.Round(SecondsBetweenLooks * stepsPerSecond), 1);
        room = new CrowdRoom(fight, makesRoom);
        hasMinds = file.Enemies.Values.Any(Enemy.NeedsMind);
        waysHome = new WaysHome(map, wayFinders, stepsPerSecond);
        minds = new EnemyMinds(map, waysHome, random, stepsPerSecond, file.MostAttackersAtOnce);
        side = fight.IsSeenFromTheSide ? new SideGroup(fight, minds, stepsPerSecond) : null;
        hasCalls = file.Moves?.Moves.Values.Any(parts => parts.Any(part => part is CallPart)) == true;
        things = new DroppedThings(fight, map, stepsPerSecond);
    }

    /// <summary>Gets everybody in the group, also those who were beaten and can still be seen. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<Enemy> All => CollectionsMarshal.AsSpan(enemies);

    /// <summary>Gets all things that lie on the ground or fly to the hero. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<DroppedThing> Things => CollectionsMarshal.AsSpan(things.All);

    /// <summary>Gets the things that the hero got in the last step, so that the game does what they are for. Do not keep it beyond this step.</summary>
    public ReadOnlySpan<DroppedThing> PickedUp => CollectionsMarshal.AsSpan(things.PickedUp);

    /// <summary>
    /// Gets or sets how fast everybody is, for a game that can be easy or hard. With 1.25, warnings, dashes and pauses take 1.25 times less
    /// long. No warning gets shorter than 0.4 seconds. The tempo of the stage of a boss is multiplied by it.
    /// </summary>
    public float Tempo
    {
        get => minds.Tempo;

        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(value));
            minds.Tempo = value;

            foreach (Enemy enemy in enemies)
            {
                enemy.Fighter.SetTempo(value * enemy.Settings.GetTempo(enemy.Fighter.Stage));
            }
        }
    }

    /// <summary>Gets whether anybody is after the hero, such as for the music of a fight.</summary>
    public bool IsAnyoneFollowing
    {
        get
        {
            foreach (Enemy enemy in enemies)
            {
                if (enemy.Activity == EnemyActivity.Following && !enemy.Fighter.IsBeaten && !enemy.Fighter.IsGone)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Gets the boss who is after the hero, such as for the bar with its stages, or null.</summary>
    /// <remarks>A boss is somebody with several stages. One who is beaten counts only when no other one is there.</remarks>
    public Enemy? FollowingBoss
    {
        get
        {
            Enemy? beaten = null;

            foreach (Enemy enemy in enemies)
            {
                if (enemy.Fighter.StageCount <= 1 || enemy.Activity != EnemyActivity.Following)
                {
                    continue;
                }

                if (!enemy.Fighter.IsBeaten)
                {
                    return enemy;
                }

                beaten ??= enemy;
            }

            return beaten;
        }
    }

    /// <summary>Brings an enemy. Where it comes in is its home.</summary>
    /// <param name="name">The kind of enemy, which is its name in the file.</param>
    /// <param name="feet">The middle of the lower side of its box, in tiles. There must be room.</param>
    /// <returns>The enemy.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such enemy, or the place is in a wall.</exception>
    public Enemy Add(string name, Vector2 feet)
    {
        NumberCheck.ThrowIfNotFinite(feet, nameof(feet));

        return TryAdd(name, feet, out string? obstacle)
            ?? throw new ArgumentException($"There is no room for '{name}' at {feet}, {obstacle}.", nameof(feet));
    }

    /// <summary>
    /// Puts an enemy somewhere else at once, for something that only the game knows: one that digs itself in and comes up elsewhere, or a wall
    /// that moves and pushes everybody along. What the enemy does goes on.
    /// </summary>
    /// <param name="enemy">An enemy of this group that is still in the fight.</param>
    /// <param name="feet">The middle of the lower side of its box, in tiles.</param>
    /// <returns>False when there is no room, such as in a wall. The enemy then stays where it is.</returns>
    /// <exception cref="ArgumentException">Thrown when the enemy is not in the group, because it is gone or belongs to another one.</exception>
    public bool TryMoveTo(Enemy enemy, Vector2 feet)
    {
        ArgumentNullException.ThrowIfNull(enemy);
        NumberCheck.ThrowIfNotFinite(feet, nameof(feet));

        if (!enemies.Contains(enemy))
        {
            throw new ArgumentException($"This '{enemy.Name}' is not in the group. Do not keep an enemy after its fighter is gone.", nameof(enemy));
        }

        Vector2 before = enemy.Fighter.Feet;
        PutAt(enemy, feet);

        if (FindObstacle(enemy) is not null)
        {
            PutAt(enemy, before);
            return false;
        }

        enemy.Fighter.MoveTo(enemy.Walker?.Feet ?? feet);

        // Its next step to the hero was chosen for the place where it was.
        enemy.NextFeet = null;
        return true;
    }

    /// <summary>
    /// Drops a thing somewhere, such as for a jar that breaks. Beaten enemies with <see cref="EnemySettings.Leaves"/> do it by themselves.
    /// </summary>
    /// <param name="thing">Its name, which is one of the <see cref="EnemiesFile.Things"/>.</param>
    /// <param name="place">Its middle, in tiles.</param>
    /// <returns>The thing.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such thing.</exception>
    public DroppedThing Drop(string thing, Vector2 place)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        return things.Drop(thing, file.GetThing(thing), place);
    }

    /// <summary>
    /// Adds all enemies and things to the state of the game, for a run without a window. Call it from <c>ReportState</c> of the game, with a
    /// group of its own such as <c>state.AddGroup("enemies")</c>. Where everybody is and what they do is in the report of the fight.
    /// </summary>
    /// <param name="state">The group that gets them.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        EnemyReport.Write(this, state);
    }

    /// <summary>Brings an enemy if there is room.</summary>
    /// <param name="name">The kind of enemy.</param>
    /// <param name="feet">Where.</param>
    /// <param name="obstacle">Gets why there is no room, or null.</param>
    /// <returns>The enemy, or null when there is no room.</returns>
    internal Enemy? TryAdd(string name, Vector2 feet, out string? obstacle)
    {
        EnemySettings settings = file.GetEnemy(name);
        Enemy enemy = unused.TryGetValue(name, out Stack<Enemy>? left) && left.Count > 0 ? left.Pop() : Create(name, settings, feet);
        PutAt(enemy, feet);
        obstacle = FindObstacle(enemy);

        if (obstacle is not null)
        {
            GetUnused(name).Push(enemy);
            return null;
        }

        Vector2 body = new(settings.Box.TilesWide, settings.Box.TilesHigh);
        enemy.Fighter = fight.Add(FightSide.Enemies, enemy.FighterSettings, file.Moves, body, feet, name);
        enemy.FighterNumber = enemy.Fighter.Number;
        enemy.Velocity = Vector2.Zero;
        enemy.Drive = Vector2.Zero;
        enemy.NextFeet = null;
        enemy.SeesGoal = false;
        enemy.Wave = 0;
        enemy.IsSent = false;
        enemy.StepsWithoutWay = 0;
        enemy.Fighter.SetTempo(Tempo * settings.GetTempo(0));

        if (settings.Goes is EnemyWalk walk)
        {
            float varies = walk.Varies ?? 0f;
            enemy.TilesPerSecond = walk.TilesPerSecond * random.NextFloat(1f - varies, 1f + varies);
        }

        if (enemy.Side is not null)
        {
            enemy.Fighter.TurnTo(new Vector2(-1f, 0f));
        }

        minds.Begin(enemy);
        enemies.Add(enemy);
        return enemy;
    }

    /// <summary>Moves everybody for one step.</summary>
    /// <param name="goal">Whom they follow.</param>
    public void Step(Fighter goal)
    {
        ArgumentNullException.ThrowIfNull(goal);
        ForgetThoseGone();
        BringNewOnes();
        things.Step(goal);
        stepCount++;

        if (side is not null)
        {
            minds.CountAttackers(All);
            side.Step(All, goal);
            return;
        }

        foreach (WayFinder wayFinder in wayFinders.Values)
        {
            wayFinder.SetGoal(goal.Middle);
        }

        waysHome.BeginStep();

        if (hasMinds)
        {
            minds.CountAttackers(All);
        }

        // First everybody, because those who move look at who goes first.
        foreach (Enemy enemy in enemies)
        {
            if (enemy.HasMind)
            {
                minds.LookAround(enemy, goal);
            }

            if (enemy.Activity == EnemyActivity.Following)
            {
                ChooseWay(enemy, goal);
            }
            else
            {
                LetOthersGoFirst(enemy);
            }
        }

        MeasureCrowd(goal);

        foreach (Enemy enemy in enemies)
        {
            Fighter fighter = enemy.Fighter;

            if (fighter.IsCarried)
            {
                enemy.Drive = Vector2.Zero;
                Move(enemy, fighter.Velocity);
            }
            else if (fighter.IsBeaten || fighter.IsDazed)
            {
                enemy.Drive = Vector2.Zero;
                Move(enemy, Vector2.Zero);
            }
            else if (enemy.HasMind)
            {
                FollowMind(enemy, goal);
            }
            else
            {
                Follow(enemy, goal);
            }
        }
    }

    /// <summary>Finds all ways again. Call it after <see cref="TileMap.SetShape"/> opened or closed one, such as with a door.</summary>
    public void UpdateAfterMapChange()
    {
        foreach (WayFinder wayFinder in wayFinders.Values)
        {
            wayFinder.UpdateAfterMapChange();
        }

        foreach (Enemy enemy in enemies)
        {
            enemy.WayHome?.UpdateAfterMapChange();
        }
    }

    /// <summary>Sends an enemy after the hero, and notes in which wave it came.</summary>
    internal static void Send(Enemy enemy, int wave)
    {
        enemy.Wave = wave;
        EnemyMinds.Send(enemy);
    }

    /// <summary>
    /// Says whether a kind of enemy gets from a place to the hero. Seen from the side nobody finds ways, so it only says that there is a map.
    /// </summary>
    internal bool IsWayFree(EnemySettings settings, Vector2 feet, Fighter hero)
    {
        if (map is null || side is not null)
        {
            return true;
        }

        // One that is wider than a tile goes straight. At least somebody small must be able to get there.
        bool isSmall = settings.Box.TilesWide <= WayFinder.LargestBox && settings.Box.TilesHigh <= WayFinder.LargestBox;
        BoxSize box = isSmall ? settings.Box : LargestBoxWithWays;

        if (!wayFinders.TryGetValue(box, out WayFinder? ways))
        {
            ways = new WayFinder(map, box);
            wayFinders.Add(box, ways);
        }

        ways.SetGoal(hero.Middle);
        Vector2 middle = feet + new Vector2(0f, settings.Box.TilesHigh / 2f);
        return ways.CountTilesLeft(middle - new Vector2(0f, box.TilesHigh / 2f)) != WayFinder.NoWay;
    }

    internal TileMap? Map => map;

    internal EnemiesFile File => file;

    internal Fight Fight => fight;

    private static BoxSize LargestBoxWithWays { get; } = new() { TilesWide = WayFinder.LargestBox, TilesHigh = WayFinder.LargestBox };

    private static void ThrowIfViewsDiffer(Fight fight, EnemiesFile file, TileMap? map)
    {
        if (SideViewCheck.IsForTheSide(file) is bool isForTheSide && isForTheSide != fight.IsSeenFromTheSide)
        {
            throw new ArgumentException(
                isForTheSide
                    ? "These enemies are for a game that is seen from the side. Create the fight with 'isSeenFromTheSide: true'."
                    : "These enemies go with 'walk', which is for a game that is seen from above, but the fight is seen from the side. Let them go "
                        + "with 'patrol', 'hop', 'fly' or 'stand', or create the fight without 'isSeenFromTheSide'.",
                nameof(file));
        }

        if (fight.IsSeenFromTheSide && map is null)
        {
            throw new ArgumentNullException(nameof(map), "Seen from the side, enemies need a map, because without ground they would fall forever.");
        }
    }

    /// <summary>Those who are after the hero go first. Of the others, the one who is nearer to its home does.</summary>
    private static void LetOthersGoFirst(Enemy enemy)
    {
        const float FartherThanAnybody = 1000000f;
        enemy.SeesGoal = false;
        enemy.Fighter.TilesFromGoal = FartherThanAnybody + Lengths.Get(enemy.Home - enemy.Fighter.Feet);
    }

    private Enemy Create(string name, EnemySettings settings, Vector2 feet)
    {
        if (side is not null)
        {
            return new Enemy(name, settings, file.Moves, walker: null, SideMovement.Create(settings, map!, stepsPerSecond));
        }

        if (map is null)
        {
            return new Enemy(name, settings, file.Moves, walker: null, side: null);
        }

        bool findsWays = settings.Box.TilesWide <= WayFinder.LargestBox && settings.Box.TilesHigh <= WayFinder.LargestBox;

        if (findsWays && !wayFinders.ContainsKey(settings.Box))
        {
            wayFinders.Add(settings.Box, new WayFinder(map, settings.Box));
        }

        // The group decides how fast they go. The walker keeps them out of walls and helps them around corners.
        WalkSettings walk = new()
        {
            Box = settings.Box,
            TilesPerSecond = 1f,
            SlowShare = 1f,
            SecondsToFullSpeed = 0f,
            SecondsToStop = 0f,
            SecondsToTurn = 0f,
            CornerHelp = new CornerHelp { TilesAside = 0.35f, MostLean = 0.3f },
            LeanToTurn = 1f,
        };
        return new Enemy(name, settings, file.Moves, new Walker(map, walk, feet, stepsPerSecond), side: null);
    }

    private void ForgetThoseGone()
    {
        int kept = 0;

        for (int index = 0; index < enemies.Count; index++)
        {
            Enemy enemy = enemies[index];

            if (enemy.Fighter.IsGone || enemy.Fighter.Number != enemy.FighterNumber)
            {
                if (enemy.Fighter.Number == enemy.FighterNumber && enemy.Fighter.IsBeaten)
                {
                    LeaveBehind(enemy);
                }

                waysHome.GiveBack(enemy);
                GetUnused(enemy.Name).Push(enemy);
            }
            else
            {
                enemies[kept++] = enemy;
            }
        }

        enemies.RemoveRange(kept, enemies.Count - kept);
    }

    private Stack<Enemy> GetUnused(string name)
    {
        if (!unused.TryGetValue(name, out Stack<Enemy>? left))
        {
            left = [];
            unused.Add(name, left);
        }

        return left;
    }

    /// <summary>Whoever was beaten leaves something, once it can no longer be seen.</summary>
    private static void PutAt(Enemy enemy, Vector2 feet)
    {
        enemy.Walker?.PlaceAt(feet);
        enemy.Side?.Begin(feet);
    }

    /// <summary>Says why there is no room for an enemy where it is, or gives null when there is.</summary>
    private static string? FindObstacle(Enemy enemy)
    {
        return enemy.Walker?.IsFree == false ? "because a wall is there" : enemy.Side?.FindObstacle();
    }

    private void LeaveBehind(Enemy enemy)
    {
        if (enemy.Settings.Leaves is EnemyLeaves leaves && random.NextBool(leaves.Chance))
        {
            things.Drop(leaves.Thing, file.GetThing(leaves.Thing), enemy.Fighter.Middle);
        }

        if (enemy.Settings.SplitsInto is EnemySplit split)
        {
            splits.Add((split, enemy.Fighter.Feet, enemy.Wave));
        }
    }

    /// <summary>Brings those into whom somebody split, and those whom somebody calls.</summary>
    private void BringNewOnes()
    {
        foreach ((EnemySplit split, Vector2 feet, int wave) in splits)
        {
            const float TilesFromMiddle = 0.3f;

            for (int index = 0; index < split.Count; index++)
            {
                Vector2 place = feet + PlacesAround.Get(index, TilesFromMiddle, side is not null);
                Enemy? enemy = TryAdd(split.Enemy, place, out _) ?? TryAdd(split.Enemy, feet, out _);

                if (enemy is not null)
                {
                    Send(enemy, wave);
                }
            }
        }

        splits.Clear();

        // Those who come now do not call others in the same step.
        int count = hasCalls ? enemies.Count : 0;

        for (int index = 0; index < count; index++)
        {
            if (enemies[index].Fighter is { Part: CallPart call, IsPartNew: true })
            {
                Call(enemies[index], call);
            }
        }
    }

    private void Call(Enemy caller, CallPart call)
    {
        const int PlacesForEach = 4;
        int alive = 0;

        foreach (Enemy enemy in enemies)
        {
            alive += enemy.Name == call.Enemy && !enemy.Fighter.IsBeaten ? 1 : 0;
        }

        int left = Math.Min(call.Count, call.MostAlive - alive);
        Vector2 middle = caller.Fighter.Middle;
        BoxSize box = file.GetEnemy(call.Enemy).Box;
        float besideBody = (MathF.Max(caller.Fighter.Body.X, caller.Fighter.Body.Y) + MathF.Max(box.TilesWide, box.TilesHigh)) / 2f;

        for (int place = 0; left > 0 && place < (call.Count + 1) * PlacesForEach; place++)
        {
            Vector2 feet = caller.Fighter.Feet + PlacesAround.Get(place, besideBody, side is not null);
            bool isInSight = map is null || map.IsLineFree(middle, feet + new Vector2(0f, box.TilesHigh / 2f));

            if (isInSight && TryAdd(call.Enemy, feet, out _) is Enemy enemy)
            {
                Send(enemy, caller.Wave);
                left--;
            }
        }
    }

    /// <summary>Does what the mind of an enemy decides. It makes room like all others, except during an attack.</summary>
    private void FollowMind(Enemy enemy, Fighter goal)
    {
        Fighter fighter = enemy.Fighter;
        MindStep mind = minds.Decide(enemy, goal, FindDirection(enemy));
        CrowdStep step = mind.IsFirm
            ? new CrowdStep(mind.Direction, Vector2.Zero)
            : room.FindStep(enemy, goal, mind.Direction, FindWayAround(enemy, goal, mind.Direction));
        enemy.Drive = Approach(enemy.Drive, step.Drive * (enemy.TilesPerSecond * mind.SpeedShare * fighter.SpeedShare), enemy);
        fighter.TurnTo(mind.Look);
        Move(enemy, enemy.Drive + (enemy.Settings.Goes is EnemyStand ? Vector2.Zero : step.Aside));
    }

    /// <summary>Gives the direction to the next place on the way. Nearer than one step, there is nothing left to go.</summary>
    private Vector2 FindDirection(Enemy enemy)
    {
        Vector2 way = enemy.NextFeet is Vector2 next ? next - enemy.Fighter.Feet : Vector2.Zero;
        float distance = Lengths.Get(way);
        return distance * stepsPerSecond > enemy.TilesPerSecond ? way / distance : Vector2.Zero;
    }

    private void Follow(Enemy enemy, Fighter goal)
    {
        Fighter fighter = enemy.Fighter;
        Vector2 direction = FindDirection(enemy);
        CrowdStep step = room.FindStep(enemy, goal, direction, FindWayAround(enemy, goal, direction));
        enemy.Drive = Approach(enemy.Drive, step.Drive * (enemy.TilesPerSecond * fighter.SpeedShare), enemy);
        fighter.TurnTo(direction);
        Move(enemy, enemy.Drive + (enemy.Settings.Goes is EnemyStand ? Vector2.Zero : step.Aside));
    }

    /// <summary>Looks for the way now and then. Not everybody looks in the same step.</summary>
    private void ChooseWay(Enemy enemy, Fighter goal)
    {
        Fighter fighter = enemy.Fighter;

        if (enemy.Walker is null || !enemy.FindsWays)
        {
            enemy.SeesGoal = true;
        }
        else if (enemy.NextFeet is null || (stepCount + fighter.Number) % stepsBetweenLooks == 0 || HasArrived(enemy))
        {
            WayFinder wayFinder = wayFinders[enemy.Settings.Box];
            enemy.NextFeet = wayFinder.FindNextFeet(fighter.Feet);
            enemy.SeesGoal = enemy.NextFeet == wayFinder.GoalFeet;
            fighter.TilesFromGoal = wayFinder.CountTilesLeft(fighter.Feet);
        }

        if (enemy.SeesGoal)
        {
            enemy.NextFeet = goal.Feet;
            fighter.TilesFromGoal = Lengths.Get(goal.Middle - fighter.Middle);
        }
    }

    /// <summary>Finds out where the crowd is, and how large a circle around the goal it would fill.</summary>
    private void MeasureCrowd(Fighter goal)
    {
        Vector2 sum = Vector2.Zero;
        float ground = 0f;
        int count = 0;

        foreach (Enemy enemy in enemies)
        {
            if (enemy.SeesGoal && !enemy.Fighter.IsBeaten)
            {
                Vector2 body = enemy.Fighter.Body + new Vector2(makesRoom.TilesApart, makesRoom.TilesApart);
                sum += enemy.Fighter.PreviousFeet;
                ground += body.X * body.Y;
                count++;
            }
        }

        middleOfCrowd = count > 0 ? sum / count : Vector2.Zero;

        // The goal takes room in the middle. Without it, a single enemy would walk around it forever.
        roomOfGoal = MathF.Max(goal.Body.X, goal.Body.Y) + (2f * makesRoom.TilesApart);
        squareOfCrowd = ground / MathF.PI;
        tilesOfFullCircle = MathF.Sqrt(squareOfCrowd + (roomOfGoal * roomOfGoal));
    }

    /// <summary>
    /// Finds the way around the goal for somebody who stands farther away than necessary. Each goes to the side of the crowd on which they
    /// are already.
    /// </summary>
    private Vector2 FindWayAround(Enemy enemy, Fighter goal, Vector2 direction)
    {
        Fighter fighter = enemy.Fighter;

        if (!enemy.SeesGoal || direction == Vector2.Zero || fighter.TilesFromGoal <= FindFullCircle(enemy))
        {
            return Vector2.Zero;
        }

        Vector2 toMiddle = middleOfCrowd - goal.PreviousFeet;
        Vector2 own = fighter.PreviousFeet - goal.PreviousFeet;
        bool isLeft = (toMiddle.X * own.Y) - (toMiddle.Y * own.X) > 0f;
        return isLeft ? new Vector2(direction.Y, -direction.X) : new Vector2(-direction.Y, direction.X);
    }

    /// <summary>Those who wait at a distance leave the ground around the hero free, so their circle is larger.</summary>
    private float FindFullCircle(Enemy enemy)
    {
        return enemy.Settings.WaitsAtTiles is float tiles && tiles > roomOfGoal
            ? MathF.Sqrt(squareOfCrowd + (tiles * tiles))
            : tilesOfFullCircle;
    }

    private bool HasArrived(Enemy enemy)
    {
        return enemy.NextFeet is Vector2 next && Lengths.Get(next - enemy.Fighter.Feet) * stepsPerSecond <= enemy.TilesPerSecond;
    }

    private Vector2 Approach(Vector2 current, Vector2 wanted, Enemy enemy)
    {
        float secondsToFullSpeed = enemy.Settings.Goes is EnemyWalk walk ? walk.SecondsToFullSpeed : 0f;
        Vector2 change = wanted - current;
        float length = Lengths.Get(change);

        // Without any time for it, this is infinite.
        float most = enemy.TilesPerSecond / secondsToFullSpeed / stepsPerSecond;
        return length > most ? current + (change * (most / length)) : wanted;
    }

    private void Move(Enemy enemy, Vector2 velocity)
    {
        Fighter fighter = enemy.Fighter;

        if (enemy.Walker is Walker walker)
        {
            walker.Glide(velocity, helpsAroundCorners: !fighter.IsCarried);
            fighter.MoveTo(walker.Feet);
        }
        else
        {
            fighter.MoveTo(fighter.Feet + (velocity / stepsPerSecond));
        }

        enemy.Velocity = (fighter.Feet - fighter.PreviousFeet) * stepsPerSecond;
    }
}
