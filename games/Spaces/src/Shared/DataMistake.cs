// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>Creates the errors for mistakes in data files that only this game can find.</summary>
internal static class DataMistake
{
    public const string ErrorCode = "SPACES1";

    public static ShvlchckException In(string fileName, string message)
    {
        return new ShvlchckException(ErrorCode, $"{fileName}: {message}");
    }
}
