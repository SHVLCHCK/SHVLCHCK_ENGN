// 261231_code
// 261231_documentation
namespace Shvlchck.Games.ActionRoguelite.Numbers;

/// <summary>Something that changes numbers, such as boots that somebody wears or an upgrade that they have.</summary>
/// <param name="Name">Its name, which the reasons repeat.</param>
/// <param name="Group">When it counts: everything of a lower group counts first, such as things that are worn before upgrades.</param>
/// <param name="Count">How often it counts.</param>
/// <param name="Changes">What it does.</param>
internal sealed record NumberSource(string Name, int Group, int Count, IReadOnlyList<NumberChange> Changes);
