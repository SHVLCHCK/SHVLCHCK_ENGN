// 261230_code
// 261230_documentation
namespace Shvlchck.Core.Changes;

/// <summary>Why a game does not use some of the files that a player changed.</summary>
/// <param name="Files">The files as the player knows them, such as <c>mods/rules.json</c>, with a comma between several.</param>
/// <param name="Reason">What is wrong, with the line when there is one.</param>
internal sealed record ChangeProblem(string Files, string Reason)
{
    /// <summary>A file with very many mistakes must not fill the whole screen.</summary>
    private const int MostLines = 4;

    /// <summary>Says what is wrong with what, for the player.</summary>
    public override string ToString()
    {
        string[] lines = Reason.ReplaceLineEndings("\n").Split('\n');
        string reason = lines.Length <= MostLines
            ? string.Join('\n', lines)
            : $"{string.Join('\n', lines[..MostLines])}\nand {lines.Length - MostLines} more";
        return reason.Contains(Files, StringComparison.Ordinal) ? reason : $"{Files}{FindEndOfName(reason)}";
    }

    /// <summary>
    /// Gives what comes after the name of the file. Many reasons begin with the name that the game uses, such as "rules.json, line 3: ...",
    /// and the player should not read it twice.
    /// </summary>
    private string FindEndOfName(string reason)
    {
        int nameStart = Enumerable.Range(1, Files.Length).FirstOrDefault(
            start => Files[start - 1] == '/' && start < Files.Length && reason.StartsWith(Files[start..], StringComparison.Ordinal));
        return nameStart > 0 ? reason[(Files.Length - nameStart)..] : $": {reason}";
    }

    /// <summary>Takes the reason out of an error. The code in front of it is only for those who make games.</summary>
    public static string Describe(Exception exception)
    {
        string code = exception is ShvlchckException known ? $"{known.Code}: " : "";
        return exception.Message.StartsWith(code, StringComparison.Ordinal) ? exception.Message[code.Length..] : exception.Message;
    }
}
