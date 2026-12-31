// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.BattleViews;

/// <summary>The error codes of this library. docs/TROUBLESHOOTING.md explains them.</summary>
internal static class BattleViewErrorCodes
{
    public const string WrongLook = "SHV29001";

    /// <summary>Finds a look or a text by its name, or says which one is missing where.</summary>
    /// <param name="entries">The entries of the file.</param>
    /// <param name="name">The name.</param>
    /// <param name="fileName">The file.</param>
    /// <param name="list">The list in the file that needs it.</param>
    public static T Find<T>(IReadOnlyDictionary<string, T> entries, string name, string fileName, string list)
    {
        return entries.TryGetValue(name, out T? entry)
            ? entry
            : throw new ShvlchckException(WrongLook, $"{fileName}: '{list}' has no '{name}', which the battle needs. Add it.");
    }
}
