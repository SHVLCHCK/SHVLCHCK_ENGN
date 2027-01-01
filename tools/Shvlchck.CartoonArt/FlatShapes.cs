// 270101_code
// 270101_documentation
using System.Numerics;

namespace Shvlchck.CartoonArt;

/// <summary>A flat piece with any corners and one thickness, such as the gable of a house or a board with a pointed end.</summary>
/// <param name="corners">Its corners in the order around it.</param>
/// <param name="side">From where they are seen.</param>
/// <param name="from">Where it begins, in the direction in which it is seen.</param>
/// <param name="to">Where it ends.</param>
/// <param name="roundness">How round its edges are.</param>
internal sealed class FlatPlate(Vector2[] corners, CartoonPlateSide side, float from, float to, float roundness) : IRoundShape
{
    private readonly float middle = (from + to) / 2f;
    private readonly float half = MathF.Abs(to - from) / 2f;

    public Sphere Bounds { get; } = FindBounds(corners, side, from, to);

    public float GetDistance(Vector3 point)
    {
        (Vector2 flat, float deep) = side switch
        {
            CartoonPlateSide.FromTheSide => (new Vector2(point.X, point.Y), point.Z),
            CartoonPlateSide.FromAbove => (new Vector2(point.Z, point.X), point.Y),
            _ => (new Vector2(point.Z, point.Y), point.X),
        };
        Vector2 outside = new Vector2(GetFlatDistance(flat), MathF.Abs(deep - middle) - half) + new Vector2(roundness);
        return Vector2.Max(outside, Vector2.Zero).Length() + MathF.Min(MathF.Max(outside.X, outside.Y), 0f) - roundness;
    }

    private static Sphere FindBounds(Vector2[] corners, CartoonPlateSide side, float from, float to)
    {
        Vector2 least = corners.Aggregate(Vector2.Min);
        Vector2 most = corners.Aggregate(Vector2.Max);
        Vector2 center = (least + most) / 2f;
        float deep = (from + to) / 2f;
        Vector3 place = side switch
        {
            CartoonPlateSide.FromTheSide => new Vector3(center.X, center.Y, deep),
            CartoonPlateSide.FromAbove => new Vector3(center.Y, deep, center.X),
            _ => new Vector3(deep, center.Y, center.X),
        };
        return new Sphere(place, new Vector3(most - least, to - from).Length() / 2f);
    }

    /// <summary>The distance to the nearest edge. Crossing an odd number of edges on the way out means that the point is inside.</summary>
    private float GetFlatDistance(Vector2 point)
    {
        float nearest = float.MaxValue;
        bool isInside = false;

        for (int index = 0; index < corners.Length; index++)
        {
            Vector2 corner = corners[index];
            Vector2 before = corners[index == 0 ? corners.Length - 1 : index - 1];
            Vector2 edge = before - corner;
            Vector2 way = point - corner;
            float along = Math.Clamp(Vector2.Dot(way, edge) / edge.LengthSquared(), 0f, 1f);
            nearest = MathF.Min(nearest, (way - (edge * along)).LengthSquared());

            if (corner.Y > point.Y != before.Y > point.Y && point.X < (edge.X * (point.Y - corner.Y) / edge.Y) + corner.X)
            {
                isInside = !isInside;
            }
        }

        return isInside ? -MathF.Sqrt(nearest) : MathF.Sqrt(nearest);
    }
}

/// <summary>A round shape with a flat lower and upper end, such as a barrel, a wheel or a tower. It can be wider at one end.</summary>
/// <param name="foot">The middle of its lower end.</param>
/// <param name="height">How high it is.</param>
/// <param name="below">From its middle to its edge at the lower end.</param>
/// <param name="above">The same at the upper end.</param>
/// <param name="roundness">How round its edges are.</param>
/// <param name="turn">How it is turned around its foot.</param>
internal sealed class RoundDrum(Vector3 foot, float height, float below, float above, float roundness, Quaternion turn) : IRoundShape
{
    private readonly Quaternion back = Quaternion.Conjugate(turn);

    /// <summary>How much shorter the way to a slanted side is than the one to the side.</summary>
    private readonly float slant = height / MathF.Sqrt((height * height) + ((below - above) * (below - above)));

    public Sphere Bounds { get; } = new(
        foot + Vector3.Transform(Vector3.UnitY * (height / 2f), turn), new Vector2(MathF.Max(below, above), height / 2f).Length());

    public float GetDistance(Vector3 point)
    {
        Vector3 inside = Vector3.Transform(point - foot, back);
        float radius = float.Lerp(below, above, Math.Clamp(inside.Y / height, 0f, 1f));
        float fromSide = (new Vector2(inside.X, inside.Z).Length() - radius) * slant;
        Vector2 outside = new Vector2(fromSide, MathF.Abs(inside.Y - (height / 2f)) - (height / 2f)) + new Vector2(roundness);
        return Vector2.Max(outside, Vector2.Zero).Length() + MathF.Min(MathF.Max(outside.X, outside.Y), 0f) - roundness;
    }
}

/// <summary>A shape at another place. It can be turned and mirrored too, but it keeps its size.</summary>
internal sealed class MovedShape : IRoundShape
{
    private readonly IRoundShape shape;
    private readonly Matrix4x4 back;

    /// <param name="shape">The shape.</param>
    /// <param name="move">Where it goes.</param>
    public MovedShape(IRoundShape shape, Matrix4x4 move)
    {
        this.shape = shape;
        back = Matrix4x4.Invert(move, out Matrix4x4 inverse) ? inverse : throw new ArgumentException("The shape would be flat.", nameof(move));
        Bounds = shape.Bounds with { Center = Vector3.Transform(shape.Bounds.Center, move) };
    }

    public Sphere Bounds { get; }

    public float GetDistance(Vector3 point)
    {
        return shape.GetDistance(Vector3.Transform(point, back));
    }
}

/// <summary>Only what two shapes have in common, such as the tiles of a roof that end where the roof does.</summary>
internal sealed class CutShape(IRoundShape shape, IRoundShape within) : IRoundShape
{
    public Sphere Bounds => shape.Bounds;

    public float GetDistance(Vector3 point)
    {
        return MathF.Max(shape.GetDistance(point), within.GetDistance(point));
    }
}
