// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Jpg;

/// <summary>Makes the errors for one JPG file, so that each of them names the file.</summary>
internal readonly record struct JpgErrors(string FileName)
{
    /// <summary>What to do about a file that is damaged or not complete.</summary>
    private const string SaveAgain = "Save it again as a JPG or PNG file from an image editor.";

    public ShvlchckException Create(string problem, string advice = SaveAgain)
    {
        return new ShvlchckException(
            GraphicsErrorCodes.UnreadablePicture, $"Could not read the picture '{FileName}'. {problem} {advice}");
    }

    public ShvlchckException CreateDamaged(string problem)
    {
        return Create($"It is damaged, because {problem}.");
    }

    public ShvlchckException CreateMissingPixels()
    {
        return Create("It is not complete, because it has too few pixels for its size.");
    }
}
