// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>
/// The values of a sound that is made while it plays, in the file of an effect. <c>SoundRecipe</c> of the library
/// <c>Shvlchck.SoundMaking</c> uses them.
/// </summary>
/// <remarks>Each value means the same in every kind of sound. <see cref="SoundRules"/> knows which kind uses which values.</remarks>
public sealed record SoundValues
{
    private const float LowestTone = 20f;
    private const float HighestTone = 20_000f;

    /// <summary>Gets what is heard.</summary>
    [DataValue("What is heard. These go on until the game stops them: 'rain', 'wind', 'stream', 'waves', 'drops' that fall into water, 'fire', the 'buzz' of an insect, and a 'motor'. These play once: 'thunder', 'blast', 'rocket', 'step', 'hit', 'swing', 'magic' and 'reward'.")]
    public required SoundKind Kind { get; init; }

    /// <summary>Gets what the sound is made on, or null for the usual one.</summary>
    [DataValue("What rain falls on, a foot steps on, something hits, or wind blows through. Rain has leaves, grass, stone, wood, metal, cloth and water, and without this value it falls on earth. A step has grass, leaves, stone, wood, gravel, sand, mud, snow, metal and water, and a hit has these, cloth and glass. Both need it. Wind has leaves and grass, and without this value it is only air.")]
    public SoundGround? Ground { get; init; }

    /// <summary>Gets how loud it is, or null for 1.</summary>
    [DataValue("How loud it is, from 0 for silent to 1, which also counts without this value. It changes nothing else.", Minimum = 0, Maximum = 1)]
    public float? Volume { get; init; }

