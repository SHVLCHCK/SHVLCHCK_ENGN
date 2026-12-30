// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Battles;

/// <summary>Turns the mistakes of a file into one message.</summary>
internal static class BattleMistakes
{
    public static void ThrowIfAny(string fileName, IReadOnlyList<string> mistakes)
    {
        if (mistakes.Count > 0)
        {
            throw new ShvlchckException(
                BattleErrorCodes.WrongBattle, string.Join(Environment.NewLine, mistakes.Select(mistake => $"{fileName}, {mistake}")));
        }
    }

    public static string ListNames(IEnumerable<string> names)
    {
        string list = string.Join(", ", names.Select(name => $"'{name}'"));
        return list.Length == 0 ? "none" : list;
    }
}
