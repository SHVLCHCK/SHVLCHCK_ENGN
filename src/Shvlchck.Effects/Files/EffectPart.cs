// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>One part of an effect, such as its smoke. Lengths are in units of the world.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = KindName)]
[JsonDerivedType(typeof(ParticlesPart), "particles")]
[JsonDerivedType(typeof(PuffsPart), "puffs")]
[JsonDerivedType(typeof(PiecesPart), "pieces")]
[JsonDerivedType(typeof(RibbonPart), "ribbon")]
[JsonDerivedType(typeof(ShapePart), "shape")]
[JsonDerivedType(typeof(LampPart), "lamp")]
[JsonDerivedType(typeof(FeelPart), "feel")]
[JsonDerivedType(typeof(SoundPart), "sound")]
[JsonDerivedType(typeof(BendPart), "bend")]
[JsonDerivedType(typeof(WordPart), "word")]
[JsonDerivedType(typeof(MarkPart), "mark")]
[JsonDerivedType(typeof(LookPart), "look")]
[JsonDerivedType(typeof(BeamPart), "beam")]
public abstract record EffectPart
{
    internal const string KindName = "kind";

    private protected EffectPart()
    {
    }

    /// <summary>Gets the name by which controls and other parts find it.</summary>
    [DataValue("The name by which controls and other parts find it. No other part has the same.", Pattern = EffectFile.NamePattern, PatternMeaning = EffectFile.NameMeaning)]
    public required string Id { get; init; }

    /// <summary>Gets when it starts, in seconds, or null for at once.</summary>
    [DataValue("When it starts, in seconds from the beginning of the effect, or from the moment that 'startWith' or 'startAfter' names. Without it, it starts then at once.", Minimum = 0, Maximum = 600)]
    public Amount? Start { get; init; }

    /// <summary>Gets the part with whose beginning its time starts, or null.</summary>
    [DataValue("The id of another part. 'start' then counts from the beginning of that part.")]
    public string? StartWith { get; init; }

    /// <summary>Gets the part with whose end its time starts, or null.</summary>
    [DataValue("The id of another part. 'start' then counts from the end of that part, when nothing of it is left. A part without an end ends when the game ends the effect.")]
    public string? StartAfter { get; init; }

    /// <summary>Gets how far to the right of the effect's place it is, or null for not at all.</summary>
    [DataValue("How far to the right of the place of the effect it is. Below 0 it is to the left.", Minimum = -1000, Maximum = 1000)]
    public float? Right { get; init; }

    /// <summary>Gets how far above the effect's place it is, or null for not at all.</summary>
    [DataValue("How far above the place of the effect it is. Below 0 it is below.", Minimum = -1000, Maximum = 1000)]
    public float? Up { get; init; }

    /// <summary>Gets whether it is at the other end of the beam, or null for no.</summary>
    [DataValue("Whether it is where the beam of the effect ends, and not at the place of the effect.")]
    public bool? AtEnd { get; init; }

    /// <summary>Gets whether it begins each time the game says that something hit the effect, or null for no.</summary>
    [DataValue("Whether it begins each time the game says that something hit the effect, such as a shield, and at that place. It does not begin by itself then.")]
    public bool? OnHit { get; init; }

    /// <summary>Gets how important it is when very many effects run at once, or null for the usual importance of its kind.</summary>
    [DataValue("What is left out first when very many effects run at once: 'low' goes first and 'high' last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high.")]
    public PartImportance? Importance { get; init; }

    /// <summary>Gets whether it is switched off, or null for no.</summary>
    [DataValue("Whether it is switched off. Then nothing of it is seen, heard or felt, and nothing bursts out of it. Parts that wait for it still begin at the same moment.")]
    public bool? IsOff { get; init; }

    /// <summary>How important this kind is when its file says nothing.</summary>
    internal virtual PartImportance UsualImportance => PartImportance.Medium;

    /// <summary>Gives the names of its colors with the names of the values that use them. A color that it does not use is null.</summary>
    internal abstract IEnumerable<(string ValueName, string? Color)> GetColorNames();

    /// <summary>Gives its values that can have a curve, with their names.</summary>
    internal virtual IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [];
    }
}

/// <summary>Many things that fly, fall or float: <see cref="ParticlesPart"/>, <see cref="PuffsPart"/> or <see cref="PiecesPart"/>.</summary>
/// <remarks>Each of them chooses its own number from a range. A curve goes on while one of them gets older.</remarks>
public abstract record FlyingPart : EffectPart
{
    private protected FlyingPart()
    {
    }

