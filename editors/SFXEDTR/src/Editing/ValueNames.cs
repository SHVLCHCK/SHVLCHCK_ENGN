// 261229_code
// 261229_documentation
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What people read instead of the names of a file.</summary>
internal static partial class ValueNames
{
    /// <summary>Names that are too long beside a number, or that only somebody understands who knows the file.</summary>
    private static readonly Dictionary<string, string> Short = new(StringComparer.Ordinal)
    {
        ["count"] = "How many",
        ["life"] = "Time of each",
        ["seconds"] = "Goes on for",
        ["start"] = "Wait",
        ["outwardSpeed"] = "Fly apart",
        ["sidewaysSpeed"] = "Sideways",
        ["upwardSpeed"] = "Upward",
        ["forwardSpeed"] = "Forward",
        ["slowing"] = "Slow down",
        ["bendDegrees"] = "Winding way",
        ["circleDegrees"] = "Circling",
        ["turnDegrees"] = "Turning",
        ["turnedDegrees"] = "Turned at first",
        ["changesPerSecond"] = "Flicker speed",
        ["heightForWidth"] = "Height",
        ["coneDegrees"] = "Cone",
        ["coneSoftness"] = "Cone edge",
        ["raisedDegrees"] = "Raised",
        ["aimDegrees"] = "Aim",
        ["heat"] = "Fire",
        ["wear"] = "Worn off",
        ["ragged"] = "Ragged edge",
        ["isLit"] = "Takes light",
        ["liesOnGround"] = "Lies flat",
        ["repeatAfter"] = "Again after",
        ["glowColor"] = "Fire color",
        ["hotColor"] = "Bright color",
        ["burstAfter"] = "Bursts after",
        ["shake"] = "Shaking",
        ["file"] = "Sound",
        ["freeze"] = "Freeze",
        ["vibrateSlow"] = "Slow motor",
        ["vibrateQuick"] = "Quick motor",
        ["blackAndWhite"] = "Black and white",
        ["isSwapped"] = "Swap black and white",
        ["isSwing"] = "Behind a swing",
        ["full"] = "Filled",
        ["openDegrees"] = "Open",
        ["text"] = "Word",
        ["edgeColor"] = "Edge color",
        ["onWall"] = "On a wall",
        ["lineWidth"] = "Line",
        ["throughWalls"] = "Through walls",
        ["gap"] = "Time between",
        ["hollow"] = "Empty middle",
        ["onHit"] = "When it is hit",
        ["atEnd"] = "Where a beam ends",
        ["fromGround"] = "Grows from the ground",
        ["pattern"] = "Pattern",
        ["secondPattern"] = "Second pattern",
        ["mix"] = "Mixed",
        ["mask"] = "Seen where",
        ["repeat"] = "How fine",
        ["secondRepeat"] = "How fine, second",
        ["flow"] = "Flow",
        ["flowRight"] = "Flow right",
        ["flowUp"] = "Flow up",
        ["wobble"] = "Swinging",
        ["fill"] = "Between the lines",
        ["grown"] = "How much is there",
        ["growSeconds"] = "Grows for",
        ["grows"] = "Grows how",
        ["onBall"] = "On a ball",
        ["groundGlow"] = "Glow at the ground",
        ["groundBelow"] = "Ground below",
        ["glows"] = "Own light",
        ["core"] = "Bright middle",
        ["startWidth"] = "Width at its start",
        ["endWidth"] = "Width at its end",
        ["startGlow"] = "Glow at its start",
        ["endGlow"] = "Glow at its end",
        ["waysPerSecond"] = "New ways a second",
        ["jumpSeconds"] = "Jumps after",
        ["material"] = "Breaks like",
        ["from"] = "Begins at",
        ["edgeWidth"] = "Glowing edge",
        ["blackens"] = "Gets black",
        ["coversTexts"] = "Texts change too",
        ["curve"] = "Curved screen",
        ["lines"] = "Dark lines",
        ["lineCount"] = "How many lines",
        ["stripes"] = "Color stripes",
        ["band"] = "Moving band",
        ["slip"] = "Rows slip",
        ["fringes"] = "Colors apart",
        ["blocks"] = "Wrong blocks",
        ["unrest"] = "Unsteady",
        ["inMiddle"] = "In the middle",
        ["beats"] = "Beats a second",
        ["beatStrength"] = "Strength of beat",
        ["boost"] = "Brighter dark",
        ["glasses"] = "Round glasses",
        ["rows"] = "Rows of pixels",
        ["colorSteps"] = "Steps of color",
        ["needles"] = "Needles of ice",
        ["between"] = "Color between",
        ["fromDegrees"] = "Side",
        ["hour"] = "Time of day",
        ["daySeconds"] = "A day lasts",
        ["horizonDegrees"] = "Horizon reaches",
        ["sunStrength"] = "Light of the sun",
        ["sunDegrees"] = "Height of the sun",
        ["sunToward"] = "Side of the sun",
        ["sunWidth"] = "Width of the sun",
        ["sunGlow"] = "Glow of the sun",
        ["shadeStrength"] = "Light in the shade",
        ["moonStrength"] = "Light of the moon",
        ["moonWidth"] = "Width of the moon",
        ["moonPhase"] = "Phase of the moon",
        ["starAmount"] = "How many stars",
        ["starTwinkle"] = "Twinkling",
        ["cloudDegrees"] = "Clouds move to",
        ["cloudColor"] = "Clouds in light",
        ["cloudShade"] = "Clouds in shade",
        ["northernLow"] = "Lower color",
        ["northernHigh"] = "Upper color",
        ["fogHeight"] = "Fog fades above",
        ["fogHalf"] = "Half hidden after",
        ["fogLumps"] = "Banks of fog",
        ["hazeHalf"] = "Haze: half hidden",
        ["beamReach"] = "Beams reach",
        ["beamDust"] = "Dust",
        ["gustSize"] = "Between gusts",
        ["hazeColor"] = "Color of the haze",
        ["rootColor"] = "Color at the ground",
        ["tipColor"] = "Color of the tips",
        ["dryColor"] = "Color of dry ones",
        ["dryness"] = "How many are dry",
        ["heightDifference"] = "Shorter ones",
        ["fullDistance"] = "All blades up to",
        ["circleWidening"] = "Circle gets wider",
        ["dropSize"] = "Size of drops",
        ["coverColor"] = "Color on the ground",
        ["secondsToChange"] = "Changes within",
        ["secondsToEnd"] = "Ends within",
        ["hazeStart"] = "Haze: begins after",
        ["lightning"] = "Strikes a minute",
        ["lightningColor"] = "Color of lightning",
        ["lightningLight"] = "Light of lightning",
        ["lightningNear"] = "Nearest strike",
        ["lightningFar"] = "Farthest strike",
        ["thunder"] = "Sound of thunder",

        ["lineColor"] = "Color of the line",
        ["tint"] = "Color everywhere",
        ["mirrorReach"] = "Mirror reaches",
        ["surfaceDepth"] = "Seen from above",
        ["beams"] = "Beams of light",
        ["splash"] = "Height of splashes",
        ["fogSize"] = "Lumps of fog",
        ["coverDepth"] = "Depth of snow",
        ["shineColor"] = "Color of the light",
        ["drops"] = "How many drops",
        ["rise"] = "Lumps rise",
        ["dripSeconds"] = "Drips after",
        ["clearness"] = "See through",
        ["wobblesPerSecond"] = "Wobbles a second",
        ["halfSeconds"] = "Half as far after",

        // Marks are shown below the numbers of their grass or their fog, which have a width and an edge too.
        ["marks.width"] = "Width of marks",
        ["marks.depth"] = "Depth of marks",
        ["marks.edge"] = "Raised beside them",
        ["marks.flatness"] = "Grass lies flat",
        ["marks.seconds"] = "Marks stay for",

        // A sound can be in the file of an effect that has the same words for what one sees.
        ["sound.volume"] = "Loudness",
        ["sound.strength"] = "How much sound",
        ["sound.size"] = "Sounds as large as",
        ["sound.seconds"] = "Time of the sound",
        ["sound.distance"] = "Sounds as far as",
        ["sound.grains"] = "Small sounds",
        ["sound.rush"] = "Even rushing",
        ["sound.low"] = "Lowest tones",
        ["sound.high"] = "Highest tones",
        ["sound.tone"] = "Clear tone",
        ["sound.pitch"] = "Height of the tone",
        ["sound.rise"] = "Tone rises",
        ["sound.gusts"] = "Sound comes, goes",
        ["sound.width"] = "Left to right",
        ["sound.variety"] = "Different each time",

        ["room.size"] = "Width of the room",
        ["room.length"] = "Length of the room",
        ["room.hardness"] = "Hardness of walls",
        ["room.strength"] = "Loudness of echo",
        ["filter.strength"] = "How much filter",
        ["filter.low"] = "Lowest tones left",
        ["filter.high"] = "Highest tones left",
        ["filter.grit"] = "Scratching",
        ["filter.volume"] = "Loudness after it",
        ["movement.distance"] = "How far away",
        ["movement.speed"] = "How fast it moves",
        ["movement.reach"] = "Heard as far as",
    };

