// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>A way from one picture to the next, from the file of an effect. A <see cref="PictureChanger"/> shows it.</summary>
public sealed class EffectChange
{
    internal EffectChange(EffectFile file)
    {
        ChangeValues values = file.Change!;
        ChangeLook usual = new((ChangeForm)values.Form);
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(values.FromDegrees ?? 180f));
        Name = file.Name;
        Seconds = values.Seconds;
        SoundName = values.Sound;
        Look = usual with
        {
            Color = values.Color is string color ? file.Colors[color] : usual.Color,
            HotColor = values.HotColor is string hotColor ? file.Colors[hotColor] : usual.HotColor,
            Between = values.Between is string between ? file.Colors[between] : null,
            EdgeWidth = values.EdgeWidth ?? usual.EdgeWidth,
            Side = new Vector2(cosine, sine),
            Count = values.Count ?? usual.Count,
        };
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets how long it takes, in seconds.</summary>
    public float Seconds { get; }

    /// <summary>Gets the name of its sound file, or null for none. The game loads and plays it.</summary>
    public string? SoundName { get; }

    /// <summary>Gets what it looks like. A game can change a copy of it, and give that to <see cref="PictureChanger.Start"/> itself.</summary>
    public ChangeLook Look { get; }

    /// <summary>Reads a change from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/burning-picture.json</c>.</param>
    /// <returns>The change. It can be started as often as needed.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no change of scenes.
    /// </exception>
    public static EffectChange Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);
        return file.Change is null ? throw EffectFamilies.CreateError(data, fileName, file) : new EffectChange(file);
    }

    /// <summary>Starts it. Call it before the game changes to its next scene.</summary>
    /// <param name="changer">What shows it. A game needs only one.</param>
    /// <param name="size">How large the window is, such as the last <see cref="Frame.ScreenSize"/>.</param>
    /// <param name="drawWhatIsSeenNow">Draws the picture that is on the screen now, such as <c>Game.Draw</c>.</param>
    /// <param name="point">
    /// Where a circle, a slash or shattering begins, from (0, 0) for the top left corner of the picture to (1, 1), or null for the middle.
    /// </param>
    /// <param name="seed">A number from 0 to 1 that makes this change different from others.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible.
    /// </exception>
    public void Start(PictureChanger changer, ScreenSize size, Action<Frame> drawWhatIsSeenNow, Vector2? point = null, float seed = 0f)
    {
        ArgumentNullException.ThrowIfNull(changer);
        changer.Start(Look with { Point = point ?? Look.Point, Seed = seed }, Seconds, size, drawWhatIsSeenNow);
    }
}