    /// <summary>Gets the name of the color.</summary>
    [DataValue("The name of the color. For puffs, it is that of the smoke.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color of about every second one, or null.</summary>
    [DataValue("The name of a second color, which about half of them have.")]
    public string? OtherColor { get; init; }

    /// <summary>Gets the name of the color to which all of them change, or null.</summary>
    [DataValue("The name of the color to which they change until they are gone.")]
    public string? EndColor { get; init; }

    /// <summary>Gets how many begin, or null for a stream.</summary>
    [DataValue("How many there are. They begin all at once, or one after the other when there is 'seconds'. A part has either this or 'perSecond'.", Minimum = 0, Maximum = 1000)]
    public Amount? Count { get; init; }

    /// <summary>Gets how many begin in each second, or null when they are counted.</summary>
    [DataValue("How many begin in each second. A curve goes on for 'seconds'.", Minimum = 0, Maximum = 2000, CanUseCurve = true)]
    public Amount? PerSecond { get; init; }

    /// <summary>Gets for how long new ones begin, in seconds, or null.</summary>
    [DataValue("For how long new ones begin, in seconds. Without it, 'perSecond' goes on until the game ends the effect.", Minimum = 0.01, Maximum = 600)]
    public float? Seconds { get; init; }

    /// <summary>Gets how long each one is there, in seconds.</summary>
    [DataValue("How long each one is there, in seconds.", Minimum = 0.05, Maximum = 60)]
    public required Amount Life { get; init; }

    /// <summary>Gets how wide and high each one is.</summary>
    [DataValue("How wide and high each one is.", Minimum = 0, Maximum = 1000, CanUseCurve = true)]
    public required Amount Size { get; init; }

    /// <summary>Gets how solid each one is, or null for fully.</summary>
    [DataValue("How solid each one is. 0 cannot be seen, and 1 is solid, which also counts without this value.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Opacity { get; init; }

    /// <summary>Gets how far to each side they begin, or null for all at one place.</summary>
    [DataValue("How far from the place they begin, to every side along the ground.", Minimum = 0, Maximum = 1000)]
    public Amount? Spread { get; init; }

    /// <summary>Gets how much of the middle stays empty, or null for none.</summary>
    [DataValue("How much of the middle of 'spread' stays empty. 1 puts all of them at its edge, such as for a ring. Without it, they begin everywhere, and most of them near the middle.", Minimum = 0, Maximum = 1)]
    public float? Hollow { get; init; }

    /// <summary>Gets how far up they begin, or null for all at one height.</summary>
    [DataValue("How far above the place they begin. A range such as [-2, 2] fills the air around it.", Minimum = -1000, Maximum = 1000)]
    public Amount? SpreadUp { get; init; }

    /// <summary>Gets how fast they fly apart along the ground, or null for not at all.</summary>
    [DataValue("How fast they fly apart, to every side along the ground, in units each second.", Minimum = 0, Maximum = 1000)]
    public Amount? SidewaysSpeed { get; init; }

    /// <summary>Gets how fast they fly up, or null for not at all.</summary>
    [DataValue("How fast they fly up at first, in units each second. Below 0 they fly down.", Minimum = -1000, Maximum = 1000)]
    public Amount? UpwardSpeed { get; init; }

    /// <summary>Gets how fast they fly apart in every direction, or null for not at all.</summary>
    [DataValue("How fast they fly apart in every direction, also up and down, like the stars of a firework, in units each second.", Minimum = 0, Maximum = 1000)]
    public Amount? OutwardSpeed { get; init; }

    /// <summary>Gets how fast they fly in the direction of the effect, or null for not at all.</summary>
    [DataValue("How fast they fly in the direction that the game gives the effect, in units each second.", Minimum = -1000, Maximum = 1000)]
    public Amount? ForwardSpeed { get; init; }

    /// <summary>Gets how much faster they fall each second, or null for not at all.</summary>
    [DataValue("How strongly they are pulled down: how much faster they fall each second.", Minimum = 0, Maximum = 1000)]
    public Amount? Gravity { get; init; }

    /// <summary>Gets how fast they rise all the time, or null for not at all.</summary>
    [DataValue("How fast they rise all the time, such as warm smoke, in units each second. Below 0 they sink.", Minimum = -1000, Maximum = 1000)]
    public Amount? Rising { get; init; }

    /// <summary>Gets how fast they are blown to the right all the time, or null for not at all.</summary>
    [DataValue("How fast a wind of their own takes them to the right all the time, in units each second. Below 0 it is to the left.", Minimum = -1000, Maximum = 1000)]
    public Amount? Wind { get; init; }

    /// <summary>Gets how much of the wind of the game takes them along, or null for nothing.</summary>
    [DataValue("How much of the wind that the game gives takes them along. 1 is as fast as the wind.", Minimum = 0, Maximum = 2)]
    public Amount? FollowsWind { get; init; }

    /// <summary>Gets which part of their speed they lose each second, or null for none.</summary>
    [DataValue("Which part of their speed they lose each second, such as 2 for smoke.", Minimum = 0, Maximum = 100)]
    public Amount? Slowing { get; init; }

    /// <summary>Gets how far their way bends each second, in degrees, or null for straight ways.</summary>
    [DataValue("How far their way along the ground bends each second, in degrees, such as [-90, 90] for fireflies.", Minimum = -3600, Maximum = 3600)]
    public Amount? BendDegrees { get; init; }

    /// <summary>Gets how far they circle around the effect's place each second, in degrees, or null for not at all.</summary>
    [DataValue("How far they circle around the place each second, in degrees. In 3D and seen from above, they circle along the ground.", Minimum = -3600, Maximum = 3600)]
    public Amount? CircleDegrees { get; init; }

    /// <summary>Gets how fast their circle gets wider, or null for not at all.</summary>
    [DataValue("How fast the circle gets wider in which they fly around the place, in units each second, such as for a whirlwind that opens toward the top. Below 0 it gets narrower. It needs 'circleDegrees'.", Minimum = -1000, Maximum = 1000)]
    public Amount? CircleWidening { get; init; }

    /// <summary>Gets how strongly they are pulled to the effect's place, or null for not at all.</summary>
    [DataValue("How strongly they are pulled to the place: how much faster they fly there each second. Below 0 they are pushed away.", Minimum = -1000, Maximum = 1000)]
    public Amount? Pull { get; init; }

    /// <summary>Gets how far they turn each second, in degrees, or null when they stand straight.</summary>
    [DataValue("How far they turn each second, in degrees, such as [-180, 180]. Without it they stand straight.", Minimum = -3600, Maximum = 3600)]
    public Amount? TurnDegrees { get; init; }

    /// <summary>Gets how far below the effect's place they land, or null when they fall on.</summary>
    [DataValue("How far below the place of the effect the ground is. They land there and stay, or jump up again with 'bounce'. Without it they fall on.", Minimum = 0, Maximum = 1000)]
    public float? GroundBelow { get; init; }

    /// <summary>Gets how much of their speed they keep when they hit the ground, or null for nothing.</summary>
    [DataValue("How much of their speed they keep when they hit the ground, so that they jump up again. It needs 'groundBelow'.", Minimum = 0, Maximum = 1)]
    public Amount? Bounce { get; init; }

    /// <summary>Gets the parts into which each of them bursts, or null.</summary>
    [DataValue("The ids of the parts that begin where one of these is when it bursts, such as the sparks of a rocket. Those parts do not begin by themselves. Each can wait a moment with 'start'.")]
    public IReadOnlyList<string>? BurstInto { get; init; }

    /// <summary>Gets after how many seconds each of them bursts, or null for when its time is over.</summary>
    [DataValue("After how many seconds each of them bursts. Without it, they burst when their time is over.", Minimum = 0, Maximum = 60)]
    public Amount? BurstAfter { get; init; }

    /// <summary>Gets after which part of their time they set out to where the effect ends, or null when they never go there.</summary>
    [DataValue("After which part of its life each one leaves its own way and flies to where the effect ends, which the game gives, such as a coin to its counter. It gets there just before its time is over. 0 sets out at once, and 0.4 after two fifths.", Minimum = 0, Maximum = 0.9)]
    public float? FliesToEnd { get; init; }

    /// <summary>Gets whether they move along with the effect, or null for no.</summary>
    [DataValue("Whether they move along when the game moves the effect. Without it, they stay behind where they began.")]
    public bool? MovesAlong { get; init; }

    /// <summary>Gets how bright they are by themselves, or null for not at all.</summary>
    [DataValue("How much of their brightness they keep in the dark. 1 is as bright as by day, and without it they are as dark as the world. More than 1 is brighter than white, which only a game with bright light can show.", Minimum = 0, Maximum = 100)]
    public float? Shine { get; init; }

    /// <summary>Gets how strong the soft light around each one is, or null for none.</summary>
    [DataValue("How strong the soft light around each one is, in a game with effects of light.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }

    /// <summary>Gets whether the light of a 3D world falls on them, or null for the usual of the kind.</summary>
    [DataValue("Whether the sun, its shadows and the lamps of a 3D world fall on them, such as for smoke and dust. Without it, puffs and pieces take that light, and particles always have their own colors there.")]
    public bool? IsLit { get; init; }

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("otherColor", OtherColor), ("endColor", EndColor)];
    }

    internal override IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [("perSecond", PerSecond), ("size", Size), ("opacity", Opacity)];
    }
}

/// <summary>Many small flat pictures, such as sparks, dust or leaves.</summary>
public sealed record ParticlesPart : FlyingPart
{
    /// <summary>Gets what each one looks like.</summary>
    [DataValue("What each one looks like. The art style decides about its edges.")]
    public required ParticlePicture Picture { get; init; }
}

/// <summary>
/// A light on everything around the effect. A flat world needs <c>frame.UseEffects</c> for it, and a 3D world <c>frame.UseLight</c>.
/// </summary>
public sealed record LampPart : EffectPart
{
    internal override PartImportance UsualImportance => PartImportance.Low;

    /// <summary>Gets the name of the color.</summary>
    [DataValue("The name of the color.")]
    public required string Color { get; init; }

    /// <summary>Gets how much light there is in the middle.</summary>
    [DataValue("How much light there is in the middle. 1 is full light. In 3D, light gets weaker faster on its way, so a lamp there needs about 4. A curve goes on for 'seconds'.", Minimum = 0, Maximum = 10, CanUseCurve = true)]
    public required Amount Strength { get; init; }

    /// <summary>Gets how far the light reaches.</summary>
    [DataValue("How far the light reaches to each side. A curve goes on for 'seconds'.", Minimum = 0.01, Maximum = 1000, CanUseCurve = true)]
    public required Amount Reach { get; init; }

    /// <summary>Gets for how long it shines, in seconds, or null.</summary>
    [DataValue("For how long it shines, in seconds. Without it, it shines until the game ends the effect.", Minimum = 0.01, Maximum = 600)]
    public float? Seconds { get; init; }

    /// <summary>Gets how high the light is for its width, or null for a circle.</summary>
    [DataValue("How high the light is for its width. 1 is a circle, which also counts without this value, and 0.7 looks right on ground that is seen at a slant. It makes no difference in 3D.", Minimum = 0.1, Maximum = 10)]
    public float? HeightForWidth { get; init; }

    /// <summary>Gets how wide the bright spot is that shows the lamp itself, or null for a light without one.</summary>
    [DataValue("How wide the bright spot is that shows the lamp itself. Without it, only its light is seen.", Minimum = 0, Maximum = 1000)]
    public float? Spot { get; init; }

    /// <summary>Gets how strong the soft light around the spot is, or null for none.</summary>
    [DataValue("How strong the soft light around that spot is.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }

    /// <summary>Gets how much of the light can go away for a moment, or null for a steady light.</summary>
    [DataValue("How much of the light can go away for a moment, such as 0.25 for a flame. Without it the light is steady.", Minimum = 0, Maximum = 1)]
    public float? Flicker { get; init; }

    /// <summary>Gets how often a flickering light changes in one second, or null for 3.</summary>
    [DataValue("How often a flickering light changes in one second. Without it, this is 3.", Minimum = 0.1, Maximum = 5)]
    public float? ChangesPerSecond { get; init; }

    /// <summary>Gets how wide a cone of light is in 3D, in degrees, or null for a lamp that shines to all sides.</summary>
    [DataValue("How wide the cone of light is in 3D, from one side to the other, in degrees. Without it, the lamp shines to all sides, as it always does in 2D.", Minimum = 1, Maximum = 180)]
    public float? ConeDegrees { get; init; }

    /// <summary>Gets which part of the cone gets softly darker, or null for half of it.</summary>
    [DataValue("Which part of the cone gets softly darker toward its edge. 0 is a sharp edge, and 1 fades from the middle on. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? ConeSoftness { get; init; }

    /// <summary>Gets how far the cone is raised from straight down, in degrees, or null for 0.</summary>
    [DataValue("How far the cone is raised from straight down, in degrees. 0 shines down, which also counts without this value, 90 along the ground, and 180 up.", Minimum = 0, Maximum = 180)]
    public float? RaisedDegrees { get; init; }

    /// <summary>Gets which way a raised cone points, in degrees, or null for the direction that the game gives the effect.</summary>
    [DataValue("Which way a raised cone points, seen from above, in degrees. 0 is right, 90 away from the viewer, 180 left and 270 toward the viewer. Without it, it points in the direction that the game gives the effect, such as the front of a car.", Minimum = 0, Maximum = 360)]
    public float? AimDegrees { get; init; }

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color)];
    }

    internal override IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [("strength", Strength), ("reach", Reach)];
    }
}

/// <summary>What the player feels, such as a view that shakes, or a game that stands still for a moment. The game does it when the effect asks for it.</summary>
/// <remarks><see cref="EffectFeel"/> does all of it for a game.</remarks>
public sealed record FeelPart : EffectPart
{
    internal override PartImportance UsualImportance => PartImportance.High;

    /// <summary>Gets how far the view shakes at first, or null for not at all.</summary>
    [DataValue("How far the view shakes to each side at first. It gets weaker until 'seconds' are over.", Minimum = 0, Maximum = 100)]
    public Amount? Shake { get; init; }

    /// <summary>Gets how much of the picture the flash covers at first, or null for no flash.</summary>
    [DataValue("How much of the picture the flash covers at first. 1 hides it. It fades until 'seconds' are over.", Minimum = 0, Maximum = 1)]
    public Amount? Flash { get; init; }

    /// <summary>Gets the name of the color of the flash, or null for white.</summary>
    [DataValue("The name of the color of the flash. Without it, the flash is white.")]
    public string? Color { get; init; }

    /// <summary>Gets how long it takes, in seconds.</summary>
    [DataValue("How long it takes, in seconds. A freeze has a time of its own.", Minimum = 0.01, Maximum = 60)]
    public required float Seconds { get; init; }

    /// <summary>Gets for how long the game stands still, in seconds, or null for not at all.</summary>
    [DataValue("For how long the figures of the game stand still, in seconds, such as 0.08 for a heavy hit. Only the effects go on then. A hit feels stronger when the shake starts after it.", Minimum = 0, Maximum = 0.5)]
    public Amount? Freeze { get; init; }

    /// <summary>Gets how much larger the view gets at first, or null for not at all.</summary>
    [DataValue("How much larger the view gets at first, such as 0.05. It goes back until 'seconds' are over. Pixel art stays as it is, and so does the view for players who want calm effects.", Minimum = 0, Maximum = 0.5)]
    public Amount? Zoom { get; init; }

    /// <summary>Gets how much of the picture is only black and white, or null for nothing.</summary>
    [DataValue("How much of the picture is only black and white with hard edges until 'seconds' are over. 1 is all of it. It counts as a flash, and players who want calm effects never see it. Keep 'seconds' short, such as 0.08.", Minimum = 0, Maximum = 1)]
    public Amount? BlackAndWhite { get; init; }

    /// <summary>Gets whether black and white change places, or null for no.</summary>
    [DataValue("Whether black and white change places, so that what is bright gets black. It needs 'blackAndWhite'.")]
    public bool? IsSwapped { get; init; }

    /// <summary>Gets how strongly the slow motor of the gamepad runs, or null for not at all.</summary>
    [DataValue("How strongly the slow motor of the gamepad runs until 'seconds' are over, which is felt as a heavy shudder, such as 0.8 for a blow. Keep 'seconds' at 0.08 or more, or little is felt.", Minimum = 0, Maximum = 1)]
    public Amount? VibrateSlow { get; init; }

    /// <summary>Gets how strongly the quick motor of the gamepad runs, or null for not at all.</summary>
    [DataValue("The same for the quick motor, which is felt as a fine buzz, such as for metal.", Minimum = 0, Maximum = 1)]
    public Amount? VibrateQuick { get; init; }

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color)];
    }
}

