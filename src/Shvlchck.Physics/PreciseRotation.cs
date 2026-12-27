// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Physics;

/// <summary>How a ball or a body is turned, as a quaternion with double precision numbers.</summary>
internal readonly record struct PreciseRotation(double X, double Y, double Z, double W)
{
    public static PreciseRotation None => new(0.0, 0.0, 0.0, 1.0);

    /// <exception cref="ArgumentException">Thrown when the value is not a rotation, such as when all its parts are 0.</exception>
    public static PreciseRotation From(Quaternion rotation, string name)
    {
        PreciseRotation exact = new(rotation.X, rotation.Y, rotation.Z, rotation.W);
        double length = exact.Length;

        if (!(length > 0.0 && double.IsFinite(length)))
        {
            throw new ArgumentException($"{name} is {rotation}, which is no rotation. Use Quaternion.Identity for none.", name);
        }

        return exact.Normalize();
    }

    private double Length => Math.Sqrt((X * X) + (Y * Y) + (Z * Z) + (W * W));

    public Quaternion ToQuaternion()
    {
        return new Quaternion((float)X, (float)Y, (float)Z, (float)W);
    }

    /// <summary>Turns it further.</summary>
    /// <param name="turn">The axis of the turn. Its length is the angle in radians, which must be well below half a turn.</param>
    public PreciseRotation Turn(PreciseVector turn)
    {
        // A turn is a quaternion whose vector part is the tangent of half the angle, once its length is made 1 again. The first
        // two terms of the tangent's series are exact enough for the small angles of one move, and need no system function.
        PreciseVector half = turn * (0.5 + (turn.LengthSquared / 24.0));

        double x = X + (half.X * W) + (half.Y * Z) - (half.Z * Y);
        double y = Y + (half.Y * W) + (half.Z * X) - (half.X * Z);
        double z = Z + (half.Z * W) + (half.X * Y) - (half.Y * X);
        double w = W - (half.X * X) - (half.Y * Y) - (half.Z * Z);
        return new PreciseRotation(x, y, z, w).Normalize();
    }

    /// <summary>Turns a direction from how it is without the rotation to how it is with it.</summary>
    public PreciseVector Rotate(PreciseVector vector)
    {
        PreciseVector axis = new(X, Y, Z);
        PreciseVector sideways = PreciseVector.Cross(axis, vector) * 2.0;
        return vector + (sideways * W) + PreciseVector.Cross(axis, sideways);
    }

    /// <summary>Turns a direction the other way than <see cref="Rotate"/>.</summary>
    public PreciseVector RotateBack(PreciseVector vector)
    {
        return new PreciseRotation(-X, -Y, -Z, W).Rotate(vector);
    }

    private PreciseRotation Normalize()
    {
        double length = Length;
        return new PreciseRotation(X / length, Y / length, Z / length, W / length);
    }
}
