// 261230_code
// 261230_documentation
namespace Shvlchck.Battles;

/// <summary>Why a battle is over.</summary>
public enum BattleEnd
{
    /// <summary>It goes on.</summary>
    None,

    /// <summary>No enemy is left, and none comes later. The heroes win.</summary>
    EnemiesAreOut,

    /// <summary>The heroes held out until the last round was over. They win.</summary>
    HeldOut,

    /// <summary>No hero is left, and none comes later. The enemies win.</summary>
    HeroesAreOut,

    /// <summary>Whoever had to be kept safe is out. The enemies win.</summary>
    ProtectedIsOut,

    /// <summary>The last round was over before all enemies were out. The enemies win.</summary>
    RoundsRanOut,
}
