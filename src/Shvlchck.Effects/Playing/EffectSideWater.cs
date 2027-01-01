// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Water from the file of an effect for a flat view, seen from the side: a pond, a stream or a world under water.</summary>
/// <remarks>
/// Call <see cref="AddLine"/> once for each pond, <see cref="Step"/> once in every step, and <see cref="Draw"/> in every picture after
/// everything that the water mirrors or colors. When something falls in, call <see cref="WaterLine.Splash"/>. For a world with depth, there is
/// <see cref="EffectWater"/>.
/// </remarks>
public sealed class EffectSideWater
{
    private const float Least = 0.001f;
    private const float MostSpeed = 40f;

    private readonly WaterValues values;
    private readonly List<WaterLine> lines = [];
    private readonly float speed;
    private readonly float size;
    private readonly float strength;
    private readonly float picturesPerSecond;
    private SideWaterLook? calmLook;
    private SideWaterLook? calmFrom;
    private float calmFor;

    internal EffectSideWater(EffectFile file, ArtStyle style)
    {
        values = file.Water!;
        size = file.Size ?? 1f;
        speed = file.Speed ?? 1f;
        strength = file.Strength ?? 1f;
        picturesPerSecond = style.PicturesPerSecond ?? 0f;
        Name = file.Name;
        SideWaterLook usual = new();
        Look = new SideWaterLook
        {
            DeepColor = file.Colors[values.DeepColor],
            LineColor = values.LineColor is null ? usual.LineColor : file.Colors[values.LineColor],
            FoamColor = values.FoamColor is null ? usual.FoamColor : file.Colors[values.FoamColor],
            ClearDistance = MathF.Max(values.ClearDistance, Least),
            Tint = LimitToPart(values.Tint ?? usual.Tint),
            Mirror = LimitToPart(values.Mirror ?? usual.Mirror),
            MirrorReach = MathF.Max((values.MirrorReach ?? usual.MirrorReach) * size, Least),
            SurfaceDepth = MathF.Max((values.SurfaceDepth ?? 0f) * size, 0f),
            RippleStrength = LimitToPart(values.RippleStrength * strength),
            RippleSize = MathF.Max((values.RippleSize ?? usual.RippleSize) * size, Least),
            RippleSpeed = (values.RippleSpeed ?? usual.RippleSpeed) * speed,
            FlowSpeed = (values.FlowSpeed ?? 0f) * speed,
            Bending = LimitToPart(values.Bending ?? usual.Bending),
            Beams = LimitToPart(values.Beams ?? 0f),
            LightPatterns = LimitToPart(values.LightPatterns ?? 0f),
            Foam = LimitToPart(values.Foam ?? usual.Foam),
            Look = EffectDrawer.GetPaintingLook(style),
        };
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets or sets what the water looks like. The file says what it is at first.</summary>
    public SideWaterLook Look { get; set; }

    /// <summary>Gets the ponds, each with its waves and its splashes.</summary>
    public IReadOnlyList<WaterLine> Lines => lines;

    /// <summary>Gets or sets whether it is calm: the light in the water keeps only <see cref="CalmShare"/> of its strength, and nothing sways.</summary>
    /// <remarks>Connect it to the same setting as <see cref="EffectPlayer.IsCalm"/>. Waves stay as high as they are, because things float on them.</remarks>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets how much is left of the light and the swaying while it is calm, from 0 to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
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
    /// <param name="fileName">The name of the file, such as <c>effects/calm-pond-2d.json</c>.</param>
    /// <param name="style">How the game is drawn, or null for the style that the file was made for.</param>
    /// <returns>The water, without a pond yet.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing, has mistakes or is no water for a flat view.</exception>
    public static EffectSideWater Load(GameData data, string fileName, ArtStyle? style = null)
    {
        EffectFile file = EffectReader.Read(data, fileName, style?.Name);

        if (file.Water is null)
        {
            throw EffectFamilies.CreateError(data, fileName, file);
        }

        EffectFamilies.CheckView(data, fileName, file, EffectWorld.Flat, "water", nameof(EffectWater));
        return new EffectSideWater(file, style ?? ArtStyle.Get(file.Style));
    }

    /// <summary>Adds a pond whose waves, splashes and speeds are as the file says.</summary>
    /// <param name="left">Its left end, along X. Waves come back from there.</param>
    /// <param name="right">Its right end.</param>
    /// <param name="height">How high still water is, along Y.</param>
    /// <param name="spacing">How far apart its springs are. Smaller ones give finer waves.</param>
    /// <returns>The surface of the pond.</returns>
    /// <exception cref="ArgumentException">Thrown when the ends are not possible, or when it would need too many springs.</exception>
    public WaterLine AddLine(float left, float right, float height, float spacing = 0.125f)
    {
        WaterLine line = new(left, right, height, spacing);
        line.RunSpeed = Math.Clamp((values.RingSpeed ?? line.RunSpeed) * speed, 0.1f, MostSpeed);
        line.HalfSeconds = MathF.Max(values.RingHalfSeconds ?? line.HalfSeconds, Least);
        line.WaveHeight = MathF.Max((values.WaveHeight ?? 0f) * size * strength, 0f);
        line.WaveLength = MathF.Max((values.WaveLength ?? line.WaveLength) * size, Least);
        line.WaveSpeed = line.WaveSpeed * speed;
        line.SplashHeight = MathF.Max(values.Splash ?? line.SplashHeight, 0f);
        line.PicturesPerSecond = picturesPerSecond;
        lines.Add(line);
        return line;
    }

    /// <summary>Lets time go by in all ponds. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        foreach (WaterLine line in lines)
        {
            line.Step(stepSeconds);
        }
    }

    /// <summary>Draws all ponds over what is in the picture so far. The picture needs a flat camera.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="layer">The draw layer. Everything on lower layers is mirrored and colored.</param>
    /// <param name="bottom">How far down the water reaches, along Y.</param>
    public void Draw(Frame frame, int layer = 0, float bottom = -1000f)
    {
        ArgumentNullException.ThrowIfNull(frame);
        SideWaterLook look = IsCalm ? FindCalmLook() : Look;

        foreach (WaterLine line in lines)
        {
            frame.Draw(new SideWater(line, look) { Layer = layer, Bottom = bottom });
        }
    }

    /// <summary>Gives the calm look, and makes it only when something has changed.</summary>
    private SideWaterLook FindCalmLook()
    {
        if (calmLook is null || !ReferenceEquals(calmFrom, Look) || calmFor != CalmShare)
        {
            calmFrom = Look;
            calmFor = CalmShare;
            calmLook = Look with { Beams = Look.Beams * CalmShare, LightPatterns = Look.LightPatterns * CalmShare, Bending = Look.Bending * CalmShare };
        }

        return calmLook;
    }

    private static float LimitToPart(float value)
    {
        return Math.Clamp(value, 0f, 1f);
    }
}
