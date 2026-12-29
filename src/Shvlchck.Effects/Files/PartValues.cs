// 261228_code
// 261228_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>One value that a part can have, with everything that an editor needs to show it.</summary>
/// <param name="Name">Its name in the file.</param>
/// <param name="About">What it does.</param>
/// <param name="Shape">What it must look like.</param>
/// <param name="IsRequired">Whether the part cannot be without it.</param>
/// <param name="Value">What it is now, or null when the file leaves it out.</param>
internal sealed record PartValue(string Name, string About, DataShape Shape, bool IsRequired, JsonNode? Value)
{
    /// <summary>Gets what can be chosen, or null when it is not a choice.</summary>
    public IReadOnlyList<string>? Choices => (Shape as ChoiceShape)?.Names;

    public bool IsSwitch => Shape is SwitchShape;

    public bool IsNumber => Shape is NumberShape or AmountShape;

    /// <summary>Gets the text that is there now, or an empty one.</summary>
    public string Text => Value is JsonValue value && value.TryGetValue(out string? text) ? text : "";
}

/// <summary>Knows which values belong together, and with what a value begins that somebody adds.</summary>
/// <remarks>The rules are those of <see cref="PartChecker"/>, so what an editor adds or removes never makes a mistake.</remarks>
internal static class PartValues
{
    /// <summary>A useful beginning for each value that can be added. It should be seen at once, and be easy to change from there.</summary>
    private static readonly Dictionary<string, string> Starts = new(StringComparer.Ordinal)
    {
        ["right"] = "0.5",
        ["up"] = "0.5",
        ["importance"] = "\"high\"",
        ["opacity"] = "\"fade\"",
        ["spread"] = "0.3",
        ["spreadUp"] = "[-0.3, 0.3]",
        ["sidewaysSpeed"] = "[1, 3]",
        ["upwardSpeed"] = "[2, 4]",
        ["outwardSpeed"] = "[2, 4]",
        ["forwardSpeed"] = "[4, 6]",
        ["gravity"] = "9",
        ["rising"] = "[0.5, 1]",
        ["wind"] = "1",
        ["followsWind"] = "1",
        ["slowing"] = "2",
        ["bendDegrees"] = "[-90, 90]",
        ["circleDegrees"] = "180",
        ["pull"] = "5",
        ["turnDegrees"] = "[-180, 180]",
        ["groundBelow"] = "0",
        ["bounce"] = "0.4",
        ["movesAlong"] = "true",
        ["shine"] = "2",
        ["halo"] = "0.5",
        ["isLit"] = "false",
        ["heat"] = "\"burn\"",
        ["wear"] = "\"grow\"",
        ["ragged"] = "0.8",
        ["heightForWidth"] = "1.5",
        ["softness"] = "0.5",
        ["seconds"] = "0.5",
        ["liesOnGround"] = "true",
        ["ringWidth"] = "0.15",
        ["rays"] = "6",
        ["turnedDegrees"] = "[0, 360]",
        ["spot"] = "0.5",
        ["flicker"] = "0.25",
        ["changesPerSecond"] = "4",
        ["coneDegrees"] = "50",
        ["coneSoftness"] = "0.8",
        ["raisedDegrees"] = "45",
        ["aimDegrees"] = "0",
        ["shake"] = "0.2",
        ["flash"] = "0.3",
        ["volume"] = "0.8",
        ["pitch"] = "[0.92, 1.08]",
        ["repeatAfter"] = "[2, 3]",
        ["waveLength"] = "0.8",
        ["freeze"] = "0.08",
        ["zoom"] = "0.05",
        ["blackAndWhite"] = "1",
        ["isSwapped"] = "true",
        ["vibrateSlow"] = "0.6",
        ["vibrateQuick"] = "0.4",
        ["isSwing"] = "true",
        ["full"] = "\"grow\"",
        ["openDegrees"] = "60",
        ["text"] = "\"Miss\"",
        ["onWall"] = "true",
        ["depth"] = "0.5",
        ["lineWidth"] = "0.1",
        ["throughWalls"] = "true",
        ["copies"] = "3",
        ["gap"] = "0.05",
    };

