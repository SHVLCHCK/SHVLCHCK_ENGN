// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Games.ActionRoguelite.Art.Textures;

/// <summary>Soft, uneven numbers that fit together where a picture repeats. The same seed always gives the same ones.</summary>
/// <param name="seed">Any number.</param>
internal sealed class RepeatingNoise(int seed)
{
    /// <summary>Gives a number from 0 to 1 at a place.</summary>
    /// <param name="place">The place in the picture, from 0 to 1 in each direction.</param>
    /// <param name="waves">How many hills fit into the picture in each direction.</param>
    public float Get(Vector2 place, int waves)
    {
        Vector2 scaled = place * waves;
        Vector2 corner = new(MathF.Floor(scaled.X), MathF.Floor(scaled.Y));
        Vector2 inside = scaled - corner;
        Vector2 soft = inside * inside * (new Vector2(3f) - (2f * inside));
        int x = (int)corner.X;
        int y = (int)corner.Y;
        float top = float.Lerp(GetCorner(x, y, waves), GetCorner(x + 1, y, waves), soft.X);
        float bottom = float.Lerp(GetCorner(x, y + 1, waves), GetCorner(x + 1, y + 1, waves), soft.X);
        return float.Lerp(top, bottom, soft.Y);
    }

    /// <summary>Gives a number from 0 to 1 with large hills and smaller ones on them.</summary>
    public float GetRough(Vector2 place, int waves)
    {
        return (Get(place, waves) * 0.6f) + (Get(place, waves * 2) * 0.27f) + (Get(place, waves * 4) * 0.13f);
    }

    /// <summary>Gives a number from 0 to 1 for a thing with a number, such as the size of a pebble.</summary>
    public float GetFor(int thing, int question)
    {
        uint mixed = unchecked((uint)((seed * 374761393) + (thing * 668265263) + (question * 1274126177)));
        mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177u);
        mixed = unchecked((mixed ^ (mixed >> 16)) * 2246822519u);
        return (mixed ^ (mixed >> 15)) / (float)uint.MaxValue;
    }

    private float GetCorner(int x, int y, int waves)
    {
        return GetFor((((y % waves) + waves) % waves * waves) + (((x % waves) + waves) % waves), waves);
    }
}
