// 261227_code
// 261227_documentation
namespace Shvlchck.Games.WellSpoken.Telling;

/// <summary>
/// Leads from the jar that the heroine closes at the end of a story to the one that is found at the beginning of the next. Each sentence
/// that she speaks into it is a fact, such as <c>my-jar-boots</c>. The next story starts with <c>found-jar-boots</c>. The names differ,
/// because she speaks into a new jar in that story too.
/// </summary>
internal static class JarForLater
{
    private const string SpokenPrefix = "my-jar-";
    private const string FoundPrefix = "found-jar-";

    /// <summary>Says whether a fact is a sentence in her jar.</summary>
    public static bool IsSpoken(string fact)
    {
        return fact.StartsWith(SpokenPrefix, StringComparison.Ordinal);
    }

    /// <summary>Gives the facts that the next story starts with, in a fixed order. Without a jar there are none.</summary>
    /// <param name="facts">The facts at the end of a story.</param>
    public static IReadOnlyList<string> GetFoundFacts(IEnumerable<string> facts)
    {
        return [.. facts.Where(IsSpoken).Select(fact => FoundPrefix + fact[SpokenPrefix.Length..]).Order(StringComparer.Ordinal)];
    }
}
