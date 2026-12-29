// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Finds out which water of a frame has the mirror, and which water is between the viewer and a place.</summary>
internal static class WaterFinder
{
    /// <summary>
    /// Finds the water whose mirror shows the world: the first one that mirrors, that is no sea, that the viewer sees from above, and that can be on the
    /// picture.
    /// </summary>
    /// <returns>Its place in the list, or null when the frame needs no mirror.</returns>
    public static int? FindMirror(ReadOnlySpan<WaterInstance> waters, in CameraPose camera, float aspectRatio)
    {
        if (waters.IsEmpty || camera.Eye is not Vector3 eye)
        {
            return null;
        }

        Matrix4x4 worldToClip = camera.GetWorldToClip(aspectRatio);

        for (int index = 0; index < waters.Length; index++)
        {
            ref readonly WaterInstance water = ref waters[index];

            if (water.Waves is null && water.Look.Mirror > 0f && eye.Y > water.Area.Height && CanBeSeen(water.Area, worldToClip))
            {
                return index;
            }
        }

        return null;
    }

    /// <summary>Whether a see-through thing is behind the surface of a water on its layer, so that the water must cover it.</summary>
    public static bool IsBehindWater(ReadOnlySpan<WaterInstance> waters, Vector3 eye, Vector3 place, int layer)
    {
        foreach (ref readonly WaterInstance water in waters)
        {
            if (water.Layer == layer && water.IsBetween(eye, place))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether not all corners are beyond the same edge of the picture. It is also true for a few areas that nobody sees.</summary>
    private static bool CanBeSeen(in LevelArea area, in Matrix4x4 worldToClip)
    {
        ReadOnlySpan<Vector4> corners =
        [
            Vector4.Transform(new Vector3(area.Low.X, area.Height, area.Low.Y), worldToClip),
            Vector4.Transform(new Vector3(area.High.X, area.Height, area.Low.Y), worldToClip),
            Vector4.Transform(new Vector3(area.Low.X, area.Height, area.High.Y), worldToClip),
            Vector4.Transform(new Vector3(area.High.X, area.Height, area.High.Y), worldToClip),
        ];

        bool isLeft = true;
        bool isRight = true;
        bool isBelow = true;
        bool isAbove = true;
        bool isBehind = true;

        foreach (Vector4 corner in corners)
        {
            isLeft &= corner.X < -corner.W;
            isRight &= corner.X > corner.W;
            isBelow &= corner.Y < -corner.W;
            isAbove &= corner.Y > corner.W;
            isBehind &= corner.W <= 0f;
        }

        return !(isLeft || isRight || isBelow || isAbove || isBehind);
    }
}
