// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a frame has that only a flat view shows: water from the side, fog, slime, jelly, and what falls from the sky.</summary>
/// <param name="items">Everything that the game drew, in its order. This adds its things there.</param>
internal sealed class FlatList(List<DrawItem> items)
{
    private readonly List<FlatThing> things = [];
    private readonly List<SideWaterUniforms> waters = [];
    private readonly List<BankUniforms> banks = [];
    private readonly List<SlimeUniforms> slimes = [];
    private readonly List<JellyInstance> jellies = [];
    private readonly List<FlatDrop> drops = [];

    /// <summary>The corners of each water, each slime, in the order in which they were added.</summary>
    private readonly List<Vector4> waterAreas = [];
    private readonly List<Vector4> slimeAreas = [];
    private int firstDrop;
    private FlatThing nextDrops;
    private int layerOfDrops;

    public ReadOnlySpan<FlatThing> Things => CollectionsMarshal.AsSpan(things);

    public ReadOnlySpan<SideWaterUniforms> Waters => CollectionsMarshal.AsSpan(waters);

    public ReadOnlySpan<Vector4> WaterAreas => CollectionsMarshal.AsSpan(waterAreas);

    public ReadOnlySpan<BankUniforms> Banks => CollectionsMarshal.AsSpan(banks);

    public ReadOnlySpan<SlimeUniforms> Slimes => CollectionsMarshal.AsSpan(slimes);

    public ReadOnlySpan<Vector4> SlimeAreas => CollectionsMarshal.AsSpan(slimeAreas);

    public ReadOnlySpan<JellyInstance> Jellies => CollectionsMarshal.AsSpan(jellies);

    public ReadOnlySpan<FlatDrop> Drops => CollectionsMarshal.AsSpan(drops);

    /// <summary>The highest layer with water, or null when there is none.</summary>
    public int? HighestWaterLayer { get; private set; }

    /// <summary>Adds the part of a water that is seen, and the drops that fly above it.</summary>
    /// <param name="water">The water.</param>
    /// <param name="blend">How far the picture is between two steps.</param>
    /// <param name="view">What the picture shows: left, bottom, right and top.</param>
    public void Add(in SideWater water, float blend, Vector4 view)
    {
        WaterLine line = water.Line;
        float left = MathF.Max(line.Left, view.X);
        float right = MathF.Min(line.Right, view.Z);
        AddSplash(water, blend, view);

        if (left < right)
        {
            HighestWaterLayer = Math.Max(HighestWaterLayer ?? int.MinValue, water.Layer);
            waters.Add(CreateWater(water, blend, left, right, out float highest));
            waterAreas.Add(new Vector4(left, MathF.Max(water.Bottom, view.Y), right, highest));
            AddThing(new FlatThing(FlatKind.SideWater, waters.Count - 1), water.Layer);
        }
    }

    public void Add(in FogBank fog)
    {
        banks.Add(BankUniforms.From(fog));
        AddThing(new FlatThing(FlatKind.Bank, banks.Count - 1) { Depth = fog.Depth }, fog.Layer);
    }

    public void AddSnow(in Ledge ledge, float depth, Color color, in PaintingLook look, int layer)
    {
        banks.Add(BankUniforms.OfSnow(ledge, depth, color, look));
        AddThing(new FlatThing(FlatKind.Bank, banks.Count - 1), layer);
    }

    public void Add(in Slime slime, ReadOnlySpan<SlimeDrop> slimeDrops)
    {
        slimes.Add(SlimeUniforms.From(slime, slimeDrops));
        slimeAreas.Add(SlimeUniforms.FindArea(slimeDrops, slime.EdgeWidth + slime.Look.PixelSize));
        AddThing(
            new FlatThing(FlatKind.Slime, slimes.Count - 1) { Depth = slime.Depth, Shines = slime.Heat > 0f, HasHalo = slime.Heat > 0f && slime.Halo > 0f },
            slime.Layer);
    }

    public void Add(in JellyInstance jelly, int layer)
    {
        jellies.Add(jelly);
        AddThing(
            new FlatThing(FlatKind.Jelly, jellies.Count - 1)
            {
                Depth = jelly.Sprite.Center.Z,
                Shines = jelly.Glow != default,
                HasHalo = jelly.Glow.Halo > 0f,
            },
            layer);
    }

