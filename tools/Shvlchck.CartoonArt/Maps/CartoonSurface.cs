// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.CartoonArt.Textures;
using Shvlchck.Core;
using Shvlchck.TileMaps;

namespace Shvlchck.CartoonArt.Maps;

/// <summary>A ground of flat patches with small things on it. It repeats without a visible edge.</summary>
internal sealed class CartoonSurface
{
    private const int Tile = CartoonMapView.PixelsPerTile;

    /// <summary>The line around a pebble, in pixels.</summary>
    private const float PebbleLine = 2f;

    /// <summary>From so many places the one farthest from all others is taken, so that small things are spread evenly.</summary>
    private const int PlacesToTry = 12;

    private readonly CartoonGroundArt art;
    private readonly CartoonColor color;
    private readonly RepeatingNoise noise;
    private readonly QuarterEdge? edge;
    private readonly CartoonColor? lineColor;
    private readonly CartoonColor? bankColor;
    private readonly Stamp[] stamps;
    private readonly int size;
    private readonly int waves;

    /// <param name="art">What the file says about it.</param>
    /// <param name="colors">The colors.</param>
    /// <param name="tiles">After how many tiles it repeats.</param>
    /// <exception cref="CartoonFileException">Thrown when a color is missing or there are not two shares.</exception>
    public CartoonSurface(CartoonGroundArt art, CartoonColorsFile colors, int tiles)
    {
        if (art.Shares.Count != 2)
        {
            throw new CartoonFileException($"'shares' needs two numbers, for dark and for light, but has {art.Shares.Count}.");
        }

        this.art = art;
        size = tiles * Tile;
        waves = Math.Max((int)MathF.Round(art.PatchesInATile * tiles), 1);
        color = FindColor(colors, art.Color);
        noise = new RepeatingNoise(art.Seed);
        edge = art.Edge is null ? null : new QuarterEdge(art.Edge, art.Seed, size);
        lineColor = art.Edge is null ? null : FindColor(colors, art.Edge.LineColor);
        bankColor = art.Edge?.BankColor is null ? null : FindColor(colors, art.Edge.BankColor);
        stamps = CreateStamps(colors, tiles);
    }

    /// <summary>Gets the color of the line at its edge, or null when it has none.</summary>
    public Color? EdgeColor => lineColor?.Dark;

    /// <summary>Finds a color.</summary>
    /// <exception cref="CartoonFileException">Thrown when it is missing.</exception>
    public static CartoonColor FindColor(CartoonColorsFile colors, string name)
    {
        return colors.Colors.GetValueOrDefault(name)
            ?? throw new CartoonFileException($"There is no color '{name}' in {CartoonColorsFile.FileName}.");
    }

    /// <summary>Gives the color at a place where it goes on to all sides.</summary>
    /// <param name="place">The place in pixels. Y counts down.</param>
    public Color? FindColor(Vector2 place)
    {
        foreach (Stamp stamp in stamps)
        {
            if (FindStampColor(stamp, FindShortWay(place - stamp.Middle)) is Color stamped)
            {
                return stamped;
            }
        }

        // The hills of the noise are around one half, so the shares are measured from both ends.
        float height = noise.GetRough(place / size, waves);
        return height < art.Shares[0] ? color.Dark : height > 1f - art.Shares[1] ? color.Light : color.Middle;
    }

    /// <summary>Gives the color at a place of a quarter of a tile, or null outside of its edge.</summary>
    public Color? FindColor(QuarterCase quarterCase, Vector2 place)
    {
        CartoonGroundEdge look = art.Edge!;
        (float depth, float upward) = edge!.Find(quarterCase, place);

        if (depth < look.LineWidth)
        {
            return depth < 0f ? null : lineColor!.Dark;
        }

        // It is seen from the near side, so there is a bank only at the far one. Where the edge turns to the side, it gets lower.
        float bank = bankColor is null ? 0f : (look.BankHeight ?? 0f) * upward;

        if (depth < look.LineWidth + bank)
        {
            return depth > look.LineWidth + bank - look.LineWidth ? lineColor!.Dark
                : depth < look.LineWidth + (bank * 0.3f) ? bankColor!.Light
                : bankColor!.Middle;
        }

        return depth < look.LineWidth + bank + look.Rim ? color.Get(look.RimTone) : FindColor(place);
    }

