// 261226_code
// 261226_documentation
namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>A place or a way seen from above. X goes to the right, and Z to the near side.</summary>
internal readonly record struct FlatVector(double X, double Z)
{
    public double Length => Math.Sqrt((X * X) + (Z * Z));

    /// <summary>The same way, turned a quarter to the right.</summary>
    public FlatVector ToRight => new(-Z, X);

    public static FlatVector operator +(FlatVector left, FlatVector right)
    {
        return new FlatVector(left.X + right.X, left.Z + right.Z);
    }

    public static FlatVector operator -(FlatVector left, FlatVector right)
    {
        return new FlatVector(left.X - right.X, left.Z - right.Z);
    }

    public static FlatVector operator *(FlatVector way, double factor)
    {
        return new FlatVector(way.X * factor, way.Z * factor);
    }

    public static double Dot(FlatVector left, FlatVector right)
    {
        return (left.X * right.X) + (left.Z * right.Z);
    }
}
