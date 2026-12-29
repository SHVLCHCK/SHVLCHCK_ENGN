// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Breaking;

/// <summary>One flat side of a piece while a mesh is being cut. Seen from outside, its corners run counterclockwise.</summary>
internal sealed record CutSide(List<CutCorner> Corners)
{
    private const int FewestCorners = 3;

    /// <summary>Gives the part on the near side of a plane, or null when nothing is left.</summary>
    /// <param name="direction">Which way the plane looks, with a length of 1.</param>
    /// <param name="border">How far away the plane is in that direction.</param>
    /// <param name="nearness">How near to the plane a corner counts as on it.</param>
    /// <param name="onCut">Gets the places where the side touches the plane.</param>
    public CutSide? CutOff(ExactPoint direction, double border, double nearness, List<ExactPoint> onCut)
    {
        List<CutCorner> kept = [];
        bool hasInside = false;

        for (int index = 0; index < Corners.Count; index++)
        {
            CutCorner from = Corners[index];
            CutCorner to = Corners[(index + 1) % Corners.Count];
            double fromSide = FindSide(from, direction, border, nearness);
            double toSide = FindSide(to, direction, border, nearness);
            hasInside |= fromSide < 0.0;

            if (fromSide <= 0.0)
            {
                kept.Add(from);
            }

            if (fromSide == 0.0)
            {
                onCut.Add(from.Position);
            }

            if ((fromSide < 0.0 && toSide > 0.0) || (fromSide > 0.0 && toSide < 0.0))
            {
                // Both pieces beside the cut go the same way along the edge, so that they find exactly the same place.
                CutCorner between = fromSide < 0.0
                    ? CutCorner.Between(from, to, fromSide / (fromSide - toSide))
                    : CutCorner.Between(to, from, toSide / (toSide - fromSide));
                kept.Add(between);
                onCut.Add(between.Position);
            }
        }

        return hasInside && kept.Count >= FewestCorners ? new CutSide(kept) : null;
    }

    /// <summary>Makes the side that closes a cut, or gives null when the plane only touches the piece.</summary>
    /// <param name="onCut">The places on the plane, in any order and more than once.</param>
    /// <param name="direction">Which way the plane looks.</param>
    /// <param name="color">The color of what was inside.</param>
    /// <param name="scale">About how large the whole mesh is. The texture comes once in this length.</param>
    public static CutSide? TryClose(List<ExactPoint> onCut, ExactPoint direction, Color color, double scale)
    {
        List<ExactPoint> places = LeaveOutTwins(onCut, scale * 0.000001);

        if (places.Count < FewestCorners)
        {
            return null;
        }

        ExactPoint middle = default;

        foreach (ExactPoint place in places)
        {
            middle += place * (1.0 / places.Count);
        }

        ExactPoint aside = Math.Abs(direction.Y) < 0.9 ? new ExactPoint(0.0, 1.0, 0.0) : new ExactPoint(1.0, 0.0, 0.0);
        ExactPoint right = ExactPoint.Cross(aside, direction);
        right *= 1.0 / Math.Sqrt(right.LengthSquared);
        ExactPoint up = ExactPoint.Cross(direction, right);
        Vector3 normal = direction.ToVector();
        List<CutCorner> corners = [];

        foreach (ExactPoint place in places.OrderBy(place => Math.Atan2(ExactPoint.Dot(place - middle, up), ExactPoint.Dot(place - middle, right))))
        {
            Vector2 onTexture = new((float)(ExactPoint.Dot(place, right) / scale), (float)(-ExactPoint.Dot(place, up) / scale));
            corners.Add(new CutCorner(place, onTexture, color, normal));
        }

        return new CutSide(corners);
    }

    private static List<ExactPoint> LeaveOutTwins(List<ExactPoint> places, double nearness)
    {
        List<ExactPoint> different = [];

        foreach (ExactPoint place in places)
        {
            if (!different.Exists(other => (other - place).LengthSquared < nearness * nearness))
            {
                different.Add(place);
            }
        }

        return different;
    }

    private static double FindSide(in CutCorner corner, ExactPoint direction, double border, double nearness)
    {
        double side = ExactPoint.Dot(corner.Position, direction) - border;
        return Math.Abs(side) < nearness ? 0.0 : side;
    }
}