/// <summary>A sound from a file of the game. The game plays it when the effect asks for it.</summary>
public sealed record SoundPart : EffectPart
{
    internal override PartImportance UsualImportance => PartImportance.High;

    /// <summary>Gets the file.</summary>
    [DataValue("The sound: a WAV file, or the file of an effect that is only heard, such as effects/sounds/far-thunder.json. When the effect is copied into a game, its sounds are copied too.", FileExtension = ".wav", OtherFileExtension = ".json")]
    public required string File { get; init; }

    /// <summary>Gets how loud it is, or null for 1.</summary>
    [DataValue("How loud it is. 1 is as in the file, which also counts without this value.", Minimum = 0, Maximum = 1)]
    public Amount? Volume { get; init; }

    /// <summary>Gets how high it sounds, or null for 1.</summary>
    [DataValue("How high and fast it sounds. 1 is as in the file, and 2 one octave higher.", Minimum = 0.25, Maximum = 4)]
    public Amount? Pitch { get; init; }

    /// <summary>Gets after how many seconds it plays again, or null for once.</summary>
    [DataValue("After how many seconds it plays again, again and again until the game ends the effect, such as [1.8, 2.6] for a fire that crackles. Without it, it plays once.", Minimum = 0.1, Maximum = 600)]
    public Amount? RepeatAfter { get; init; }

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [];
    }
}

