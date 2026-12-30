// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>Reads a filter for sounds from the file of an effect, such as an old radio that was made in SFXEDTR.</summary>
public static class FilterReader
{
    /// <summary>Reads a filter from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="name">The name of the file, such as <c>effects/old-radio.json</c>.</param>
    /// <returns>The filter, with the controls of the file used. Give it to a <see cref="SoundPlace"/> or to all sounds.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or has no filter.
    /// </exception>
    public static SoundFilter Read(GameData data, string name)
    {
        EffectFile file = EffectReader.Read(data, name, style: null);
        return file.Filter is FilterValues filter
            ? FilterMaker.Create(filter)
            : throw new ShvlchckException(
                DataErrorCodes.MistakeInFile,
                $"{data.Describe(name)}: This effect has no filter. Add 'filter' to the file, or do not read it as a filter.");
    }
}
