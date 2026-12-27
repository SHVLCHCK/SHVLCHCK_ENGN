// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.DeepSett.Fighting;

namespace Shvlchck.DeepSett.Tests.Fighting;

/// <summary>What an automatic player knows about the fight against the badger.</summary>
internal enum BadgerPlan
{
    /// <summary>It digs a hole, stands behind it, and leaves before the badger comes free.</summary>
    Digs,

    /// <summary>It never digs, and only stands behind soft ground.</summary>
    OnlyLures,
}

/// <summary>
/// Plays the fight against the giant honey badger. It sees only what a player can see, and answers to it a quarter of a second later.
/// </summary>
/// <param name="run">The run.</param>
/// <param name="plan">What it knows.</param>
internal sealed class BadgerPlayer(AreaRun run, BadgerPlan plan = BadgerPlan.Digs)
{
    /// <summary>A person needs about a quarter of a second to answer to something that they expect.</summary>
    public const int StepsToReact = 15;

    /// <summary>How far behind the trap it stands.</summary>
    private const float TilesBehindTrap = 1.9f;
    private const float SafeTilesFromBurst = 2.8f;
    private const float SafeTilesFromCloud = 2.1f;
    private const float SwingTiles = 1.2f;

    private readonly BadgerSight[] sights = new BadgerSight[StepsToReact];
    private int stepCount;
    private int stepsUntilNextPress;

    private Vector2 Here => run.Hero.Box.Middle;

    /// <summary>Decides what to press in the next step.</summary>
    public HeroInput Choose()
    {
        BadgerSight seen = See();
        stepsUntilNextPress = Math.Max(0, stepsUntilNextPress - 1);

        return seen.State switch
        {
            BadgerState.Waiting => new HeroInput(run.Badger!.Box.Middle - Here),
            BadgerState.Stuck => Hit(seen),
            BadgerState.ChargeWarning => Prepare(seen),
            BadgerState.Charging => StepAside(seen),
            BadgerState.BreakingFree or BadgerState.Bursting or BadgerState.Tunneling or BadgerState.BurstWarning => KeepAway(seen.Middle),
            _ => Prepare(seen),
        };
    }

    /// <summary>Remembers what is on the screen now, and gives what was there a moment ago.</summary>
    private BadgerSight See()
    {
        Badger badger = run.Badger!;
        BadgerSight now = new(badger.State, badger.Box.Middle, badger.Aim);
        int place = stepCount % StepsToReact;
        BadgerSight before = stepCount < StepsToReact ? now : sights[place];
        sights[place] = now;
        stepCount++;
        return before;
    }

    private HeroInput Hit(BadgerSight seen)
    {
        Vector2 way = seen.Middle - Here;
        Vector2 nearest = Vector2.Clamp(Here, seen.Middle - new Vector2(1f, 0.6f), seen.Middle + new Vector2(1f, 0.6f));

        if (Vector2.Distance(nearest, Here) > SwingTiles)
        {
            return Go(way);
        }

        return Press(isFree => new HeroInput(way, IsSwingPressed: isFree), stepsUntilNext: 6);
    }

    /// <summary>Digs a hole if there is none, and stands so that the hole is between it and the badger.</summary>
    private HeroInput Prepare(BadgerSight seen)
    {
        if (FindNearest(run.Area.IsHole) is Vector2 hole)
        {
            return StandBehind(hole, seen);
        }

        // It digs in the nearest soft ground.
        if (FindNearest(run.Area.IsSoftGround) is not Vector2 soft)
        {
            return default;
        }

        if (plan == BadgerPlan.OnlyLures || seen.State == BadgerState.ChargeWarning)
        {
            return StandBehind(soft, seen);
        }

        return Vector2.Distance(soft, Here) > 0.3f ? Go(soft - Here) : Press(isFree => new HeroInput(default, IsUsePressed: isFree), stepsUntilNext: 6);
    }

    private HeroInput StandBehind(Vector2 trap, BadgerSight seen)
    {
        Vector2 place = trap + (Vector2.Normalize(trap - seen.Middle) * TilesBehindTrap);
        BadgerDen den = run.Badger!.Den;
        place = Vector2.Clamp(
            place, new Vector2(den.Column + 0.5f, den.Row + 0.5f), new Vector2(den.Column + den.Columns - 0.5f, den.Row + den.Rows - 0.5f));
        return Vector2.Distance(place, Here) > 0.15f ? Go(place - Here) : default;
    }

