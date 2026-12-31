// 261230_code
// 261230_documentation
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What somebody looks for in the library.</summary>
internal sealed record LibraryFilter
{
    /// <summary>Whether only effects are found that are only heard. Without it, only those are found that can be seen.</summary>
    public bool OnlyHeard { get; init; }

    public string Words { get; init; } = "";

    public EffectTheme? Theme { get; init; }

    public EffectWorld? World { get; init; }

    public ArtStyleName? Style { get; init; }

    public bool OnlyOwn { get; init; }

    public bool OnlyFavorites { get; init; }

    /// <summary>Only what this game has a copy of, or null for all.</summary>
    public GameEffects? Game { get; init; }

    /// <summary>Gives a card for each group in which something fits, in the order of the themes.</summary>
    public IReadOnlyList<EffectCard> FindCards(EffectLibrary library)
    {
        return
        [
            .. library.Effects.Where(effect => Fits(effect, library))
                .GroupBy(effect => (effect.File.Theme, effect.File.Group))
                .OrderBy(group => group.Key.Theme)
                .ThenBy(group => group.Key.Group, StringComparer.CurrentCultureIgnoreCase)
                .Select(group => new EffectCard(group.Key.Group, [.. group.OrderBy(effect => effect.File.Name, StringComparer.CurrentCultureIgnoreCase)])),
        ];
    }

    private bool Fits(ShelfEffect effect, EffectLibrary library)
    {
        return effect.File.IsOnlyHeard == OnlyHeard
            && (Theme is null || effect.File.Theme == Theme)
            && (World is not EffectWorld world || effect.File.Views.Contains(world))
            && (Style is null || effect.File.Style == Style)
            && (!OnlyOwn || library.Memory.Own.Contains(effect.Name))
            && (!OnlyFavorites || library.Memory.Favorites.Contains(effect.Name))
            && (Game is null || Game.Compare(effect, library.Read) != EffectCopy.None)
            && EffectShelf.Matches(effect, Words);
    }
}

/// <summary>A card of the library: a group with those of its versions that fit.</summary>
internal sealed record EffectCard(string Group, IReadOnlyList<ShelfEffect> Versions)
{
    /// <summary>The version that is on the picture and opens first: the one with the most in it, because it says most about the group.</summary>
    public ShelfEffect Cover { get; } = Versions.MaxBy(version => version.File.Parts?.Count ?? 0)!;

    /// <summary>Says how many versions there are. It is made once, because it is drawn all the time.</summary>
    public string CountText { get; } = Versions.Count == 1 ? Versions[0].File.Name : $"{Versions.Count} versions";
}
