// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>Mistakes that the format of a file cannot find by itself.</summary>
internal static class DataMistake
{
    public const string ErrorCode = "ACTIONROGUELITE1";

    public static ShvlchckException In(string fileName, string message)
    {
        return new ShvlchckException(ErrorCode, $"{fileName}: {message}");
    }
}