    private static Color? FindStampColor(Stamp stamp, Vector2 way)
    {
        // Nothing is larger than twice its size.
        if (way.LengthSquared() > stamp.Size * stamp.Size * 4f)
        {
            return null;
        }

        return stamp.Shape switch
        {
            CartoonStampShape.Tuft => FindTuftColor(stamp, way),
            CartoonStampShape.Flower => FindFlowerColor(stamp, way),
            CartoonStampShape.Pebble => FindPebbleColor(stamp, way),
            _ => FindWaveColor(stamp, way),
        };
    }

    /// <summary>Three blades of grass from one place.</summary>
    private static Color? FindTuftColor(Stamp stamp, Vector2 way)
    {
        ReadOnlySpan<Vector2> ends = [new(-0.8f, -0.75f), new(0.05f, -1.15f), new(0.8f, -0.6f)];

        foreach (Vector2 end in ends)
        {
            Vector2 blade = end * stamp.Size;
            float along = Math.Clamp(Vector2.Dot(way, blade) / blade.LengthSquared(), 0f, 1f);

            if (Vector2.Distance(way, blade * along) < stamp.Size * float.Lerp(0.24f, 0.07f, along))
            {
                return stamp.Color.Middle;
            }
        }

        return null;
    }

    private static Color? FindFlowerColor(Stamp stamp, Vector2 way)
    {
        const int Petals = 5;
        float away = way.Length() / stamp.Size;

        if (away < 0.34f)
        {
            return stamp.Heart.Middle;
        }

        float turn = MathF.Atan2(way.Y, way.X) + (stamp.Chance * MathF.Tau);
        float reach = 0.78f + (0.24f * MathF.Cos(turn * Petals));
        return away < reach ? stamp.Color.Middle : away < reach + (1.6f / stamp.Size) ? stamp.Color.Dark : null;
    }

    private static Color? FindPebbleColor(Stamp stamp, Vector2 way)
    {
        Vector2 half = new Vector2(1f, 0.7f) * stamp.Size;
        float share = (way / half).Length();

        // The rim is a line, and the upper part takes the light.
        return share >= 1f ? null
            : (1f - share) * half.Y < PebbleLine ? stamp.Color.Dark
            : way.Y < -0.12f * stamp.Size ? stamp.Color.Light
            : stamp.Color.Middle;
    }

    /// <summary>Two flat arcs beside each other, such as on water.</summary>
    private static Color? FindWaveColor(Stamp stamp, Vector2 way)
    {
        const float Thickness = 1.7f;
        float along = way.X / stamp.Size;

        if (MathF.Abs(along) > 1f)
        {
            return null;
        }

        float height = -MathF.Abs(MathF.Sin(along * MathF.PI)) * stamp.Size * 0.26f;
        return MathF.Abs(way.Y - height) < Thickness * (1f - (along * along * 0.6f)) ? stamp.Color.Light : null;
    }

    private Stamp[] CreateStamps(CartoonColorsFile colors, int tiles)
    {
        List<Stamp> created = [];
        int number = 0;

        foreach (CartoonGroundStamp stamp in art.Stamps ?? [])
        {
            CartoonColor stampColor = FindColor(colors, stamp.Color);
            CartoonColor heart = stamp.HeartColor is null ? stampColor : FindColor(colors, stamp.HeartColor);
            int count = Math.Max((int)MathF.Round(stamp.Count * tiles * tiles / 16f), 1);

            for (int index = 0; index < count; index++, number++)
            {
                float chance = noise.GetFor(number, 11);
                created.Add(new Stamp(stamp.Shape, stampColor, heart, FindFreePlace(created, number), stamp.Size * (0.65f + (0.35f * noise.GetFor(number, 12))), chance));
            }
        }

        return [.. created];
    }

    /// <summary>Takes the place that is farthest from everything that is there already.</summary>
    private Vector2 FindFreePlace(List<Stamp> others, int number)
    {
        return Enumerable.Range(0, PlacesToTry)
            .Select(attempt => new Vector2(noise.GetFor(number, 20 + attempt), noise.GetFor(number, 60 + attempt)) * size)
            .MaxBy(place => others.Select(other => FindShortWay(place - other.Middle).LengthSquared()).DefaultIfEmpty(0f).Min());
    }

    /// <summary>In a picture that repeats, something at the right edge is also near the left one.</summary>
    private Vector2 FindShortWay(Vector2 way)
    {
        return way - (new Vector2(MathF.Round(way.X / size), MathF.Round(way.Y / size)) * size);
    }

    private sealed record Stamp(CartoonStampShape Shape, CartoonColor Color, CartoonColor Heart, Vector2 Middle, float Size, float Chance);
}
