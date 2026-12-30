// 261228_code
// 261228_documentation
using Shvlchck.Core.Input;

namespace Shvlchck.Core;

/// <summary>What the player chose in one of the system's windows for files. <see cref="InputState.FileAnswers"/> has it in one step.</summary>
/// <remarks>
/// Keep it to read or save the same file again later. A program that runs without a window, or that plays a recording, keeps what it
/// writes in memory, so that it never changes a real file.
/// </remarks>
public sealed class FileAnswer
{
    private readonly ChosenFiles files;

    /// <param name="question">The name of the question.</param>
    /// <param name="path">The whole path that the player chose, or null when there is none.</param>
    /// <param name="problem">Why the system could not ask, or null when it could.</param>
    /// <param name="files">Reads and writes the file.</param>
    internal FileAnswer(string question, string? path, string? problem, ChosenFiles files)
    {
        this.files = files;
        Question = question;
        Path = path;
        Problem = problem;
        Name = path is null ? "" : System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(path));
    }

    /// <summary>Gets the name of the <see cref="FileQuestion"/> that this answers.</summary>
    public string Question { get; }

    /// <summary>Gets the whole path of the file or folder, or null when the player closed the window without choosing.</summary>
    public string? Path { get; }

    /// <summary>Gets the name of the file with its ending, such as "castle.song". It is empty when nothing was chosen.</summary>
    /// <remarks>It can have characters that a font does not have.</remarks>
    public string Name { get; }

    /// <summary>Gets why nothing could be chosen, in words for the player, or null when the player simply closed the window.</summary>
    public string? Problem { get; }

    /// <summary>Reads the whole file as it is now.</summary>
    /// <returns>The bytes of the file.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when nothing was chosen.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown with the code SHV4005 when it is a folder, is larger than <see cref="DroppedFile.LargestSize"/> or cannot be opened.
    /// </exception>
    public byte[] ReadBytes()
    {
        return files.Read(GetPath());
    }

    /// <summary>Writes the whole file. One that is already there is replaced only when the new one is complete.</summary>
    /// <param name="contents">The new contents.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when nothing was chosen.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown with the code SHV4005 when the file cannot be written. A file that was already there is still as it was.
    /// </exception>
    public void WriteBytes(ReadOnlySpan<byte> contents)
    {
        files.Write(GetPath(), contents.ToArray());
    }

    private string GetPath()
    {
        return Path ?? throw new InvalidOperationException(
            $"The answer to '{Question}' has no file, because the player chose none. Look whether Path is null first.");
    }
}
