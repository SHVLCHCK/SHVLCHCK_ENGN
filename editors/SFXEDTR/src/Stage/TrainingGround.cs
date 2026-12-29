// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The pictures and effects of the figure that hits a post. All views share them.</summary>
internal sealed class TrainingGround
{
    private readonly GameData data;
    private readonly Dictionary<(string Name, ArtStyle Style), Effect?> effects = [];

    public TrainingGround(TrainingEntry entry, GameData data, GraphicsDevice graphics)
    {
        // Large enough for a word that fills a part of the view, because letters are painted from the font only once.
        const int LetterHeight = 96;
        this.data = data;
        Entry = entry;
        Places = data.Read(WeaponPlacesFile.FileName, WeaponPlacesFile.Format).Weapons;
        Fighter = AnimationSheet.Load(data, "animations/fighter.json", [.. entry.Weapons.Select(weapon => weapon.Motion)]);
        FighterPicture = new AnimationPicture(Fighter, graphics);
        Walker = AnimationSheet.Load(data, "animations/heroine.json", "stand-right", "stand-left", "walk-right", "walk-left", "walk-up", "walk-down");
        WalkerPicture = new AnimationPicture(Walker, graphics);
        Words = Font.LoadTrueType(data, "fonts/roboto-bold.ttf", LetterHeight, graphics);
    }

    public TrainingEntry Entry { get; }

    /// <summary>Where each weapon is in each picture.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<float>>> Places { get; }

    public AnimationSheet Fighter { get; }

    public AnimationPicture FighterPicture { get; }

    /// <summary>The same figure, which walks.</summary>
    public AnimationSheet Walker { get; }

    public AnimationPicture WalkerPicture { get; }

    /// <summary>The font of the words of effects.</summary>
    public Font Words { get; }

    /// <summary>Gives an effect of the library in a style, or null when its file is not there or has a mistake.</summary>
    public Effect? FindEffect(string? name, ArtStyle style)
    {
        if (name is null)
        {
            return null;
        }

        if (!effects.TryGetValue((name, style), out Effect? effect))
        {
            effect = data.FileNames.Contains(name) ? Read(name, style) : null;
            effects.Add((name, style), effect);
        }

        return effect;
    }

    /// <summary>Reads the effects again when they are needed next, because a file could have changed.</summary>
    public void ForgetEffects()
    {
        effects.Clear();
    }

    private Effect? Read(string name, ArtStyle style)
    {
        try
        {
            return Effect.Read(data, name, style);
        }
        catch (ShvlchckException)
        {
            // The library already says what is wrong with it.
            return null;
        }
    }
}
