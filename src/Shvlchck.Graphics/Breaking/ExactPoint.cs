// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Breaking;

/// <summary>A place with twice as many digits as the graphics card has, so that two pieces find the same corner between them.</summary>
internal readonly record struct ExactPoint(double X, double Y, double Z)
{
    public double LengthSquared => Dot(this, this);

    public static ExactPoint operator +(ExactPoint left, ExactPoint right)
    {
        return new ExactPoint(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
    }

    public static ExactPoint operator -(ExactPoint left, ExactPoint right)
    {
        return new ExactPoint(left.X - right.X, left.Y - right.Y, left.Z - right.Z);
    }

    public static ExactPoint operator *(ExactPoint point, double scale)
    {
        return new ExactPoint(point.X * scale, point.Y * scale, point.Z * scale);
    }

    public static ExactPoint From(Vector3 point)
    {
        return new ExactPoint(point.X, point.Y, point.Z);
    }

    public static double Dot(ExactPoint left, ExactPoint right)
    {
        return (left.X * right.X) + (left.Y * right.Y) + (left.Z * right.Z);
    }

    public static ExactPoint Cross(ExactPoint left, ExactPoint right)
    {
        return new ExactPoint(
            (left.Y * right.Z) - (left.Z * right.Y),
            (left.Z * right.X) - (left.X * right.Z),
            (left.X * right.Y) - (left.Y * right.X));
    }

    public Vector3 ToVector()
    {
        return new Vector3((float)X, (float)Y, (float)Z);
    }
}