    /// <summary>Gets how much of it there is, or null for the usual.</summary>
    [DataValue("How much of it there is: from single drops to a roar, from a light breeze to a storm, from embers to a blaze, or how hard something hits. 0 is hardly anything, and 1 the most. It changes how it sounds, not only how loud it is, and a game can change it while it plays. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? Strength { get; init; }

    /// <summary>Gets how large that is what makes the sound, or null for 1.</summary>
    [DataValue("How large or heavy that is what makes the sound: the drops, the waves, the fire, the person or the thing. Larger things sound deeper. Without it, this is 1, which is the usual size.", Minimum = 0.1, Maximum = 10)]
    public float? Size { get; init; }

    /// <summary>Gets how long it takes, or null for the usual of its kind.</summary>
    [DataValue("How long it takes, in seconds: the whole sound for one that plays once, and from one wave to the next for 'waves'. Without it, each kind has its usual time.", Minimum = 0.05, Maximum = 60)]
    public float? Seconds { get; init; }

    /// <summary>Gets how far away it is, or null for the usual of its kind.</summary>
    [DataValue("How far away it happens, in meters. Far away, high tones are lost, and thunder and blasts get longer and softer. Without it, thunder is 1000 away, and a blast and a rocket 30.", Minimum = 1, Maximum = 20000)]
    public float? Distance { get; init; }

    /// <summary>Gets about how many single sounds are in one second, or null for the usual of its kind.</summary>
    [DataValue("About how many single small sounds there are in one second at full 'strength': drops, bubbles, crackles, crumbs under a foot, splinters or sparkles. Without it, each kind has its usual number.", Minimum = 0, Maximum = 2000)]
    public float? Grains { get; init; }

    /// <summary>Gets how much even rushing there is, or null for 0.5.</summary>
    [DataValue("How much even rushing there is behind the single sounds, such as many drops far away, the hiss of a fire, the tires of a car or the air in a spell. 0 is none. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Rush { get; init; }

    /// <summary>Gets the lowest tones that are left, or null for all.</summary>
    [DataValue("Tones that are lower than this get softer, in hertz. Take 200 or more for something thin, such as a small radio. Without it, all low tones stay.", Minimum = LowestTone, Maximum = HighestTone)]
    public float? Low { get; init; }

    /// <summary>Gets the highest tones that are left, or null for all.</summary>
    [DataValue("Tones that are higher than this get softer, in hertz. 1000 sounds dull, as from another room. Without it, all high tones stay.", Minimum = LowestTone, Maximum = HighestTone)]
    public float? High { get; init; }

    /// <summary>Gets how clearly one hears a single tone, or null for the usual of its kind.</summary>
    [DataValue("How clearly one hears a single tone in it: the howl of wind, the whistle of a rocket or a blade, how sharp a buzz is, how clearly a motor beats, or how long a thing rings. 0 is none, and 1 the most. Without it, each kind has its usual amount.", Minimum = 0, Maximum = 1)]
    public float? Tone { get; init; }

    /// <summary>Gets how high that tone is, or null for the usual of its kind.</summary>
    [DataValue("How high that tone is, in hertz. 440 is the A in the middle of a piano, and twice as much is an octave higher. For 'rocket', 'magic' and 'reward', it is where the sound begins. For 'buzz', it is how often the wings beat, and for 'motor' how often it fires. Without it, each kind has its usual height.", Minimum = LowestTone, Maximum = 8000)]
    public float? Pitch { get; init; }

    /// <summary>Gets by how much the tone rises until the end, or null for the usual of its kind.</summary>
    [DataValue("By how much the tone rises until the end, in half tones. 12 is an octave, and less than 0 lets it fall. Without it, a rocket rises by 14, and a swing and a spell do not.", Minimum = -48, Maximum = 48)]
    public float? Rise { get; init; }

    /// <summary>Gets the notes, or null for the usual of its kind.</summary>
    [DataValue("The notes one after another, in half tones above 'pitch', such as [0, 4, 7, 12]. A reward plays them as a tune, and a spell lets them flow into each other. It can have up to 16.", Minimum = -36, Maximum = 48)]
    public IReadOnlyList<float>? Notes { get; init; }

    /// <summary>Gets how much it comes and goes, or null for the usual of its kind.</summary>
    [DataValue("How much it gets stronger and weaker by itself, as in gusts of wind. 0 is always the same, and 1 lets it almost stop now and then. Without it, each kind has its usual amount.", Minimum = 0, Maximum = 1)]
    public float? Gusts { get; init; }

    /// <summary>Gets how wide it is from left to right, or null for the usual of its kind.</summary>
    [DataValue("How wide it is. 0 comes from one point, and 1 from everywhere between left and right. Without it, each kind has its usual width.", Minimum = 0, Maximum = 1)]
    public float? Width { get; init; }

    /// <summary>Gets how different it is each time, or null for 0.5.</summary>
    [DataValue("How different it is each time it plays. 0 is almost the same, and 1 very different. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Variety { get; init; }
}

/// <summary>What is heard. The kinds up to <see cref="Motor"/> go on until the game stops them.</summary>
[JsonConverter(typeof(DataEnumConverter<SoundKind>))]
public enum SoundKind
{
    /// <summary>Rain, from single drops to a roar.</summary>
    Rain,

    /// <summary>Wind, which can howl and rustle.</summary>
    Wind,

    /// <summary>Water that runs, from a trickle to rapids.</summary>
    Stream,

    /// <summary>Waves on a beach.</summary>
    Waves,

    /// <summary>Drops that fall into water.</summary>
    Drops,

    /// <summary>A fire with its crackles.</summary>
    Fire,

    /// <summary>An insect that flies, such as a bee.</summary>
    Buzz,

    /// <summary>A motor with its tires, such as a car.</summary>
    Motor,

    /// <summary>Thunder, near or far.</summary>
    Thunder,

    /// <summary>An explosion.</summary>
    Blast,

    /// <summary>A rocket that whistles on its way up.</summary>
    Rocket,

    /// <summary>One step of a person.</summary>
    Step,

    /// <summary>One thing that hits another one.</summary>
    Hit,

    /// <summary>Something that swings through the air.</summary>
    Swing,

    /// <summary>A spell.</summary>
    Magic,

    /// <summary>A few notes that say well done.</summary>
    Reward,
}

/// <summary>What rain falls on, a foot steps on, something hits, or wind blows through.</summary>
[JsonConverter(typeof(DataEnumConverter<SoundGround>))]
public enum SoundGround
{
    /// <summary>Leaves on a tree or on the ground.</summary>
    Leaves,

    /// <summary>Grass.</summary>
    Grass,

    /// <summary>Stone, a street or tiles.</summary>
    Stone,

    /// <summary>Wood, such as boards.</summary>
    Wood,

    /// <summary>Metal, such as a tin roof or a grating.</summary>
    Metal,

    /// <summary>Cloth, such as a tent, an umbrella or a jacket.</summary>
    Cloth,

    /// <summary>Water, such as a puddle or a lake.</summary>
    Water,

    /// <summary>Small stones.</summary>
    Gravel,

    /// <summary>Dry sand.</summary>
    Sand,

    /// <summary>Wet earth.</summary>
    Mud,

    /// <summary>Snow.</summary>
    Snow,

    /// <summary>Glass.</summary>
    Glass,
}