    /// <summary>Rolls out of the way of a charge that is coming near, to the side with more room.</summary>
    private HeroInput StepAside(BadgerSight seen)
    {
        Vector2 toHero = Here - run.Badger!.Box.Middle;
        Vector2 aside = new(-seen.Aim.Y, seen.Aim.X);

        if (Vector2.Dot(toHero, seen.Aim) < 0f)
        {
            return default;
        }

        float side = Vector2.Dot(toHero, aside);
        BadgerDen den = run.Badger.Den;
        Vector2 middle = new(den.Column + (den.Columns / 2f), den.Row + (den.Rows / 2f));
        bool goesLeft = MathF.Abs(side) > 0.4f ? side > 0f : Vector2.Dot(middle - Here, aside) > 0f;
        Vector2 way = goesLeft ? aside : -aside;
        return toHero.Length() < 4f ? Press(isFree => new HeroInput(way, IsRollPressed: isFree), stepsUntilNext: 30) : Go(way);
    }

    private HeroInput KeepAway(Vector2 danger)
    {
        Vector2 way = Here - danger;

        if (way.Length() > SafeTilesFromBurst)
        {
            return default;
        }

        // Along a wall it goes around the danger and not into a corner.
        BadgerDen den = run.Badger!.Den;
        Vector2 middle = new(den.Column + (den.Columns / 2f), den.Row + (den.Rows / 2f));
        Vector2 direction = way.Length() < 0.1f ? Vector2.Normalize(middle - danger + new Vector2(0.01f)) : Vector2.Normalize(way);
        Vector2 goal = Here + (direction * 2f);

        if (!den.Contains((int)MathF.Floor(goal.X), (int)MathF.Floor(goal.Y)))
        {
            Vector2 aside = new(-direction.Y, direction.X);
            direction = Vector2.Normalize(direction + (Vector2.Dot(middle - Here, aside) > 0f ? 2f * aside : -2f * aside));
        }

        return Go(direction);
    }

    /// <summary>Goes somewhere, and around the clouds.</summary>
    private HeroInput Go(Vector2 way)
    {
        if (way.LengthSquared() < 0.0001f)
        {
            return default;
        }

        Vector2 direction = Vector2.Normalize(way);

        foreach (StinkCloud cloud in run.Clouds.All)
        {
            Vector2 fromCloud = Here - cloud.Place;

            if (fromCloud.Length() < SafeTilesFromCloud && Vector2.Dot(fromCloud, direction) < 0f)
            {
                Vector2 outward = Vector2.Normalize(fromCloud + new Vector2(0.01f, 0f));
                Vector2 around = new(-outward.Y, outward.X);
                direction = Vector2.Normalize((Vector2.Dot(around, direction) >= 0f ? around : -around) + (0.4f * outward));
            }
        }

        return new HeroInput(direction);
    }

    private HeroInput Press(Func<bool, HeroInput> make, int stepsUntilNext)
    {
        bool isFree = stepsUntilNextPress == 0;
        stepsUntilNextPress = isFree ? stepsUntilNext : stepsUntilNextPress;
        return make(isFree);
    }

    /// <summary>Finds the middle of the nearest tile of a kind that is not in a cloud.</summary>
    private Vector2? FindNearest(Func<int, int, bool> isWanted)
    {
        BadgerDen den = run.Badger!.Den;
        return Enumerable.Range(den.Column, den.Columns)
            .SelectMany(column => Enumerable.Range(den.Row, den.Rows).Select(row => (Column: column, Row: row)))
            .Where(tile => isWanted(tile.Column, tile.Row))
            .Select(tile => new Vector2(tile.Column + 0.5f, tile.Row + 0.5f))
            .Where(place => run.Clouds.All.All(cloud => Vector2.Distance(cloud.Place, place) > SafeTilesFromCloud))
            .OrderBy(place => Vector2.Distance(place, Here))
            .Select(place => (Vector2?)place)
            .FirstOrDefault();
    }

    private readonly record struct BadgerSight(BadgerState State, Vector2 Middle, Vector2 Aim);
}
