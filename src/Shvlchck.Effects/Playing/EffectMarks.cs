// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>The marks from the file of an effect, such as footprints in snow or a trace in the grass.</summary>
/// <remarks>
/// A game has one <see cref="GroundMemory"/> for its world. Call <see cref="SetUp"/> with it once, and then <see cref="Press"/> or
/// <see cref="Stir"/> where something goes. The rest of the file is read with its own class, such as <see cref="EffectSurface"/>.
/// </remarks>
public sealed class EffectMarks
{
    /// <summary>A shoe is this many times as long as it is wide.</summary>
    private const float LengthOfFoot = 2.6f;
    private const float UsualDepth = 0.05f;
    private const float UsualEdge = 0.35f;
    private const float UsualSecondsInFog = 6f;
    private const float Least = 0.001f;

    private readonly bool isInGround;
    private readonly bool isInGrass;
    private readonly float edge;
    private readonly float flatness;
    private readonly float? seconds;

    internal EffectMarks(EffectFile file)
    {
        MarksValues values = file.Marks!;
        Name = file.Name;
        Shape = values.Shape;
        Width = MathF.Max(values.Width, Least);
        isInGround = file.Material is not null || file.Weather is not null;
        isInGrass = file.Grass is not null;
        IsInFog = file.Sky is not null;
        Depth = isInGround ? MathF.Max(values.Depth ?? UsualDepth, 0f) : 0f;
        edge = Math.Clamp(values.Edge ?? UsualEdge, 0f, 1f);
        flatness = Math.Clamp(values.Flatness ?? 1f, 0f, 1f);
        seconds = values.Seconds is float time ? MathF.Max(time, Least) : null;
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets what leaves the marks.</summary>
    public MarkShape Shape { get; }

    /// <summary>Gets how wide a mark is.</summary>
    public float Width { get; }

    /// <summary>Gets how deep a mark is, which is 0 in grass and in fog.</summary>
    public float Depth { get; }

    /// <summary>Gets whether they are in the fog, so that a game calls <see cref="Stir"/> and not <see cref="Press"/>.</summary>
    public bool IsInFog { get; }

    /// <summary>Reads the marks from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/footprints-in-snow.json</c>.</param>
    /// <returns>The marks.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or has no marks.
    /// </exception>
    public static EffectMarks Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);
        return file.Marks is null ? throw EffectFamilies.CreateError(data, fileName, file) : new EffectMarks(file);
    }

    /// <summary>Tells a memory how long these marks stay, and how deep and how high they are at most.</summary>
    /// <remarks>
    /// It changes only what belongs to these marks. A game with footprints in snow, a meadow and fog can set up the same memory with a file for each
    /// of them.
    /// </remarks>
    /// <param name="memory">The memory of the game.</param>
    public void SetUp(GroundMemory memory)
    {
        ArgumentNullException.ThrowIfNull(memory);

        if (isInGround)
        {
            memory.MostDepth = MathF.Max(Depth, Least);
            memory.Edge = edge;
            memory.SecondsToFill = seconds;
        }

        if (isInGrass)
        {
            memory.SecondsToRise = seconds;
        }

        if (IsInFog)
        {
            memory.SecondsToClose = seconds ?? UsualSecondsInFog;
        }
    }

    /// <summary>Leaves a mark where something goes. For a foot, that is once for each step, and for the others in each step of the game.</summary>
    /// <param name="memory">The memory of the game.</param>
    /// <param name="from">The X and Z where the way begins. A foot points from here to <paramref name="to"/>.</param>
    /// <param name="to">The X and Z where the way ends. A foot stands here.</param>
    /// <param name="isLeft">Whether it is the left foot. For the others, it makes no difference.</param>
    /// <param name="rolled">How far a wheel had rolled in all at the first place, so that its tread goes on evenly.</param>
    public void Press(GroundMemory memory, Vector2 from, Vector2 to, bool isLeft = false, float rolled = 0f)
    {
        ArgumentNullException.ThrowIfNull(memory);
        GroundPress press = Shape switch
        {
            MarkShape.Foot => GroundPress.Foot(to, to - from, Width * LengthOfFoot, isLeft),
            MarkShape.Wheel => GroundPress.Wheel(from, to, Width, rolled),
            _ => GroundPress.Round(from, to, Width / 2f),
        };
        memory.Press(press with { Depth = Depth, Flattens = flatness });
    }

    /// <summary>Opens the fog where somebody goes. Call it in every step of the game.</summary>
    /// <param name="memory">The memory of the game.</param>
    /// <param name="place">The X and Z of where they are.</param>
    /// <param name="velocity">How fast they go along X and Z, in units for each second.</param>
    public void Stir(GroundMemory memory, Vector2 place, Vector2 velocity)
    {
        ArgumentNullException.ThrowIfNull(memory);
        memory.Stir(place, velocity, Width / 2f);
    }
}
