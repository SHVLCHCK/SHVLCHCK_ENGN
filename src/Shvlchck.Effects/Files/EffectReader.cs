// 261230_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>Reads the file of an effect with everything that must be right about it.</summary>
internal static class EffectReader
{
    /// <summary>Reads a file from the data of a game.</summary>
    /// <param name="data">The data.</param>
    /// <param name="name">The name of the file.</param>
    /// <param name="style">The style in which it will be drawn, or null for the one that it was made for.</param>
    /// <returns>The effect in that style, with its controls used.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has mistakes. The message lists all of them.</exception>
    public static EffectFile Read(GameData data, string name, ArtStyleName? style)
    {
        ArgumentNullException.ThrowIfNull(data);

        return data.ReadChecked(() =>
        {
            // This finds mistakes in the values, and sounds that are missing.
            EffectFile file = data.Read(name, EffectFile.Format);
            return Read(data.ReadBytes(name), data.Describe(name), style ?? file.Style);
        });
    }

    /// <summary>Reads the contents of a file that fits its schema.</summary>
    public static EffectFile Read(byte[] contents, string displayName, ArtStyleName style)
    {
        IReadOnlyList<DataProblem> problems = EffectChecker.CheckMeaning(contents, displayName);
        return problems.Count > 0
            ? throw new ShvlchckException(DataErrorCodes.MistakeInFile, problems)
            : EffectText.Adjust(contents, style);
    }
}
