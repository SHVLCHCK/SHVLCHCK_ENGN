// 261231_code
// 261231_documentation
namespace Shvlchck.Games.ActionRoguelite.Upgrades;

/// <summary>What she can choose from now.</summary>
/// <param name="Names">The names of the upgrades.</param>
/// <param name="IsFromChest">Whether they lie in a chest, and not in the quiet after a fight.</param>
internal sealed record UpgradeChoice(IReadOnlyList<string> Names, bool IsFromChest);
