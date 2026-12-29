// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>A sea with waves that reaches the horizon on all sides. Draw it with <see cref="Frame.Draw(in Sea)"/>.</summary>
/// <remarks>
/// It mirrors the sky, the sun and the light of lamps, but no things. Large waves would tear their pictures to pieces anyway. What is below
/// the water is seen through it, and it covers what is behind a wave. It needs a perspective camera.
/// </remarks>
/// <param name="Waves">The waves. <see cref="SeaWaves.FindPoint"/> says how high the water is.</param>
/// <param name="Look">What the water looks like. Its ripples are on the waves.</param>
public readonly record struct Sea(SeaWaves Waves, WaterLook Look)
{
    /// <summary>Gets the Y of the sea when it is calm. Waves reach as far above it as below it.</summary>
    public float Height { get; init; }

    /// <summary>Gets how much time went by, in seconds. The waves and ripples move with it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets the rings on the water, or null for none.</summary>
    public WaterRings? Rings { get; init; }

    /// <summary>
    /// Gets the wind, or null when the <see cref="Look"/> alone decides. The ripples run with it, and its gusts take the place of the
    /// <see cref="WaterLook.Gusts"/>. They are as strong as the look says in a wind of 8 units each second, and the water is flat without wind.
    /// </summary>
    /// <remarks>Turn the wind slowly, because ripples that are far from the middle of the world move sideways then. The large waves stay as they are.</remarks>
    public Wind? Wind { get; init; }

    /// <summary>Gets the draw layer. The water shows what is on its layer and on those below.</summary>
    public int Layer { get; init; }
}
