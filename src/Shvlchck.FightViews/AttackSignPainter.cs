// 261231_code
// 261231_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.FightViews;

/// <summary>Draws signs that lie on the ground of a 3D world: above the ground and everything on it, and below everybody.</summary>
/// <param name="look">How they look.</param>
/// <param name="toWorld">Puts a place of the map and a height above the ground into the world.</param>
internal sealed class AttackSignPainter(AttackSignLook look, Func<Vector2, float, Vector3> toWorld)
{
    /// <summary>High enough above soft ground and dark spots not to flicker, and too low to be seen.</summary>
    private const float AboveGround = 0.02f;

    private readonly List<RibbonEdge> band = [];

    /// <summary>Draws the sign of an attack that has not hit yet.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="outline">What the attack will hit.</param>
    /// <param name="progress">How much of the warning is over, from 0 to 1.</param>
    public void DrawWarning(Frame frame, AttackSignOutline outline, float progress)
    {
        DrawBand(frame, outline.Edges, 0f, 1f, look.Area);
        DrawBand(frame, outline.Edges, 0f, progress, look.Growing);
        DrawLine(frame, outline);
    }

    /// <summary>Draws the sign of an attack that hits right now.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="outline">What the attack hits.</param>
    /// <param name="progress">How much of the blow is over, from 0 to 1.</param>
    public void DrawHit(Frame frame, AttackSignOutline outline, float progress)
    {
        DrawBand(frame, outline.Edges, 0f, 1f, look.Hits with { Alpha = look.Hits.Alpha * (1f - progress) });
        DrawLine(frame, outline);
    }

    /// <summary>Fills the ground between two parts of the way from the inside to the edge.</summary>
    private void DrawBand(Frame frame, ReadOnlySpan<AttackSignEdge> edges, float from, float to, Color color)
    {
        band.Clear();

        foreach (ref readonly AttackSignEdge edge in edges)
        {
            band.Add(new RibbonEdge(
                toWorld(Vector2.Lerp(edge.Inner, edge.Outer, from), AboveGround), toWorld(Vector2.Lerp(edge.Inner, edge.Outer, to), AboveGround), color));
        }

        DrawBand(frame, color);
    }

    private void DrawLine(Frame frame, AttackSignOutline outline)
    {
        ReadOnlySpan<AttackSignEdge> edges = outline.Edges;
        band.Clear();

        foreach (ref readonly AttackSignEdge edge in edges)
        {
            band.Add(new RibbonEdge(toWorld(GoInside(edge), AboveGround), toWorld(edge.Outer, AboveGround), look.Line));
        }

        DrawBand(frame, look.Line);

        if (outline.HasSides)
        {
            DrawSide(frame, edges[0], edges[^1].Outer);
            DrawSide(frame, edges[^1], edges[0].Outer);
        }
    }

    /// <summary>Draws the straight side of a slice, which lies inside of it.</summary>
    private void DrawSide(Frame frame, in AttackSignEdge side, Vector2 otherEnd)
    {
        Vector2 way = side.Outer - side.Inner;
        Vector2 across = new Vector2(-way.Y, way.X) / MathF.Max(way.Length(), look.LineWidth);
        Vector2 inside = across * (MathF.Sign(Vector2.Dot(across, otherEnd - side.Inner)) * look.LineWidth);
        band.Clear();
        band.Add(new RibbonEdge(toWorld(side.Inner + inside, AboveGround), toWorld(side.Inner, AboveGround), look.Line));
        band.Add(new RibbonEdge(toWorld(side.Outer + inside, AboveGround), toWorld(side.Outer, AboveGround), look.Line));
        DrawBand(frame, look.Line);
    }

    private Vector2 GoInside(in AttackSignEdge edge)
    {
        Vector2 way = edge.Inner - edge.Outer;
        float length = way.Length();
        return length <= look.LineWidth ? edge.Inner : edge.Outer + (way / length * look.LineWidth);
    }

    private void DrawBand(Frame frame, Color color)
    {
        Ribbon ribbon = new()
        {
            HotColor = color,
            Heat = 0f,
            LightCover = 1f,
            Look = new PaintingLook { HasHardEdges = true },
            IsBelowOthers = true,
        };
        frame.Draw(ribbon, CollectionsMarshal.AsSpan(band));
    }
}
