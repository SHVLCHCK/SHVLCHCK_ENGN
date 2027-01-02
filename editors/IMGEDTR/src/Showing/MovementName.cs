// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The two parts of the name of a movement that is seen from above, such as <c>walk-down-1</c>: what somebody does, and the side to which they look.</summary>
/// <param name="Movement">What somebody does, such as <c>walk</c>.</param>
/// <param name="Side">The side, such as <c>down-1</c>, or nothing for a movement with only one.</param>
internal readonly partial record struct MovementName(string Movement, string Side)
{
    public static MovementName Read(string name)
    {
        Match match = NameWithSide().Match(name);
        return match.Success ? new MovementName(match.Groups["movement"].Value, match.Groups["side"].Value) : new MovementName(name, "");
    }

    /// <summary>Gives the whole name, as the file has it.</summary>
    public string Write()
    {
        return Side.Length == 0 ? Movement : $"{Movement}-{Side}";
    }

    /// <summary>Four sides, and with a number the three between one and the next.</summary>
    [GeneratedRegex("^(?<movement>.+)-(?<side>(down|right|up|left)(-[1-3])?)$", RegexOptions.ExplicitCapture)]
    private static partial Regex NameWithSide();
}
