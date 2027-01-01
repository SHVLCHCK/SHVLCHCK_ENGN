// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Water from the file of an effect, with its time and its rings. One can draw many areas, such as all puddles of a yard.</summary>
/// <remarks>
/// Call <see cref="Step"/> once in every step, and <see cref="Draw"/> for each area in every picture, or <see cref="DrawSea"/> once for a sea.
/// For rings, call <see cref="AddRings"/> once and then <see cref="Touch"/> whenever something hits the water. To let things float, give
/// <see cref="FindPoint"/> to the library Shvlchck.Floating. For a flat view, there is <see cref="EffectSideWater"/>.
/// </remarks>
public sealed class EffectWater
{
    /// <summary>Nothing is less than this, so that a control at its lowest end cannot make something impossible.</summary>
    private const float Least = 0.001f;
    private const float SmallestMirror = 0.1f;

    private readonly float glitter;
    private readonly float lightPatterns;
    private readonly float flowSpeed;
    private readonly float ringSpeed;
    private readonly float ringHalfSeconds;
    private double seconds;
    private double previousSeconds;

    internal EffectWater(EffectFile file)
    {
        WaterValues values = file.Water!;
        WaterLook usual = new();
        float size = file.Size ?? 1f;
        float speed = file.Speed ?? 1f;
        Name = file.Name;
        Look = new WaterLook
        {
            DeepColor = file.Colors[values.DeepColor],
            ClearDistance = MathF.Max(values.ClearDistance, Least),
            Mirror = LimitToPart(values.Mirror ?? usual.Mirror),
            MirrorSize = Math.Clamp(values.MirrorSize ?? usual.MirrorSize, SmallestMirror, 1f),
            RippleStrength = LimitToPart(values.RippleStrength * (file.Strength ?? 1f)),
            RippleSize = MathF.Max((values.RippleSize ?? usual.RippleSize) * size, Least),
            RippleSpeed = (values.RippleSpeed ?? usual.RippleSpeed) * speed,
            Gusts = LimitToPart(values.Gusts ?? usual.Gusts),
            GustSize = MathF.Max((values.GustSize ?? usual.GustSize) * size, Least),
            Bending = LimitToPart(values.Bending ?? usual.Bending),
            ShoreDepth = values.ShoreDepth ?? usual.ShoreDepth,
            Foam = values.Foam ?? usual.Foam,
            FoamColor = values.FoamColor is null ? usual.FoamColor : file.Colors[values.FoamColor],
            CrestColor = values.CrestColor is null ? usual.CrestColor : file.Colors[values.CrestColor],
        };
        Waves = CreateWaves(values, size);
        IsRiver = values.FlowSpeed is not null;
        flowSpeed = (values.FlowSpeed ?? 0f) * speed;
        lightPatterns = LimitToPart(values.LightPatterns ?? 0f);
        glitter = values.Glitter ?? usual.Glitter;
        ringSpeed = MathF.Max((values.RingSpeed ?? 1.5f) * speed, Least);
        ringHalfSeconds = MathF.Max(values.RingHalfSeconds ?? 1.2f, Least);
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>
    /// Gets what the water looks like. A game can change it at any time, such as its ripples when wind comes up. Only the glitter and the light
    /// on the ground come from the file again for each picture.
    /// </summary>
    public WaterLook Look { get; }

    /// <summary>Gets the large waves, or null for water without them.</summary>
    public SeaWaves? Waves { get; }

    /// <summary>Gets whether it flows. Then it needs a <see cref="River"/>.</summary>
    public bool IsRiver { get; }

    /// <summary>Gets or sets how high the sea or still water is, for <see cref="DrawSea"/> and <see cref="FindPoint"/>.</summary>
    public float Height { get; set; }

    /// <summary>Gets or sets the way that the water flows, or null when it does not. The river gets the speed from the file.</summary>
    public River? River
    {
        get;
        set
        {
            field = value;

            if (value is not null)
            {
                value.Speed = flowSpeed;
            }
        }
    }

    /// <summary>Gets for how many seconds the water has moved in the last step.</summary>
    public float Seconds => (float)seconds;

    /// <summary>
    /// Gets or sets the rings, or null before <see cref="AddRings"/>. Rings from another water get the speed of this one, such as when a lake turns
    /// to mud.
    /// </summary>
    public WaterRings? Rings
    {
        get;
        set
        {
            field = value;

            if (value is not null)
            {
                value.Speed = ringSpeed;
                value.HalfSeconds = ringHalfSeconds;
            }
        }
    }

    /// <summary>Gets or sets whether it is calm: the glitter and the light on the ground keep only <see cref="CalmShare"/> of their strength.</summary>
    /// <remarks>
    /// Connect it to the same setting as <see cref="EffectPlayer.IsCalm"/>. Waves stay as high as they are, because things float on them.
    /// </remarks>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets how much is left of the glitter and of the light on the ground while it is calm, from 0 to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float CalmShare
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(CalmShare));
            field = value;
        }
    } = 0.2f;

    /// <summary>Reads water from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/mountain-lake.json</c>.</param>
    /// <returns>The water.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no water.
    /// </exception>
    public static EffectWater Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);

        if (file.Water is null)
        {
            throw EffectFamilies.CreateError(data, fileName, file);
        }

        EffectFamilies.CheckView(data, fileName, file, EffectWorld.Space, "water", nameof(EffectSideWater));
        return new EffectWater(file);
    }

    /// <summary>Says where the water is, so that rings can run on it. They are as fast and last as long as the file says.</summary>
    /// <param name="corner">The corner with the smallest X and Z, as X and Z of the world.</param>
    /// <param name="size">How far the rings can run along X and along Z, in units of the world.</param>
    /// <param name="cellSize">How large the cells are in which rings are worked out. Rings are smooth when they are at least six cells wide.</param>
    /// <param name="isWater">Says for the X and Z of a place whether there is water. Rings come back from everything else, such as rocks.</param>
    /// <returns>The rings.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when a size is not possible, or when there would be more than <see cref="WaterRings.MostCells"/> cells along one side.
    /// </exception>
    public WaterRings AddRings(Vector2 corner, Vector2 size, float cellSize, Func<Vector2, bool> isWater)
    {
        Rings = new WaterRings(corner, size, cellSize, isWater);
        return Rings;
    }

    /// <summary>Lets something hit the water, which starts a ring. Where there is no water, nothing happens.</summary>
    /// <param name="place">The X and Z of the place in the world.</param>
    /// <param name="radius">How wide the thing is, from its middle to its edge.</param>
    /// <param name="depth">How far it pushes the water down in its middle, in units of the world.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when nobody called <see cref="AddRings"/>.
    /// </exception>
    public void Touch(Vector2 place, float radius, float depth)
    {
        WaterRings rings = Rings ?? throw new InvalidOperationException(
            "This water does not know yet where rings can run. Call AddRings once before Touch.");
        rings.Touch(place, radius, depth);
    }

    /// <summary>Lets time go by for the ripples and the rings. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        previousSeconds = seconds;
        seconds += stepSeconds;
        Rings?.Step(stepSeconds);
    }

    /// <summary>Finds the water at a place, with its waves, its rings and the way that it flows. It is what the last step has left.</summary>
    /// <param name="place">The X and Z of the place in the world.</param>
    /// <returns>The water, or null beside a river. Still water and a sea are everywhere, so the game has to say where their shores are.</returns>
    public WaterPoint? FindPoint(Vector2 place)
    {
        WaterPoint? found = River is not null ? River.FindPoint(place) : Waves?.FindPoint(place, Seconds) ?? default(WaterPoint);

        if (found is not WaterPoint point)
        {
            return null;
        }

        float height = point.Height + (River is null ? Height : 0f) + (Rings?.GetHeight(place) ?? 0f);
        return point with { Height = height };
    }

    /// <summary>Goes to a moment at once, such as after a saved game, so that the ripples do not begin again.</summary>
    /// <param name="moment">For how many seconds the ripples have moved. The rings stay as they are.</param>
    public void GoTo(double moment)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(moment);
        seconds = moment;
        previousSeconds = moment;
    }

    /// <summary>Draws one area of the water. The picture needs a perspective camera.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="area">The outline of the water. All of its corners must have the same Y.</param>
    /// <param name="position">Where the center of the outline is.</param>
    /// <param name="layer">The draw layer.</param>
    public void Draw(Frame frame, Mesh area, Vector3 position = default, int layer = 0)
    {
        ArgumentNullException.ThrowIfNull(frame);
        UseCalm();
        frame.Draw(new Water(area, Look)
        {
            Position = position,
            Seconds = FindDrawnSeconds(frame),
            Rings = Rings,
            River = River,
            Layer = layer,
        });
    }

    /// <summary>Draws a sea that reaches the horizon on all sides, at <see cref="Height"/>. The picture needs a perspective camera.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="layer">The draw layer.</param>
    /// <exception cref="InvalidOperationException">Thrown when the file has no waves.</exception>
    public void DrawSea(Frame frame, int layer = 0)
    {
        ArgumentNullException.ThrowIfNull(frame);
        SeaWaves waves = Waves ?? throw new InvalidOperationException(
            $"The water \"{Name}\" has no large waves, so it is no sea. Write 'waveHeight' and 'waveLength' into its file, or call Draw with an area.");
        UseCalm();
        frame.Draw(new Sea(waves, Look) { Height = Height, Seconds = FindDrawnSeconds(frame), Rings = Rings, Layer = layer });
    }

    private void UseCalm()
    {
        float share = IsCalm ? CalmShare : 1f;
        Look.Glitter = glitter * share;
        Look.LightPatterns = lightPatterns * share;
    }

    private float FindDrawnSeconds(Frame frame)
    {
        return (float)double.Lerp(previousSeconds, seconds, frame.Blend);
    }

    private static SeaWaves? CreateWaves(WaterValues values, float size)
    {
        if (values.WaveHeight is not float height || values.WaveLength is not float length)
        {
            return null;
        }

        // A control can make waves higher than the check allows. Then they are as high as they can be.
        length = MathF.Max(length * size, Least);
        height = Math.Clamp(height * size, 0f, length * SeaWaves.HighestForLength);
        return SeaWaves.CreateWind(length, height, LimitToPart(values.WaveSteepness ?? 0.6f), values.WaveDegrees ?? 0f, values.WaveSpread ?? 60f);
    }

    private static float LimitToPart(float value)
    {
        return Math.Clamp(value, 0f, 1f);
    }
}
