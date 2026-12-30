// 261228_code
// 261228_documentation
namespace Shvlchck.Core;

/// <summary>What a program asks the player with one of the system's own windows for files.</summary>
/// <remarks>
/// Give it to the <c>AskForFile</c> method of the program's window. The program goes on running, and the answer is in
/// <see cref="InputState.FileAnswers"/> of a later step.
/// </remarks>
public sealed record FileQuestion
{
    /// <summary>Creates a question.</summary>
    /// <param name="name">A name for the program itself, such as "open-song". The answer has it too. It has no spaces.</param>
    /// <param name="kind">Which window opens.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the name is empty or has a space.
    /// </exception>
    public FileQuestion(string name, FileQuestionKind kind)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        if (name.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException($"The name '{name}' has a space. Use hyphens, such as open-song.", nameof(name));
        }

        Name = name;
        Kind = kind;
    }

    /// <summary>Gets the name that the answer has too.</summary>
    public string Name { get; }

    /// <summary>Gets which window opens.</summary>
    public FileQuestionKind Kind { get; }

    /// <summary>Gets what the files are called, such as "Songs", or null to show all files.</summary>
    public string? FilesName { get; init; }

    /// <summary>Gets the endings of the files to show, such as ".song". It counts only together with <see cref="FilesName"/>.</summary>
    /// <remarks>A name without an ending gets the first one when it is saved.</remarks>
    /// <exception cref="ArgumentException">
    /// Thrown when one of them does not start with a dot, or has more than letters and digits after it.
    /// </exception>
    public IReadOnlyList<string> Endings
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);

            foreach (string ending in value)
            {
                if (ending.Length < 2 || ending[0] != '.' || !ending.Skip(1).All(char.IsAsciiLetterOrDigit))
                {
                    throw new ArgumentException($"'{ending}' is not the ending of a file. Write it like this: .png", nameof(value));
                }
            }

            field = [.. value];
        }
    } = [];

    /// <summary>Gets the whole path of the folder or file that the window starts with, or null to let the system choose.</summary>
    public string? StartPath { get; init; }
}
