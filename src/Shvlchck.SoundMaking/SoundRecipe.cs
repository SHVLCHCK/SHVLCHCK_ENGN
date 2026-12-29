// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>
/// What a sound is like that is made while it plays, such as rain or a step on gravel. Load it once, and give it to a
/// <see cref="SoundMaker"/> as often as needed.
/// </summary>
/// <remarks>
/// It is the section "sound" in the file of an effect. When the file also says what one sees, read that with its own class from the same
/// file, such as <see cref="EffectWeather.Read"/>.
/// </remarks>
public sealed class SoundRecipe
{
    internal SoundRecipe(string file, EffectFile effect)
    {
        File = file;
        Name = effect.Name;
        Settings = SoundSettings.Create(effect);
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets the name of the file. Tests find the sound under it in the list of played sounds.</summary>
    public string File { get; }

    /// <summary>Gets what is heard.</summary>
    public SoundKind Kind => Settings.Kind;

    /// <summary>
    /// Gets whether it goes on until the game stops it, as rain does. Then <see cref="SoundMaker.Start"/> plays it, and otherwise
    /// <see cref="SoundMaker.Play"/>.
    /// </summary>
    public bool GoesOn => SoundRules.GoesOn(Kind);

    internal SoundSettings Settings { get; }

    /// <summary>Reads a sound from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="name">The name of the file, such as <c>effects/downpour.json</c>.</param>
    /// <returns>The sound, with the controls of the file used.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or has no sound.
    /// </exception>
    public static SoundRecipe Read(GameData data, string name)
    {
        EffectFile file = EffectReader.Read(data, name, style: null);
        return file.Sound is not null
            ? new SoundRecipe(name, file)
            : throw new ShvlchckException(
                DataErrorCodes.MistakeInFile,
                $"{data.Describe(name)}: This effect has no sound that is made while it plays. Add 'sound' to the file, or do not read it "
                    + "as a sound.");
    }
}
