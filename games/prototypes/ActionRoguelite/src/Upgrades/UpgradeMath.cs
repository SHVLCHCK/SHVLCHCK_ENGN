// 261231_code
// 261231_documentation
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Numbers;

namespace Shvlchck.Games.ActionRoguelite.Upgrades;

/// <summary>
/// Turns upgrades into numbers, and the numbers into changed copies of the files. The fight, the signs and the figures all use the same copy, so a
/// longer swing is drawn exactly as far as it hits.
/// </summary>
internal static class UpgradeMath
{
    /// <summary>What she wears counts first.</summary>
    public const int WornGroup = 0;

    /// <summary>The upgrades of the night count on top of what she wears.</summary>
    public const int UpgradeGroup = 1;

    public const string Bee = "bee";
    public const string Spark = "spark";
    public const string Honey = "honey";
    public const string HotEarth = "hot-earth";
    public const string ShakenGround = "shaken-ground";
    public const string Prickles = "prickles";
    public const string Burst = "burst";

    /// <summary>Works out all numbers, with the reasons for each.</summary>
    /// <param name="file">The upgrades.</param>
    /// <param name="upgrades">How often she has each upgrade.</param>
    /// <param name="worn">What the things that she wears do, or null for nothing.</param>
    public static IReadOnlyDictionary<string, NumberResult> CountNumbers(
        UpgradesFile file, IReadOnlyDictionary<string, int> upgrades, IReadOnlyList<NumberSource>? worn = null)
    {
        return NumberCounter.Count(
            file.Numbers,
            [.. worn ?? [], .. upgrades.Select(upgrade => new NumberSource(upgrade.Key, UpgradeGroup, upgrade.Value, file.Upgrades[upgrade.Key].Changes))]);
    }

    /// <summary>Gives the files as they are with some upgrades and worn things. The files that were read stay as they are.</summary>
    /// <param name="files">The files as they were read.</param>
    /// <param name="upgrades">How often she has each upgrade.</param>
    /// <param name="worn">What the things that she wears do, or null for nothing.</param>
    public static FightFiles Apply(FightFiles files, IReadOnlyDictionary<string, int> upgrades, IReadOnlyList<NumberSource>? worn = null)
    {
        IReadOnlyDictionary<string, NumberResult> numbers = CountNumbers(files.Upgrades, upgrades, worn);
        MovesFile moves = ChangeMoves(files, Get);

        return files with
        {
            Moves = moves,
            Heroine = files.Heroine with { Walk = files.Heroine.Walk with { TilesPerSecond = files.Heroine.Walk.TilesPerSecond * Get(HeroineNumbers.Speed) } },
            Fight = files.Fight with
            {
                Heroine = files.Fight.Heroine with { Health = Math.Max(files.Fight.Heroine.Health + GetWhole(HeroineNumbers.MoreHearts), 1) },
                Bricks = ChangeBricks(files.Fight.Bricks, Get(HeroineNumbers.Bricks)),
            },
            Enemies = files.Enemies with
            {
                Moves = moves,
                Things = files.Enemies.Things?.ToDictionary(
                    thing => thing.Key, thing => thing.Value with { FliesWithinTiles = thing.Value.FliesWithinTiles * Get(HeroineNumbers.Pull) }),
            },
            Extras = new HeroineExtras(
                GetWhole(HeroineNumbers.Jars),
                GetWhole(HeroineNumbers.Tea),
                GetWhole(HeroineNumbers.Sparks),
                Get(HeroineNumbers.Fire) > 0f,
                Get(HeroineNumbers.Shake) > 0f,
                GetWhole(HeroineNumbers.ApronBees),
                Get(HeroineNumbers.Prickles) > 0f,
                Get(HeroineNumbers.Burst) > 0f,
                GetWhole(HeroineNumbers.CakeHearts),
                Get(HeroineNumbers.SeesWalls) > 0f),
        };

        float Get(string name)
        {
            return numbers[name].Value;
        }

        int GetWhole(string name)
        {
            return (int)MathF.Round(Get(name));
        }
    }

