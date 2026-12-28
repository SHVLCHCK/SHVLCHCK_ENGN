// 261228_code
// 261228_documentation
namespace Shvlchck.Conversations;

/// <summary>Says when the facts leave a way open. The ways of conversations and of scenes, and all checks, follow this one rule.</summary>
internal static class WayFacts
{
    /// <summary>Says whether a way is open whatever the facts are.</summary>
    public static bool IsOpenAlways(IReadOnlyList<string>? needs, IReadOnlyList<string>? unless)
    {
        return needs is not { Count: > 0 } && unless is not { Count: > 0 };
    }

    /// <summary>Says whether a way is open now.</summary>
    /// <param name="needs">The facts that must all be set, or null for none.</param>
    /// <param name="unless">The facts that must not be set, or null for none.</param>
    /// <param name="hasFact">Says whether a fact is set.</param>
    public static bool IsOpen(IReadOnlyList<string>? needs, IReadOnlyList<string>? unless, Func<string, bool> hasFact)
    {
        return (needs?.All(hasFact) ?? true) && !(unless?.Any(hasFact) ?? false);
    }
}
