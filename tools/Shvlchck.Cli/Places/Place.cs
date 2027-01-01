// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.Places;

/// <summary>A place of Common Ground that somebody has built, as its line in SpaceList.cs describes it.</summary>
/// <param name="Name">What the player and the commands call it, such as <c>fights/from-above</c>. Its data is in a folder with this name.</param>
/// <param name="Title">What the line on the title screen of a game says.</param>
/// <param name="About">One sentence about it.</param>
/// <param name="TypeName">The name of its class.</param>
internal sealed partial record Place(string Name, string Title, string About, string TypeName)
{
    /// <summary>The folder with its code, such as <c>Fights/FromAbove</c>.</summary>
    public string CodeFolder { get; } = WordStarts().Replace(Name, letter => letter.Value.TrimStart('-').ToUpperInvariant());

    /// <summary>The folder that has a page about it, such as <c>Fights</c>.</summary>
    public string TopFolder => CodeFolder.Split('/')[0];

    [GeneratedRegex("(?<=^|/)[a-z]|-[a-z0-9]")]
    private static partial Regex WordStarts();
}
