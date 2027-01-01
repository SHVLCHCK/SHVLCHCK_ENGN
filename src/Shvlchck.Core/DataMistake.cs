// 270101_code
// 270101_documentation
using Shvlchck.Core.Data;

namespace Shvlchck.Core;

/// <summary>Creates the errors for mistakes in data files that only a game can find, such as a name that none of its other files has.</summary>
/// <remarks>
/// What a file alone can have wrong, the engine finds by itself, with the ranges of <see cref="DataValueAttribute"/>. Look for the other
/// mistakes inside <see cref="GameData.ReadChecked"/>, right after the file was read.
/// </remarks>
public static class DataMistake
{
    /// <summary>The code of these errors, for tests. <c>docs/TROUBLESHOOTING.md</c> explains it.</summary>
    public const string ErrorCode = DataErrorCodes.MistakeBetweenFiles;

    /// <summary>Creates the error for a mistake in a file.</summary>
    /// <param name="fileName">The file, as the game reads it, such as <c>rules.json</c>.</param>
    /// <param name="message">What is wrong, and how to correct it.</param>
    /// <returns>The error, to throw.</returns>
    public static ShvlchckException In(string fileName, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        return new ShvlchckException(ErrorCode, $"{fileName}: {message}");
    }
}
