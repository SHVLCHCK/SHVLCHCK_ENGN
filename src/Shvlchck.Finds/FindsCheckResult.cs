// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Finds;

/// <summary>What <see cref="FindsCheck"/> found.</summary>
/// <param name="Facts">Every fact that a player can reach.</param>
/// <param name="Mistakes">What keeps a player from getting to something, each with its file, line and column.</param>
/// <param name="Hints">What is strange but harms nothing, such as a thing that nothing needs.</param>
public sealed record FindsCheckResult(IReadOnlySet<string> Facts, IReadOnlyList<string> Mistakes, IReadOnlyList<string> Hints)
{
    /// <summary>Stops with a message when there are mistakes, such as when a game loads.</summary>
    /// <exception cref="ShvlchckException">Thrown when there are mistakes. The message lists them.</exception>
    public void ThrowIfWrong()
    {
        if (Mistakes.Count > 0)
        {
            throw new ShvlchckException(FindsErrorCodes.WrongFinds, string.Join(Environment.NewLine, Mistakes));
        }
    }
}
