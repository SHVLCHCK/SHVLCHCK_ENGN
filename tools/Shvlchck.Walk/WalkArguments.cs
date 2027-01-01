// 270101_code
// 270101_documentation
namespace Shvlchck.Walk;

/// <summary>What somebody asks for in the command.</summary>
/// <param name="Names">The stops to go to, or the beginnings of their names. Without any, the walk goes everywhere.</param>
/// <param name="AcceptsResults">Whether what comes out is good from now on.</param>
internal sealed record WalkArguments(IReadOnlyList<string> Names, bool AcceptsResults)
{
    private const string AcceptOption = "--accept";

    /// <summary>Reads the command.</summary>
    /// <exception cref="ArgumentException">Thrown when an option does not exist.</exception>
    public static WalkArguments Read(IReadOnlyList<string> arguments)
    {
        string[] names = [.. arguments.Where(argument => argument != AcceptOption)];
        string? unknown = names.FirstOrDefault(name => name.StartsWith('-'));
        return unknown is null
            ? new WalkArguments(names, arguments.Contains(AcceptOption))
            : throw new ArgumentException($"There is no option '{unknown}'. The only one is {AcceptOption}, which saves the results as good.");
    }

    /// <summary>Whether the walk goes to a stop. <c>spaces/fights</c> chooses all spaces with fights.</summary>
    public bool Includes(string stopName)
    {
        return Names.Count == 0 || Names.Any(name => stopName == name || stopName.StartsWith(name + "/", StringComparison.Ordinal));
    }
}
