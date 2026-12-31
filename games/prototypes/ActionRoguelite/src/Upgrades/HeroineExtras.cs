// 261231_code
// 261231_documentation
namespace Shvlchck.Games.ActionRoguelite.Upgrades;

/// <summary>What upgrades and worn things do beyond the moves, so that code has to do it. A 0 means that she does not have it.</summary>
/// <param name="Jars">How many jars she has in each room.</param>
/// <param name="HeartsAfterFight">How many hearts come back after a won fight.</param>
/// <param name="SparkJumps">How often a spark jumps after a swing that hit.</param>
/// <param name="LeavesFire">Whether a roll leaves fire behind.</param>
/// <param name="ShakesGround">Whether some swings shake the ground.</param>
/// <param name="ApronBees">How many bees fly out of her apron at once.</param>
/// <param name="HasPrickles">Whether everybody near is thrown back when she is hurt.</param>
/// <param name="LetsThemBurst">Whether whoever she beats bursts and hurts the others.</param>
/// <param name="CakeHearts">How many hearts a honey cake gives.</param>
/// <param name="SeesWalls">Whether soft walls glow.</param>
internal readonly record struct HeroineExtras(
    int Jars,
    int HeartsAfterFight,
    int SparkJumps,
    bool LeavesFire,
    bool ShakesGround,
    int ApronBees,
    bool HasPrickles,
    bool LetsThemBurst,
    int CakeHearts,
    bool SeesWalls);