/// <summary>A place where the picture behind the effect bends, such as in hot air or at the ring of a blast.</summary>
public sealed record BendPart : EffectPart
{
    internal override PartImportance UsualImportance => PartImportance.Low;

    /// <summary>Gets how it bends.</summary>
    [DataValue("How it bends: 'heat' swings and rises like the air above a fire, and 'ring' is a ring at the edge, like a lens. A ring that grows is a blast.")]
    public required BendForm Form { get; init; }

    /// <summary>Gets how far the picture moves where it bends the most.</summary>
    [DataValue("How far the picture moves where it bends the most. Below 0, a ring pulls it inward. A curve goes on for 'seconds'.", Minimum = -100, Maximum = 100, CanUseCurve = true)]
    public required Amount Strength { get; init; }

    /// <summary>Gets how wide it is.</summary>
    [DataValue("How wide it is. A curve goes on for 'seconds', such as 'swell' for a ring that runs outward.", Minimum = 0, Maximum = 1000, CanUseCurve = true)]
    public required Amount Size { get; init; }

    /// <summary>Gets how high it is for its width, or null for as high as wide.</summary>
    [DataValue("How high it is for its width. 1 is as high as wide, which also counts without this value.", Minimum = 0.1, Maximum = 10)]
    public float? HeightForWidth { get; init; }

