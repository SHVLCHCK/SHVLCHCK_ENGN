// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text;

namespace Shvlchck.PixelArt;

/// <summary>Writes the file that tells the game which pictures belong to which movement.</summary>
internal static class AnimationText
{
    /// <summary>How many pixels one tile of the game is wide.</summary>
    private const int PixelsPerTile = 32;

    /// <summary>Writes the file for a game that has its pictures in <c>art</c> and its animations in <c>animations</c>.</summary>
    /// <param name="sheet">The pictures.</param>
    /// <param name="pictureName">The name of the file with them, without its folder and extension.</param>
    public static string Write(MotionSheet sheet, string pictureName)
    {
        return Write(sheet, $"art/{pictureName}.png", "../../../../../../schemas/animations.schema.json");
    }

    /// <param name="sheet">The pictures.</param>
    /// <param name="picture">The file with them, as a path from the data folder.</param>
    /// <param name="schema">The path from the text file to its schema.</param>
    /// <param name="pixelsPerTile">How many pixels are as wide as one tile of the game. Cartoons have more than pixel art.</param>
    public static string Write(MotionSheet sheet, string picture, string schema, int pixelsPerTile = PixelsPerTile)
    {
        FrameSize frame = sheet.Frame;
        StringBuilder text = new();
        text.Append("{\n");
        text.Append(CultureInfo.InvariantCulture, $"  \"$schema\": \"{schema}\",\n");
        text.Append("  \"formatVersion\": 1,\n");
        text.Append(CultureInfo.InvariantCulture, $"  \"picture\": \"{picture}\",\n");
        text.Append(CultureInfo.InvariantCulture, $"  \"pixelsPerUnit\": {pixelsPerTile},\n");
        text.Append(CultureInfo.InvariantCulture, $"  \"frame\": {{ \"width\": {frame.Width}, \"height\": {frame.Height}, ");
        text.Append(CultureInfo.InvariantCulture, $"\"originX\": {frame.FeetX}, \"originY\": {frame.FeetY} }},\n");
        text.Append("  \"animations\": {\n");
        text.AppendJoin(",\n", sheet.Motions.Select(motion => WriteAnimation(motion, pixelsPerTile)));
        text.Append("\n  }\n}\n");
        return text.ToString();
    }

    private static string WriteAnimation(SheetMotion motion, int pixelsPerTile)
    {
        IMotionTiming file = motion.Timing;
        List<string> values =
        [
            file.PixelsPerFrame is float pixels
                ? string.Create(CultureInfo.InvariantCulture, $"\"framesPerUnit\": {pixelsPerTile / pixels}")
                : string.Create(CultureInfo.InvariantCulture, $"\"framesPerSecond\": {file.FramesPerSecond}"),
            $"\"repeats\": {(file.Repeats ? "true" : "false")}",
        ];

        if (file.PixelsPerSecond is float speed)
        {
            values.Insert(1, string.Create(CultureInfo.InvariantCulture, $"\"usualUnitsPerSecond\": {speed / pixelsPerTile}"));
        }

        if (file.Next is NextMotion next)
        {
            values.Add($"\"next\": {{ \"animation\": \"{next.Motion}\", \"frame\": {next.Frame} }}");
        }

        values.Add($"\"moments\": [{string.Join(", ", file.Moments.Select(moment => $"{{ \"name\": \"{moment.Name}\", \"frame\": {moment.Frame} }}"))}]");
        values.Add($"\"cells\": [{string.Join(", ", motion.Cells)}]");
        return $"    \"{motion.Name}\": {{\n      {string.Join(",\n      ", values)}\n    }}";
    }
}
