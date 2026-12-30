// 261229_code
// 261229_documentation
namespace Shvlchck.Effects;

/// <summary>What a kind of sound uses. The checker, SFXEDTR and the tests ask it, so that they never disagree.</summary>
internal sealed class SoundRules
{
    /// <summary>A tune with more notes than this is music.</summary>
    public const int MostNotes = 16;

    /// <summary>These mean something in every kind.</summary>
    private static readonly string[] always = ["kind", "volume", "strength", "size", "low", "high"];

    private static readonly SoundGround[] stepGrounds =
    [
        SoundGround.Grass, SoundGround.Leaves, SoundGround.Stone, SoundGround.Wood, SoundGround.Gravel, SoundGround.Sand, SoundGround.Mud,
        SoundGround.Snow, SoundGround.Metal, SoundGround.Water,
    ];

    private static readonly Dictionary<SoundKind, SoundRules> all = new()
    {
        [SoundKind.Rain] = new(["grains", "rush", "gusts", "width"])
        {
            Grounds =
            [
                SoundGround.Leaves, SoundGround.Grass, SoundGround.Stone, SoundGround.Wood, SoundGround.Metal, SoundGround.Cloth,
                SoundGround.Water,
            ],
        },
        [SoundKind.Wind] = new(["tone", "pitch", "gusts", "width"]) { Grounds = [SoundGround.Leaves, SoundGround.Grass] },
        [SoundKind.Stream] = new(["grains", "rush", "gusts", "width"]),
        [SoundKind.Waves] = new(["seconds", "grains", "rush", "gusts", "width"]),
        [SoundKind.Drops] = new(["grains", "pitch", "gusts", "width"]),
        [SoundKind.Fire] = new(["grains", "rush", "gusts", "width"]),
        [SoundKind.Buzz] = new(["rush", "tone", "pitch", "gusts"]),
        [SoundKind.Motor] = new(["rush", "tone", "pitch", "gusts", "width"]),
        [SoundKind.Thunder] = new(["seconds", "distance", "width", "variety"]),
        [SoundKind.Blast] = new(["seconds", "distance", "grains", "width", "variety"]),
        [SoundKind.Rocket] = new(["seconds", "distance", "grains", "rush", "tone", "pitch", "rise", "variety"]),
        [SoundKind.Step] = new(["grains", "variety"]) { Grounds = stepGrounds, NeedsGround = true },
        [SoundKind.Hit] = new(["seconds", "grains", "tone", "pitch", "variety"])
        {
            Grounds = [.. stepGrounds, SoundGround.Cloth, SoundGround.Glass],
            NeedsGround = true,
        },
        [SoundKind.Swing] = new(["seconds", "tone", "pitch", "rise", "variety"]),
        [SoundKind.Magic] = new(["seconds", "grains", "rush", "tone", "pitch", "rise", "notes", "width", "variety"]),
        [SoundKind.Reward] = new(["seconds", "grains", "tone", "pitch", "notes", "width", "variety"]),
    };

    private readonly HashSet<string> values;

    private SoundRules(string[] ownValues)
    {
        values = [.. always, .. ownValues];
    }

    /// <summary>Gets what the sound can be made on, or nothing when that means nothing to it.</summary>
    public IReadOnlyList<SoundGround> Grounds { get; private init; } = [];

    /// <summary>Gets whether it is silent without a ground.</summary>
    public bool NeedsGround { get; private init; }

    public static SoundRules Get(SoundKind kind)
    {
        return all[kind];
    }

    /// <summary>Whether a sound goes on until the game stops it.</summary>
    public static bool GoesOn(SoundKind kind)
    {
        return kind <= SoundKind.Motor;
    }

    /// <summary>Finds the kinds of sound that use a value.</summary>
    /// <param name="value">Its name in a file, such as <c>notes</c>.</param>
    public static IEnumerable<SoundKind> FindKinds(string value)
    {
        return Enum.GetValues<SoundKind>().Where(kind => all[kind].Uses(value));
    }

    /// <summary>Whether a value changes something in this kind of sound.</summary>
    /// <param name="value">Its name in a file, such as <c>notes</c>.</param>
    public bool Uses(string value)
    {
        return value == "ground" ? Grounds.Count > 0 : values.Contains(value);
    }
}
