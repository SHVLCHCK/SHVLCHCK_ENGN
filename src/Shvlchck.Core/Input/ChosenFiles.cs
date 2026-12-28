// 261228_code
// 261228_documentation
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Input;

/// <summary>Reads and writes the files that the player chose in the system's windows.</summary>
internal sealed class ChosenFiles
{
    private readonly Dictionary<string, byte[]>? filesInMemory;

    private ChosenFiles(Dictionary<string, byte[]>? filesInMemory)
    {
        this.filesInMemory = filesInMemory;
    }

    /// <summary>What was written so far, by its whole path. It is empty for real files.</summary>
    public IReadOnlyDictionary<string, byte[]> Written => filesInMemory ?? [];

    /// <summary>Changes the real files, for a person who uses the program.</summary>
    public static ChosenFiles OnDisk()
    {
        return new ChosenFiles(filesInMemory: null);
    }

    /// <summary>Reads real files but keeps what is written in memory, for tests and for playing a recording.</summary>
    public static ChosenFiles InMemory()
    {
        return new ChosenFiles([]);
    }

    public byte[] Read(string path)
    {
        if (filesInMemory?.GetValueOrDefault(path) is byte[] written)
        {
            return [.. written];
        }

        return OutsideFile.Read(
            path,
            InputErrorCodes.ChosenFileFailed,
            folderAdvice: "Choose a single file.",
            closingAdvice: "Close other programs that use it, then choose it again.");
    }

    public void Write(string path, byte[] contents)
    {
        if (filesInMemory is not null)
        {
            filesInMemory[path] = contents;
            return;
        }

        try
        {
            FileReplacement.Write(path, contents);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new ShvlchckException(
                InputErrorCodes.ChosenFileFailed,
                $"Could not write the file '{path}'. {exception.Message} Choose another place, or close the program that uses it.",
                exception);
        }
    }
}
