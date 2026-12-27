// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>A place seen from above, in whole steps of 1/1024 of a meter. X goes to the right, and Y to the far side.</summary>
/// <remarks>
/// With whole numbers, questions such as "is this point to the left of that line?" have an exact answer. No rounding can make
/// two triangles overlap or leave a hole between them. Each of these places is also exact as a <see cref="Vector3"/>.
/// </remarks>
internal readonly record struct ExactPoint(int X, int Y)
{
    private const int StepsPerMeter = 1024;

    /// <summary>The closest exact point to a place.</summary>
    public static ExactPoint From(FlatVector place)
    {
        return new ExactPoint((int)Math.Round(place.X * StepsPerMeter), (int)Math.Round(-place.Z * StepsPerMeter));
    }

    /// <summary>Twice the area of a triangle. Above 0, its corners run counterclockwise. At 0, they are on one line.</summary>
    public static long GetDoubleArea(ExactPoint first, ExactPoint second, ExactPoint third)
    {
        return ((long)(second.X - first.X) * (third.Y - first.Y)) - ((long)(second.Y - first.Y) * (third.X - first.X));
    }

    /// <summary>Whether a point is inside of the circle through the three corners of a counterclockwise triangle.</summary>
    public static bool IsInCircle(ExactPoint first, ExactPoint second, ExactPoint third, ExactPoint point)
    {
        (long firstX, long firstY) = (first.X - point.X, first.Y - point.Y);
        (long secondX, long secondY) = (second.X - point.X, second.Y - point.Y);
        (long thirdX, long thirdY) = (third.X - point.X, third.Y - point.Y);
        Int128 firstPart = (Int128)((firstX * firstX) + (firstY * firstY)) * ((secondX * thirdY) - (secondY * thirdX));
        Int128 secondPart = (Int128)((secondX * secondX) + (secondY * secondY)) * ((thirdX * firstY) - (thirdY * firstX));
        Int128 thirdPart = (Int128)((thirdX * thirdX) + (thirdY * thirdY)) * ((firstX * secondY) - (firstY * secondX));
        return firstPart + secondPart + thirdPart > 0;
    }

    /// <summary>The same place in meters, seen from above.</summary>
    public FlatVector ToFlat()
    {
        return new FlatVector((double)X / StepsPerMeter, (double)(0 - Y) / StepsPerMeter);
    }

    /// <summary>The place in the world at a height, which is rounded to the same steps.</summary>
    public Vector3 AtHeight(double height)
    {
        return new Vector3(
            (float)X / StepsPerMeter, (float)(Math.Round(height * StepsPerMeter) / StepsPerMeter), (float)(0 - Y) / StepsPerMeter);
    }
}
