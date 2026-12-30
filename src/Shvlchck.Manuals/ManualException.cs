// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>A manual cannot be shown. The message names the file and the line, and says what to do.</summary>
internal sealed class ManualException : Exception
{
    /// <summary>Creates a message that is about no single place.</summary>
    /// <param name="mistake">What is wrong, and what to do.</param>
    public ManualException(string mistake)
        : base(mistake)
    {
        Mistake = mistake;
    }

    private ManualException(string file, int line, string mistake)
        : base($"{file}, line {line}: {mistake}")
    {
        File = file;
        Line = line;
        Mistake = mistake;
    }

    /// <summary>The path of the file as the user knows it, or null.</summary>
    public string? File { get; }

    /// <summary>The line, counted from 1, or null.</summary>
    public int? Line { get; }

    /// <summary>What is wrong, and what to do, without the place.</summary>
    public string Mistake { get; }

    /// <summary>Creates the message about one place in a file.</summary>
    /// <param name="file">The path of the file as the user knows it.</param>
    /// <param name="line">The line, counted from 1.</param>
    /// <param name="mistake">What is wrong, and what to do.</param>
    public static ManualException At(string file, int line, string mistake)
    {
        return new ManualException(file, line, mistake);
    }
}
