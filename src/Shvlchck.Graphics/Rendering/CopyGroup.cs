// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Neighboring copies or blades of grass that are drawn or left out together.</summary>
/// <param name="First">The place of the first one.</param>
/// <param name="Count">How many there are.</param>
/// <param name="Center">The middle of a ball around all their places.</param>
/// <param name="Radius">The radius of this ball. It does not count how large each of them is.</param>
/// <param name="LargestScale">How much larger than usual the largest one is.</param>
internal readonly record struct CopyGroup(int First, int Count, Vector3 Center, float Radius, float LargestScale)
{
    public static CopyGroup Around(ReadOnlySpan<MeshCopy> copies, int first)
    {
        Vector3 least = copies[0].Position;
        Vector3 most = least;
        float largest = 0f;

        foreach (ref readonly MeshCopy copy in copies)
        {
            least = Vector3.Min(least, copy.Position);
            most = Vector3.Max(most, copy.Position);
            largest = MathF.Max(largest, MathF.Max(copy.Scale.X, MathF.Max(copy.Scale.Y, copy.Scale.Z)));
        }

        return new CopyGroup(first, copies.Length, (least + most) / 2f, Vector3.Distance(least, most) / 2f, largest);
    }

    public static CopyGroup Around(ReadOnlySpan<GrassBlade> blades, int first)
    {
        Vector3 least = blades[0].Position;
        Vector3 most = least;

        foreach (ref readonly GrassBlade blade in blades)
        {
            least = Vector3.Min(least, blade.Position);
            most = Vector3.Max(most, blade.Position);
        }

        return new CopyGroup(first, blades.Length, (least + most) / 2f, Vector3.Distance(least, most) / 2f, LargestScale: 1f);
    }
}
