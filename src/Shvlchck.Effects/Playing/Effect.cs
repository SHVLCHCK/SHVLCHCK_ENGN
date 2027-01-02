// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>An effect made of parts, ready to be played by an <see cref="EffectPlayer"/>. Load it once, and start it as often as needed.</summary>
/// <remarks>
/// The other families do not play. Read them with <see cref="EffectMood.Load"/>, <see cref="EffectSky.Load"/>,
/// <see cref="EffectBrightLight.Load"/>, <see cref="EffectBlur.Load"/>, <see cref="EffectScreen.Load"/> or <see cref="EffectChange.Load"/>.
/// </remarks>
public sealed class Effect
{
    private const float UsualBeamReach = 6f;

    internal Effect(EffectFile file, ArtStyle style)
    {
        File = file;
        Style = style;
        Speed = file.Speed ?? 1f;
        Size = file.Size ?? 1f;
        Strength = file.Strength ?? 1f;
        IReadOnlyList<EffectPart> parts = file.Parts ?? throw new ArgumentException("The effect has no parts.", nameof(file));
        Order = [.. EffectTimes.Sort(parts)];
        Parts = [.. parts.Select(part => new ReadyPart(part, parts, file))];
        HasWords = Parts.Any(part => part.Word is not null && !part.IsOff);
        BeamReach = parts.OfType<BeamPart>().Select(part => part.Reach).FirstOrDefault() ?? UsualBeamReach;
        Importance = Parts.Select(part => part.ImportanceToTheEye).Max();
        float end = EffectTimes.FindLatestEnd(parts);
        Seconds = float.IsFinite(end) ? end / Speed : null;
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name => File.Name;

    /// <summary>Gets the style in which it is drawn.</summary>
    public ArtStyle Style { get; }

    /// <summary>Gets how long it takes at most until nothing of it is left, in seconds, or null when it goes on until the game ends it.</summary>
    public float? Seconds { get; }

    /// <summary>The values after the controls and the style changed them.</summary>
    internal EffectFile File { get; }

    internal float Speed { get; }

    internal float Size { get; }

    internal float Strength { get; }

    internal ReadyPart[] Parts { get; }

    /// <summary>Whether it needs a font.</summary>
    internal bool HasWords { get; }

    /// <summary>How long its beam is while the game does not say where it ends.</summary>
    internal float BeamReach { get; }

    /// <summary>How important its most important part is that can be seen.</summary>
    internal PartImportance Importance { get; }

    /// <summary>The places of the parts, so that each comes after the one that it waits for.</summary>
    internal int[] Order { get; }

    /// <summary>Reads an effect from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/heavy-hit.json</c>.</param>
    /// <param name="style">The style in which it is drawn, or null for the usual values of the one that it was made for.</param>
    /// <param name="variant">What is different in it this time, such as other colors for another element, or null.</param>
    /// <returns>The effect.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has mistakes, or when it belongs to another family, such as a mood. The message says what to do.
    /// </exception>
    public static Effect Load(GameData data, string fileName, ArtStyle? style = null, EffectVariant? variant = null)
    {
        EffectFile file = EffectReader.Read(data, fileName, style?.Name, variant);
        return file.Parts is null
            ? throw EffectFamilies.CreateError(data, fileName, file)
            : new Effect(file, style ?? ArtStyle.Get(file.Style));
    }
}

/// <summary>Says which class reads a file, when somebody used another one.</summary>
internal static class EffectFamilies
{
    /// <summary>Says which class is right, when a file is only for the other kind of view.</summary>
    public static void CheckView(GameData data, string name, EffectFile file, EffectWorld needed, string family, string otherReader)
    {
        if (!file.Views.Contains(needed))
        {
            string other = needed == EffectWorld.Flat ? "a world with depth" : "a flat view";
            throw new ShvlchckException(
                Core.Data.DataErrorCodes.MistakeInFile, $"{data.Describe(name)}: This is {family} for {other}. Load it with {otherReader}.Load.");
        }
    }

    public static ShvlchckException CreateError(GameData data, string name, EffectFile file)
    {
        (string family, string reader) = file switch
        {
            { Mood: not null } => ("a mood", nameof(EffectMood)),
            { Sky: not null } => ("a sky", nameof(EffectSky)),
            { BrightLight: not null } => ("a bright light", nameof(EffectBrightLight)),
            { Blur: not null } => ("a background blur", nameof(EffectBlur)),
            { Screen: not null } => ("a look of the screen", nameof(EffectScreen)),
            { Change: not null } => ("a change of scenes", nameof(EffectChange)),
            { Water: not null } => ("water", nameof(EffectWater)),
            { Material: not null } => ("a material", nameof(EffectSurface)),
            { Grass: not null } => ("the look of grass", nameof(EffectGrass)),
            { Weather: not null } => ("a weather", nameof(EffectWeather)),
            { Slime: not null } => ("slime", nameof(EffectSlime)),
            { Jelly: not null } => ("jelly", nameof(EffectJelly)),
            { Wind: not null, Parts: null } => ("a wind", nameof(EffectWind)),
            { Room: not null } => ("a room for sounds", "SoundRooms"),
            { Filter: not null, Sound: null } => ("a filter for sounds", "SoundFilters"),
            { IsOnlyHeard: true } => ("a sound", "SoundRecipe"),
            _ => ("an effect made of parts", nameof(Effect)),
        };
        return new ShvlchckException(
            Core.Data.DataErrorCodes.MistakeInFile, $"{data.Describe(name)}: This is {family}. Load it with {reader}.Load.");
    }
}
