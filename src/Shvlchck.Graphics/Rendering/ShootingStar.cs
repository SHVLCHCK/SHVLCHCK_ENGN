// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One shooting star at one moment.</summary>
/// <param name="Head">The direction to its front end.</param>
/// <param name="Tail">The direction to its back end.</param>
/// <param name="Brightness">How bright its front end is.</param>
internal readonly record struct ShootingStar(Vector3 Head, Vector3 Tail, float Brightness)
{
    private const float LeastSeconds = 0.5f;
    private const float MostSeconds = 1.3f;

    /// <summary>How long the tail is, as a part of the whole way.</summary>
    private const float TailLength = 0.45f;

    /// <summary>Finds all that are in the sky at a moment. The time is cut into equal pieces, and in each of them one begins.</summary>
    /// <returns>How many there are.</returns>
    public static int FindAll(SkyShootingStars stars, float seconds, Span<ShootingStar> found)
    {
        float pieceSeconds = 60f / stars.PerMinute;
        long lastPiece = (long)MathF.Floor(seconds / pieceSeconds);
        long firstPiece = (long)MathF.Floor((seconds - MostSeconds) / pieceSeconds);
        int count = 0;

        for (long piece = firstPiece; piece <= lastPiece && count < found.Length; piece++)
        {
            float start = (piece + SteadyNoise.FindNumber(stars.Chance, piece * 8)) * pieceSeconds;
            float length = float.Lerp(LeastSeconds, MostSeconds, FindNumber(stars.Chance, piece, 1));
            float age = (seconds - start) / length;

            if (age is > 0f and < 1f)
            {
                found[count] = At(stars, piece, age);
                count++;
            }
        }

        return count;
    }

    private static ShootingStar At(SkyShootingStars stars, long piece, float age)
    {
        float around = FindNumber(stars.Chance, piece, 2) * MathF.Tau;
        float height = float.Lerp(0.35f, 0.9f, FindNumber(stars.Chance, piece, 3));
        float level = MathF.Sqrt(1f - (height * height));
        Vector3 start = new(level * MathF.Cos(around), height, level * MathF.Sin(around));

        // It falls to one side, never straight down.
        Vector3 aside = Vector3.Normalize(Vector3.Cross(start, Vector3.UnitY));
        float lean = float.Lerp(-1.4f, 1.4f, FindNumber(stars.Chance, piece, 4));
        Vector3 way = Vector3.Normalize((aside * (lean + MathF.CopySign(0.5f, lean))) - Vector3.UnitY)
            * float.Lerp(0.2f, 0.5f, FindNumber(stars.Chance, piece, 5));

        // It flares up, and then fades more slowly.
        float shape = MathF.Min(age / 0.25f, 1f) * MathF.Min((1f - age) / 0.5f, 1f);
        float brightness = stars.Brightness * 2.5f * shape * float.Lerp(0.4f, 1f, FindNumber(stars.Chance, piece, 6));
        return new ShootingStar(
            Vector3.Normalize(start + (way * age)), Vector3.Normalize(start + (way * MathF.Max(age - TailLength, 0f))), brightness);
    }

    private static float FindNumber(int chance, long piece, int which)
    {
        return SteadyNoise.FindNumber(chance, (piece * 8) + which);
    }
}
