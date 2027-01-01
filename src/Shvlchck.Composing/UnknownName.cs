// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Composing;

/// <summary>Explains that a genre, a style or a template does not exist.</summary>
internal static class UnknownName
{
    /// <param name="kind">What the name is for, such as "genre".</param>
    /// <param name="name">The name that does not exist.</param>
    /// <param name="knownNames">All names that do.</param>
    public static ShvlchckException CreateError(string kind, string name, IEnumerable<string> knownNames)
    {
        string[] names = [.. knownNames];
        string advice = CloseName.Find(name, names) is string closeName ? $"Did you mean '{closeName}'? " : "";
        string list = string.Join(", ", names.Select(known => $"'{known}'"));
        return new ShvlchckException(
            ComposingErrorCodes.UnknownName, $"There is no {kind} named '{name}'. {advice}It must be one of these: {list}.");
    }
}
