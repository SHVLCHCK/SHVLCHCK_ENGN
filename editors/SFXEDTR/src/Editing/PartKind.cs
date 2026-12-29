// 261229_code
// 261228_documentation
using System.Text;
using System.Text.Json.Nodes;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>How the editor calls a kind of part, and which of its values it shows first.</summary>
/// <param name="Name">The name in the file, such as puffs.</param>
/// <param name="ShownName">What people read.</param>
/// <param name="MainValues">The few values that matter most, in the order in which they are shown.</param>
internal sealed record PartKind(string Name, string ShownName, IReadOnlyList<string> MainValues)
{
    /// <summary>These two values say how fast the most usual things fly. Only one of them is used at a time.</summary>
    private static readonly string[] HowMany = ["count", "perSecond", "seconds", "life", "size"];

    private static readonly string[] Ways = ["outwardSpeed", "sidewaysSpeed", "upwardSpeed", "rising"];

    public static IReadOnlyList<PartKind> All { get; } =
    [
        new("particles", "Sparks and specks", ["picture", "color", "endColor", .. HowMany, .. Ways]),
        new("puffs", "Smoke and fire", ["color", "glowColor", "hotColor", .. HowMany, "opacity", .. Ways]),
        new("pieces", "Solid pieces", ["form", "material", "color", "otherColor", .. HowMany, .. Ways, "gravity"]),
        new("ribbon", "Bands and tails", ["color", "endColor", "width", "life"]),
        new("shape", "Flash, ring and pattern", ["form", "pattern", "color", "hotColor", "size", "opacity", "seconds", "repeat", "fill"]),
        new("beam", "Beams and lightning", ["form", "color", "hotColor", "width", "seconds", "pattern", "bend", "forks", "jagged"]),
        new("lamp", "Light on the surroundings", ["color", "strength", "reach", "seconds", "flicker"]),
        new("feel", "Shake, freeze and flash", ["shake", "freeze", "vibrateSlow", "vibrateQuick", "zoom", "flash", "color", "seconds"]),
        new("sound", "Sound", ["file", "volume", "pitch", "repeatAfter"]),
        new("bend", "Bent air", ["form", "strength", "size", "seconds"]),
        new("word", "Numbers and words", ["text", "color", "edgeColor", "size", "seconds", "upwardSpeed", "gravity"]),
        new("mark", "Marks that stay", ["form", "color", "hotColor", "size", "opacity", "seconds"]),
        new("look", "Changes to a figure", ["form", "pattern", "from", "color", "hotColor", "opacity", "grown", "edgeWidth", "blackens", "seconds", "throughWalls", "copies"]),
    ];

    public int Order => All.TakeWhile(kind => kind != this).Count();

    public static PartKind Find(string name)
    {
        return All.First(kind => kind.Name == name);
    }

    /// <summary>Gives the name of the kind of one part.</summary>
    public static string FindName(string text, string id)
    {
        JsonArray parts = EffectText.Parse(Encoding.UTF8.GetBytes(text))["parts"]!.AsArray();
        return parts.First(part => part!["id"]!.GetValue<string>() == id)![EffectPart.KindName]!.GetValue<string>();
    }
}