    /// <summary>The names so far, because they are shown in every step.</summary>
    private static readonly ConcurrentDictionary<string, string> Described = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, string> ColorFields = new(StringComparer.Ordinal);

    public static string Describe(string name)
    {
        return Described.GetOrAdd(name, static name => Short.GetValueOrDefault(name) ?? MakeReadable(name));
    }

    /// <summary>Gives the name of a number of an effect. A few groups have words of their own, so that no two numbers are called the same.</summary>
    /// <param name="group">The part or the group of the file, such as marks.</param>
    /// <param name="name">The name of the number in it, such as width.</param>
    public static string DescribeNumber(string group, string name)
    {
        return Short.GetValueOrDefault($"{group}.{name}") ?? Describe(name);
    }

    /// <summary>Gives the name of the field for a color, which stands beside the choice of its name.</summary>
    public static string GetColorField(string name)
    {
        return ColorFields.GetOrAdd(name, static name => $"##{name} color");
    }

    /// <summary>Puts the names that people read into a sentence from the file format, where names stand between single quotes.</summary>
    public static string Explain(string about)
    {
        return NameInQuotes().Replace(about, found => $"\"{Describe(found.Groups[1].Value)}\"");
    }

    /// <summary>Gives the name of a number with its part, such as "Smoke: size".</summary>
    /// <param name="place">The place in the file, such as smoke.size.</param>
    public static string DescribePlace(string place)
    {
        string[] steps = place.Split('.');
        string value = Describe(steps[1]);
        return $"{MakeReadable(steps[0])}: {char.ToLowerInvariant(value[0])}{value[1..]}";
    }

    /// <summary>Makes a name for people out of one of a file, such as "Big smoke 2" out of bigSmoke2.</summary>
    public static string MakeReadable(string name)
    {
        string spaced = string.Concat(name.Select((letter, index) =>
            index > 0 && (char.IsUpper(letter) || (char.IsDigit(letter) && char.IsLetter(name[index - 1]))) ? $" {char.ToLowerInvariant(letter)}" : letter.ToString()));
        return char.ToUpperInvariant(spaced[0]) + spaced[1..].Replace('-', ' ');
    }

    [GeneratedRegex("'([a-zA-Z0-9]+)'")]
    private static partial Regex NameInQuotes();
}
