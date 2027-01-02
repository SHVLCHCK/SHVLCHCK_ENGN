// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Jelly from the file of an effect: a picture that wobbles when it lands, is pushed or is hit, and then comes to rest.</summary>
/// <remarks>
/// Each thing that wobbles needs one of its own. Tell <see cref="Wobble"/> what happens to the thing, call <see cref="Step"/> once in every step,
/// and <see cref="Draw"/> in every picture instead of drawing the sprite. What the thing is in the game stays as large as it is.
/// </remarks>
public sealed class EffectJelly
{
    internal EffectJelly(EffectFile file, ArtStyle style)
    {
        const float LeastSwings = 0.05f;
        const float MostSwings = 12f;
        const float LeastSeconds = 0.01f;
        JellyValues values = file.Jelly!;
        JellyWobble usual = new();
        Name = file.Name;
        Color = values.Color is null ? null : file.Colors[values.Color];
        Wobble = new JellyWobble
        {
            Softness = MathF.Max(values.Softness * (file.Strength ?? 1f), 0f),
            SwingsPerSecond = Math.Clamp((values.WobblesPerSecond ?? usual.SwingsPerSecond) * (file.Speed ?? 1f), LeastSwings, MostSwings),
            HalfSeconds = MathF.Max(values.HalfSeconds ?? usual.HalfSeconds, LeastSeconds),
            PicturesPerSecond = style.PicturesPerSecond ?? 0f,
        };
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets how it wobbles. Call its methods when the thing lands, jumps, is pushed or is hit.</summary>
    public JellyWobble Wobble { get; }

    /// <summary>Gets the color that is multiplied with the picture, or null to leave the picture as it is.</summary>
    public Color? Color { get; }

    /// <summary>Reads jelly from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/wobbling-jelly-2d.json</c>.</param>
    /// <param name="style">How the game is drawn, or null for the style that the file was made for.</param>
    /// <returns>The jelly, at rest.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing, has mistakes or is no jelly.</exception>
    public static EffectJelly Load(GameData data, string fileName, ArtStyle? style = null)
    {
        EffectFile file = EffectReader.Read(data, fileName, style?.Name);
        return file.Jelly is null ? throw EffectFamilies.CreateError(data, fileName, file) : new EffectJelly(file, style ?? ArtStyle.Get(file.Style));
    }

    /// <summary>Lets it wobble on. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        Wobble.Step(stepSeconds);
    }

    /// <summary>Draws the picture as it is bent now. The picture needs a flat camera.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="sprite">What the thing looks like at rest. It cannot be turned.</param>
    public void Draw(Frame frame, in Sprite sprite)
    {
        ArgumentNullException.ThrowIfNull(frame);
        Sprite colored = Color is Color color
            ? sprite with { Tint = new Color(sprite.Tint.Red * color.Red, sprite.Tint.Green * color.Green, sprite.Tint.Blue * color.Blue, sprite.Tint.Alpha * color.Alpha) }
            : sprite;
        frame.Draw(new Jelly(colored, Wobble));
    }
}
