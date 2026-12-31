// 261231_code
// 261231_documentation
namespace Shvlchck.Games.ActionRoguelite.Upgrades;

/// <summary>The names of the numbers that upgrades and worn things can change. A share is 1 while nothing changes it.</summary>
internal static class HeroineNumbers
{
    /// <summary>How far swings reach, as a share.</summary>
    public const string Reach = "reach";

    /// <summary>How wide swings are, as a share.</summary>
    public const string Width = "width";

    /// <summary>How much more damage each strike of a swing does.</summary>
    public const string Damage = "damage";

    /// <summary>How long swings take, as a share.</summary>
    public const string SwingTime = "swing-time";

    /// <summary>How far swings throw enemies back, as a share.</summary>
    public const string Push = "push";

    /// <summary>How fast she runs, as a share.</summary>
    public const string Speed = "speed";

    /// <summary>How far a roll goes, as a share.</summary>
    public const string Roll = "roll";

    /// <summary>How many hearts more she has.</summary>
    public const string MoreHearts = "more-hearts";

    /// <summary>How many hearts come back after a won fight.</summary>
    public const string Tea = "tea";

    /// <summary>From how far away things fly to her, as a share.</summary>
    public const string Pull = "pull";

    /// <summary>How often a spark jumps after a swing that hit.</summary>
    public const string Sparks = "sparks";

    /// <summary>How long the fire of a roll burns, in seconds.</summary>
    public const string Fire = "fire";

    /// <summary>How far the shaken ground reaches, in tiles.</summary>
    public const string Shake = "shake";

    /// <summary>How many bees fly out of her apron at once.</summary>
    public const string ApronBees = "apron-bees";

    /// <summary>How far the prickles reach when she is hurt, in tiles.</summary>
    public const string Prickles = "prickles";

    /// <summary>How long holes hold somebody, as a share.</summary>
    public const string HoleTime = "hole-time";

    /// <summary>How many jars she has in each room.</summary>
    public const string Jars = "jars";

    /// <summary>How many bees are in one jar.</summary>
    public const string JarBees = "jar-bees";

    /// <summary>How long honey stays, as a share.</summary>
    public const string HoneyTime = "honey-time";

    /// <summary>How far thunder reaches, as a share.</summary>
    public const string Thunder = "thunder";

    /// <summary>How long it takes to dig a hole, as a share.</summary>
    public const string DigTime = "dig-time";

    /// <summary>How often bricks lie around, as a share.</summary>
    public const string Bricks = "bricks";

    /// <summary>How far those burst whom she beats, in tiles.</summary>
    public const string Burst = "burst";

    /// <summary>How many hearts a honey cake gives.</summary>
    public const string CakeHearts = "cake-hearts";

    /// <summary>Whether soft walls glow.</summary>
    public const string SeesWalls = "sees-walls";

    /// <summary>Gets all of them.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Reach, Width, Damage, SwingTime, Push, Speed, Roll, MoreHearts, Tea, Pull, Sparks, Fire, Shake, ApronBees, Prickles, HoleTime, Jars, JarBees,
        HoneyTime, Thunder, DigTime, Bricks, Burst, CakeHearts, SeesWalls,
    ];
}
