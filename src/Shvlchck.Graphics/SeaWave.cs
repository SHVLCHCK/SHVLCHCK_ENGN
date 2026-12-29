// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>One of the waves that a sea is made of. Give several to <see cref="SeaWaves"/>.</summary>
/// <param name="Length">How far it is from one crest to the next, in units of the world. Long waves run faster than short ones.</param>
/// <param name="Height">How far it is from its lowest place up to its crest. It can be at most a seventh of the length.</param>
/// <param name="Degrees">Where it runs to, seen from above. 0 is right, 90 away from the viewer, 180 left and 270 toward the viewer.</param>
/// <param name="Steepness">
/// How sharp its crest is. 0 is as round as its valley, and at 1 it would be an edge. All waves of a sea together can have at most
/// <see cref="SeaWaves.MostSteepness"/>, because the water would go through itself otherwise.
/// </param>
public readonly record struct SeaWave(float Length, float Height, float Degrees, float Steepness)
{
    /// <summary>Gets where the wave is at the beginning, as a part of its length from 0 to 1.</summary>
    public float Start { get; init; }
}