    private static BrickSettings ChangeBricks(BrickSettings bricks, float share)
    {
        return bricks with
        {
            EnemyChances = bricks.EnemyChances.ToDictionary(chance => chance.Key, chance => MathF.Min(chance.Value * share, 1f)),
            WallChance = MathF.Min(bricks.WallChance * share, 1f),
            DigChance = MathF.Min(bricks.DigChance * share, 1f),
        };
    }

    private static MovesFile ChangeMoves(FightFiles files, Func<string, float> get)
    {
        Dictionary<string, IReadOnlyList<MovePart>> moves = files.Moves.Moves.ToDictionary(move => move.Key, move => move.Value);
        Dictionary<string, CloudSettings> clouds = files.Moves.Clouds!.ToDictionary(cloud => cloud.Key, cloud => cloud.Value);

        foreach (string swing in files.Heroine.Tools.Select(tool => tool.Swing).Distinct())
        {
            Change(swing, part => ChangeSwing(part, get));
        }

        foreach (string jar in files.Heroine.Jars.Select(jar => jar.Move).Distinct())
        {
            Change(jar, part => ChangeJar(part, get));
        }

        Change(RoomVisit.Roll, part => part is DashPart dash ? dash with { Tiles = dash.Tiles * get(HeroineNumbers.Roll) } : part);
        Change(RoomVisit.Dig, part => part with { Seconds = part.Seconds * get(HeroineNumbers.DigTime) });
        Change(
            files.Fight.Holes.Begins,
            part => part is RestPart { IsOpen: true } rest ? rest with { Seconds = rest.Seconds * get(HeroineNumbers.HoleTime) } : part);

        clouds[Honey] = clouds[Honey] with { Seconds = clouds[Honey].Seconds * get(HeroineNumbers.HoneyTime) };
        clouds[HotEarth] = clouds[HotEarth] with { Seconds = get(HeroineNumbers.Fire) };
        clouds[ShakenGround] = clouds[ShakenGround] with { Tiles = get(HeroineNumbers.Shake) };
        clouds[Prickles] = clouds[Prickles] with { Tiles = get(HeroineNumbers.Prickles) };
        clouds[Burst] = clouds[Burst] with { Tiles = get(HeroineNumbers.Burst) };
        return files.Moves with { Moves = moves, Clouds = clouds };

        void Change(string name, Func<MovePart, MovePart> change)
        {
            moves[name] = [.. moves[name].Select(change)];
        }
    }

    private static MovePart ChangeSwing(MovePart part, Func<string, float> get)
    {
        const float FullCircle = 360f;
        MovePart changed = part with { Seconds = part.Seconds * get(HeroineNumbers.SwingTime) };

        if (changed is not StrikePart strike)
        {
            return changed;
        }

        return strike with
        {
            Damage = strike.Damage + (int)MathF.Round(get(HeroineNumbers.Damage)),
            Push = strike.Push is FightPush push ? push with { Tiles = push.Tiles * get(HeroineNumbers.Push) } : null,
            Area = strike.Area is SliceArea slice
                ? slice with
                {
                    Tiles = slice.Tiles * get(HeroineNumbers.Reach),
                    Degrees = MathF.Min(slice.Degrees * get(HeroineNumbers.Width), FullCircle),
                }
                : strike.Area,
        };
    }

    private static MovePart ChangeJar(MovePart part, Func<string, float> get)
    {
        return part switch
        {
            ShootPart { Shot: Bee } bees => bees with { Count = (int)MathF.Round(get(HeroineNumbers.JarBees)) },
            StrikePart { Area: CircleArea circle } strike => strike with { Area = circle with { Tiles = circle.Tiles * get(HeroineNumbers.Thunder) } },
            _ => part,
        };
    }
}
