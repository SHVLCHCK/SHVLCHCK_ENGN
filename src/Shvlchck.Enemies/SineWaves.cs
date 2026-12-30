// 261230_code
// 261230_documentation
namespace Shvlchck.Enemies;

/// <summary>Sine waves with only plain arithmetic, because the ready ones can differ in the last digit from one computer to another.</summary>
internal static class SineWaves
{
    /// <summary>Gives the height of a wave, from -1 to 1. It begins at 0 and goes up first.</summary>
    /// <param name="turns">How many whole waves are over.</param>
    public static float GetHeight(double turns)
    {
        double part = turns - Math.Floor(turns);

        // The second quarter mirrors the first one, and so on, so the series only has to be right near 0.
        double near = part > 0.75 ? part - 1.0 : part > 0.25 ? 0.5 - part : part;
        double angle = near * Math.Tau;
        double square = angle * angle;
        double term = angle;
        double sum = angle;

        for (int number = 2; number <= 14; number += 2)
        {
            term *= -square / (number * (number + 1));
            sum += term;
        }

        return (float)sum;
    }
}
