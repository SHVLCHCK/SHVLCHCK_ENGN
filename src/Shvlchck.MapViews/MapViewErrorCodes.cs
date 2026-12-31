// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.MapViews;

/// <summary>The error codes for the pictures of maps. docs/TROUBLESHOOTING.md explains each one.</summary>
internal static class MapViewErrorCodes
{
    public const string WrongPictures = "SHV26001";

    public static ShvlchckException CreateError(string fileName, string message)
    {
        return new ShvlchckException(WrongPictures, $"{fileName}: {message}");
    }
}
