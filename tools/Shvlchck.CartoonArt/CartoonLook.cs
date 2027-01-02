// 270102_code
// 270102_documentation
namespace Shvlchck.CartoonArt;

/// <summary>How everything in a picture looks.</summary>
/// <param name="PixelsPerUnit">How many pixels are as long as 1 in the file.</param>
/// <param name="Lines">The dark lines.</param>
/// <param name="LightFrom">A surface that gets at least this much light shows the light tone.</param>
/// <param name="DarkBelow">A surface that gets less than this shows the dark tone.</param>
internal sealed record CartoonLook(float PixelsPerUnit, CartoonLines Lines, float LightFrom, float DarkBelow)
{
    /// <summary>Reads how a figure looks.</summary>
    public static CartoonLook From(CartoonFigureFile file)
    {
        return new CartoonLook(file.PixelsPerUnit, file.Lines, file.Light.LightFrom, file.Light.DarkBelow);
    }
}
