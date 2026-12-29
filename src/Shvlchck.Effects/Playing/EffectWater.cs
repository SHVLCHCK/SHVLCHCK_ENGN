// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Water from the file of an effect, with its time and its rings. One can draw many areas, such as all puddles of a yard.</summary>
/// <remarks>
/// Call <see cref="Step"/> once in every step, and <see cref="Draw"/> for each area in every picture. For rings, call
/// <see cref="AddRings"/> once and then <see cref="Touch"/> whenever something hits the water.
/// </remarks>
public sealed class EffectWater
{
    /// <summary>Nothing is less than this, so that a control at its lowest end cannot make something impossible.</summary>
    private const float Least = 0.001f;
    private const float SmallestMirror = 0.1f;

    private readonly float glitter;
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
        };
        glitter = values.Glitter ?? usual.Glitter;
        ringSpeed = MathF.Max((values.RingSpeed ?? 1.5f) * speed, Least);
        ringHalfSeconds = MathF.Max(values.RingHalfSeconds ?? 1.2f, Least);
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>
    /// Gets what the water looks like. A game can change it at any time, such as its ripples when wind comes up. Only the glitter comes from the
    /// file again for each picture.
    /// </summary>
    public WaterLook Look { get; }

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

    /// <summary>Gets or sets whether it is calm: the glitter keeps only <see cref="CalmShare"/> of its strength.</summary>
    /// <remarks>Connect it to the same setting as <see cref="EffectPlayer.IsCalm"/>.</remarks>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets how much is left of the glitter while it is calm, from 0 to 1.</summary>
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
    /// <param name="name">The name of the file, such as <c>effects/mountain-lake.json</c>.</param>
    /// <returns>The water.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no water.
    /// </exception>
    public static EffectWater Read(GameData data, string name)
    {
        EffectFile file = EffectReader.Read(data, name, style: null);
        return file.Water is null ? throw EffectFamilies.CreateError(data, name, file) : new EffectWater(file);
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
        Look.Glitter = IsCalm ? glitter * CalmShare : glitter;
        frame.Draw(new Water(area, Look)
        {
            Position = position,
            Seconds = (float)double.Lerp(previousSeconds, seconds, frame.Blend),
            Rings = Rings,
            Layer = layer,
        });
    }

    private static float LimitToPart(float value)
    {
        return Math.Clamp(value, 0f, 1f);
    }
}