    /// <summary>Begins a row of drops that are drawn together. Call <see cref="EndDrops"/> after the last one.</summary>
    public void BeginDrops(int layer, in PaintingLook look, float seconds)
    {
        firstDrop = drops.Count;
        nextDrops = new FlatThing(FlatKind.Drops, firstDrop) { Look = look, Seconds = seconds };
        layerOfDrops = layer;
    }

    public void AddDrop(in FlatDrop drop)
    {
        drops.Add(drop);
    }

    public void EndDrops()
    {
        if (drops.Count > firstDrop)
        {
            AddThing(nextDrops with { Count = drops.Count - firstDrop }, layerOfDrops);
        }
    }

    public bool Uses(Texture texture)
    {
        foreach (ref readonly JellyInstance jelly in Jellies)
        {
            if (jelly.Texture == texture)
            {
                return true;
            }
        }

        return false;
    }

    public void Clear()
    {
        things.Clear();
        waters.Clear();
        waterAreas.Clear();
        banks.Clear();
        slimes.Clear();
        slimeAreas.Clear();
        jellies.Clear();
        drops.Clear();
        HighestWaterLayer = null;
    }

    private void AddThing(in FlatThing thing, int layer)
    {
        items.Add(new DrawItem(thing.Kind == FlatKind.SideWater ? DrawKind.SideWater : DrawKind.FlatThing, things.Count, layer));
        things.Add(thing);
    }

    private void AddSplash(in SideWater water, float blend, Vector4 view)
    {
        if (water.Line.DropCount == 0)
        {
            return;
        }

        SideWaterLook look = water.Look;
        BeginDrops(water.Layer, look.Look, 0f);

        for (int index = 0; index < WaterLine.MostDrops; index++)
        {
            if (water.Line.FindShownDrop(index, blend) is WaterLine.SplashDrop drop && drop.Place.X > view.X && drop.Place.X < view.Z)
            {
                AddDrop(FlatDrop.OfSplash(drop, look.FoamColor, look.Look));
            }
        }

        EndDrops();
    }

    private static SideWaterUniforms CreateWater(in SideWater water, float blend, float left, float right, out float highest)
    {
        SideWaterLook look = water.Look;
        WaterLine line = water.Line;
        float seconds = line.FindShownSeconds(blend);

        // The columns are always at the same places of the world, so that the water does not shake while the camera moves.
        int stride = (int)MathF.Ceiling((right - left) / (line.Spacing * (SideWaterUniforms.MostColumns - 4)));
        double spacing = (double)line.Spacing * Math.Max(stride, 1);
        double first = line.Left + (Math.Floor((left - line.Left) / spacing) * spacing);
        int count = Math.Min((int)Math.Ceiling((right - first) / spacing) + 2, SideWaterUniforms.MostColumns);

        SideWaterUniforms uniforms = new()
        {
            DeepColor = Join(look.DeepColor, look.ClearDistance),
            LineColor = Join(look.LineColor, look.LineWidth),
            FoamColor = Join(look.FoamColor, look.Foam),
            Columns = new Vector4((float)first, (float)spacing, count, line.Height),
            Mirror = new Vector4(look.Mirror, look.MirrorReach, look.SurfaceDepth, look.Tint),
            Ripples = new Vector4(look.RippleStrength, look.RippleSize, seconds * look.RippleSpeed, seconds * look.FlowSpeed),
            Light = new Vector4(look.Beams, look.LightPatterns, look.Bending, seconds),
            Style = FlatStyle.Of(look.Look, seconds),
            ToPictureX = new Vector4(0f, 0f, 0f, look.FlowSpeed),
            Ends = new Vector4(line.Left, line.Right, 0f, 0f),
        };

        Span<Vector2> heights = MemoryMarshal.CreateSpan(
            ref Unsafe.As<SideWaterUniforms.ColumnList, Vector2>(ref uniforms.Heights), SideWaterUniforms.MostColumns);
        float most = 0f;

        for (int index = 0; index < count; index++)
        {
            (float height, float foam) = line.FindShown(first + (index * spacing), blend);
            heights[index] = new Vector2(height, foam);
            most = MathF.Max(most, height);
        }

        // Smooth edges and whole pixels of the art need a little room.
        highest = line.Height + most + 0.1f + look.Look.PixelSize;
        return uniforms;
    }

    private static Vector4 Join(Color color, float number)
    {
        return new Vector4(color.Red, color.Green, color.Blue, number);
    }
}
