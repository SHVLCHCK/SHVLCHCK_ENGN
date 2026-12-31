// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.FightViews;

/// <summary>The error codes of this library. docs/TROUBLESHOOTING.md explains them.</summary>
internal static class FightViewErrorCodes
{
    public const string WrongLook = "SHV28001";

    public static ShvlchckException CreateError(string fileName, string message)
    {
        return new ShvlchckException(WrongLook, $"{fileName}: {message}");
    }

    /// <summary>Finds a look by its name, or says which one is missing where.</summary>
    /// <param name="looks">The looks, or null when the file has none.</param>
    /// <param name="name">The name.</param>
    /// <param name="fileName">The file with the looks.</param>
    /// <param name="what">What they are for, such as 'the shot'.</param>
    public static T FindLook<T>(IReadOnlyDictionary<string, T>? looks, string name, string fileName, string what)
    {
        return looks is not null && looks.TryGetValue(name, out T? look)
            ? look
            : throw CreateError(fileName, $"It does not say how {what} '{name}' looks. Add '{name}'.");
    }
}
