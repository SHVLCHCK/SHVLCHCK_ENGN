// 261227_code
// 261226_documentation
namespace Shvlchck.PixelArt.Puppets;

/// <summary>Calculates with angles in degrees, as they are in the files.</summary>
internal static class Angle
{
    public static float Sin(float degrees)
    {
        return MathF.Sin(float.DegreesToRadians(degrees));
    }

    public static float Cos(float degrees)
    {
        return MathF.Cos(float.DegreesToRadians(degrees));
    }
}
