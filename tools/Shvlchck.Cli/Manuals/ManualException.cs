// 261229_code
// 261229_documentation
namespace Shvlchck.Cli.Manuals;

/// <summary>A manual cannot become a web page. The message names the file and the line, and says what to do.</summary>
internal sealed class ManualException(string message) : Exception(message)
{
    /// <summary>Creates the message about one place in a file.</summary>
    /// <param name="file">The path of the file as the user knows it.</param>
    /// <param name="line">The line, counted from 1.</param>
    /// <param name="mistake">What is wrong, and what to do.</param>
    public static ManualException At(string file, int line, string mistake)
    {
        return new ManualException($"{file}, line {line}: {mistake}");
    }
}
