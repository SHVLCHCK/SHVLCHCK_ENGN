// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>Mistakes in the files of figures that their formats cannot find by themselves.</summary>
internal static class FigureMistake
{
    public const string ErrorCode = "FIGURE1";

    public static ShvlchckException In(string fileName, string message)
    {
        return new ShvlchckException(ErrorCode, $"{fileName}: {message}");
    }
}