    /// <summary>With what the values of a mark begin that have a curve in other parts.</summary>
    private static readonly Dictionary<string, string> StartsOfMarks = new(StringComparer.Ordinal)
    {
        ["heat"] = "0.6",
        ["opacity"] = "0.8",
    };

    /// <summary>The values of which a part that is felt needs at least one.</summary>
    private static readonly string[] Feelings = ["shake", "flash", "freeze", "zoom", "blackAndWhite", "vibrateSlow", "vibrateQuick"];

    /// <summary>The values that only some forms can have. A value can be there several times, for parts of different kinds.</summary>
    private static readonly (string Name, string[] Forms)[] FormsOfValues =
    [
        ("ringWidth", ["ring"]),
        ("rays", ["star", "lines", "crack"]),
        ("waveLength", ["heat"]),
        ("full", ["circle", "slice", "strip"]),
        ("openDegrees", ["slice"]),
        ("lineWidth", ["outline"]),
        ("throughWalls", ["outline"]),
        ("copies", ["copies"]),
        ("gap", ["copies"]),
    ];

    /// <summary>The same for marks alone, because other parts have these values in all forms.</summary>
    private static readonly (string Name, string[] Forms)[] FormsOfMarkValues =
    [
        ("heat", ["scorch"]),
        ("glowColor", ["scorch"]),
        ("ragged", ["scorch", "hole"]),
    ];

    /// <summary>What a value needs beside it, for all kinds of parts. A shorter list of kinds would only repeat the file format.</summary>
    private static readonly (string Name, string Needed)[] Needs =
    [
        ("bounce", "groundBelow"),
        ("heat", "glowColor"),
        ("glowColor", "heat"),
        ("hotColor", "heat"),
        ("changesPerSecond", "flicker"),
        ("coneSoftness", "coneDegrees"),
        ("raisedDegrees", "coneDegrees"),
        ("aimDegrees", "coneDegrees"),
        ("burstAfter", "burstInto"),
        ("color", "flash"),
        ("isSwapped", "blackAndWhite"),
    ];

    /// <summary>Values that are changed in another way than by adding and removing: who a part is, when it begins and how many things it has.</summary>
    private static readonly string[] Managed =
        ["id", EffectPart.KindName, "start", "startWith", "startAfter", "behind", "burstInto", "isOff", "count", "perSecond", "file"];

    /// <summary>Lists every value that a part can have, in the order of the format.</summary>
    /// <param name="part">The part as it is in its file.</param>
    public static IReadOnlyList<PartValue> List(JsonObject part)
    {
        return [.. FindShape(part).Properties.Select(property =>
            new PartValue(property.Name, property.Description, property.Shape, property.IsRequired, part[property.Name]))];
    }

    /// <summary>Whether somebody can add a value that is not there: it must change something, and must not need a decision first.</summary>
    /// <param name="part">The part.</param>
    /// <param name="name">The value.</param>
    /// <param name="isBurstTarget">Whether another part bursts into this one.</param>
    public static bool CanAdd(JsonObject part, string name, bool isBurstTarget)
    {
        if (part[name] is not null || Managed.Contains(name))
        {
            return false;
        }

        string? form = GetText(part, "form");
        bool isFlying = IsFlying(part);
        return name switch
        {
            "seconds" => !isFlying,
            "isSwing" => part["behind"] is null,
            "burstAfter" => part["burstInto"] is not null,
            "repeatAfter" => !isBurstTarget,
            _ => form is null || FitsForm(part, name, form),
        };
    }

