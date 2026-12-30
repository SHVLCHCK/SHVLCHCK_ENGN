// 261228_code
// 261228_documentation
namespace Shvlchck.Core.Input;

/// <summary>Reads a file from anywhere on the computer, which the player chose.</summary>
internal static class OutsideFile
{
    private const int BytesPerMegabyte = 1024 * 1024;

    /// <summary>Reads the whole file as it is now.</summary>
    /// <param name="path">The whole path of the file.</param>
    /// <param name="errorCode">The code of the error when that fails.</param>
    /// <param name="folderAdvice">What to do instead of choosing a folder.</param>
    /// <param name="closingAdvice">What to do when the file cannot be opened.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when it is a folder, is too large, does not exist any more or cannot be opened.
    /// </exception>
    public static byte[] Read(string path, string errorCode, string folderAdvice, string closingAdvice)
    {
        if (Directory.Exists(path))
        {
            throw CreateError(path, errorCode, $"It is a folder. {folderAdvice}");
        }

        try
        {
            // The program that made the file may still have it open.
            using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

            if (stream.Length > DroppedFile.LargestSize)
            {
                throw CreateError(
                    path, errorCode, $"It is larger than {DroppedFile.LargestSize / BytesPerMegabyte} MB. Use a smaller file.");
            }

            byte[] contents = new byte[stream.Length];
            stream.ReadExactly(contents);
            return contents;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw CreateError(path, errorCode, $"{exception.Message} {closingAdvice}", exception);
        }
    }

    private static ShvlchckException CreateError(string path, string errorCode, string reason, Exception? cause = null)
    {
        return new ShvlchckException(errorCode, $"Could not read the file '{path}'. {reason}", cause);
    }
}