    /// <summary>Gets for how long it bends, in seconds, or null.</summary>
    [DataValue("For how long it bends, in seconds. Without it, it bends until the game ends the effect.", Minimum = 0.01, Maximum = 600)]
    public float? Seconds { get; init; }

    /// <summary>Gets how wide the ring is, or null for 0.4.</summary>
    [DataValue("How wide the ring is, as a part of the way from its middle to its edge. Without it, this is 0.4.", Minimum = 0.01, Maximum = 1)]
    public float? RingWidth { get; init; }

    /// <summary>Gets how long the waves of heat are, or null for 0.5.</summary>
    [DataValue("How long the waves of heat are. Without it, this is 0.5.", Minimum = 0.01, Maximum = 100)]
    public float? WaveLength { get; init; }

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [];
    }

    internal override IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [("strength", Strength), ("size", Size)];
    }
}

/// <summary>How a part bends the picture behind it.</summary>
[JsonConverter(typeof(DataEnumConverter<BendForm>))]
public enum BendForm
{
    /// <summary>Waves that rise and swing to the sides.</summary>
    Heat,

    /// <summary>A ring at the edge.</summary>
    Ring,
}

/// <summary>What a particle looks like. The library paints all of them itself.</summary>
[JsonConverter(typeof(DataEnumConverter<ParticlePicture>))]
public enum ParticlePicture
{
    /// <summary>A round spot that is brightest in its middle, such as dust in the light.</summary>
    Glow,

    /// <summary>A round disk.</summary>
    Disk,

    /// <summary>A square.</summary>
    Square,

    /// <summary>A star with four points.</summary>
    Star,

    /// <summary>A leaf with a point at both ends.</summary>
    Leaf,

    /// <summary>A heart.</summary>
    Heart,
}

/// <summary>What is left out first when very many effects run at once.</summary>
[JsonConverter(typeof(DataEnumConverter<PartImportance>))]
public enum PartImportance
{
    /// <summary>It goes first, such as smoke.</summary>
    Low,

    /// <summary>It goes when everything of low importance is gone.</summary>
    Medium,

    /// <summary>It goes last, such as the flash that shows a hit.</summary>
    High,
}