    /// <summary>Whether somebody can take a value away, so that its usual number counts again.</summary>
    public static bool CanRemove(JsonObject part, string name, bool isBurstTarget)
    {
        if (part[name] is null || Managed.Contains(name) || FindShape(part).Properties.Any(property => property.Name == name && property.IsRequired))
        {
            return false;
        }

        return name switch
        {
            "seconds" => !IsFlying(part) && !isBurstTarget,
            _ when Feelings.Contains(name) => Feelings.Any(other => other != name && part[other] is not null),
            _ => true,
        };
    }

    /// <summary>Gives the values that must come with one, itself included. Those that are there already are not in the list.</summary>
    public static IReadOnlyList<string> FindNeeded(JsonObject part, string name)
    {
        List<string> needed = [name];

        for (int index = 0; index < needed.Count; index++)
        {
            needed.AddRange(FindNeeds(part, needed[index]).Where(other => !needed.Contains(other)));
        }

        return [.. needed.Where(other => part[other] is null)];
    }

    /// <summary>Gives the values that go together with one, itself included.</summary>
    public static IReadOnlyList<string> FindLost(JsonObject part, string name)
    {
        List<string> lost = [name];

        for (int index = 0; index < lost.Count; index++)
        {
            lost.AddRange(part.Select(value => value.Key)
                .Where(other => !lost.Contains(other) && FindNeeds(part, other).Contains(lost[index])));
        }

        // The value itself can be there only for another art style.
        return [.. lost.Where(other => other == name || part[other] is not null)];
    }

    /// <summary>Gives the values that only fit another form, such as the rays of a star.</summary>
    public static IEnumerable<string> FindUnfit(JsonObject part, string form)
    {
        return part.Select(value => value.Key).Where(name => !FitsForm(part, name, form));
    }

    private static bool FitsForm(JsonObject part, string name, string form)
    {
        bool isMark = GetText(part, EffectPart.KindName) == "mark";
        return FormsOfValues.Concat(isMark ? FormsOfMarkValues : []).All(owner => owner.Name != name || owner.Forms.Contains(form));
    }

    /// <summary>Gives with what a value begins, as JSON.</summary>
    /// <exception cref="ArgumentException">Nothing is known for this value.</exception>
    public static string GetStart(JsonObject part, string name)
    {
        if (name == "burstAfter")
        {
            // Half of the shortest life is always in time.
            float life = part["life"] is JsonArray range ? range[0]!.GetValue<float>() : part["life"]!.GetValue<float>();
            return EffectEdits.Write(life / 2f);
        }

        if (GetText(part, EffectPart.KindName) == "mark" && StartsOfMarks.TryGetValue(name, out string? startOfMark))
        {
            return startOfMark;
        }

        return Starts.TryGetValue(name, out string? start)
            ? start
            : throw new ArgumentException($"Nobody said with what '{name}' begins.", nameof(name));
    }

    /// <summary>Whether a part has things that fly.</summary>
    public static bool IsFlying(JsonObject part)
    {
        return GetText(part, EffectPart.KindName) is "particles" or "puffs" or "pieces";
    }

    /// <summary>Whether a value holds the name of a color.</summary>
    public static bool IsColor(string name)
    {
        return name == "color" || name.EndsWith("Color", StringComparison.Ordinal);
    }

    public static string? GetText(JsonObject part, string name)
    {
        return part[name]?.GetValue<string>();
    }

    private static GroupShape FindShape(JsonObject part)
    {
        return EffectText.FindPartShape(GetText(part, EffectPart.KindName)!);
    }

    private static IEnumerable<string> FindNeeds(JsonObject part, string name)
    {
        // Only the fire of puffs and the flash of the view are such pairs. Other parts can have these colors for themselves.
        string kind = GetText(part, EffectPart.KindName)!;
        return Needs
            .Where(need => need.Name == name)
            .Where(need => need.Name is not "hotColor" || kind == "puffs")
            .Where(need => need.Name is not "color" || kind == "feel")
            .Select(need => need.Needed);
    }
}
