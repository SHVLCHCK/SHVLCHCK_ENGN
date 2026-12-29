// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A large picture of a curve whose points somebody can add, move and remove, with the mouse or the keyboard.</summary>
internal sealed class CurveEditor
{
    private const float PictureHeight = 120f;
    private const float PointSize = 11f;

    /// <summary>How far beside a point the mouse can be.</summary>
    private const float Reach = 11f;

    /// <summary>Two points cannot be at the same moment, because a curve has one height there.</summary>
    private const float LeastDistance = 0.01f;

    private const float HighestValue = 10f;

    /// <summary>More of them could not be told apart in the picture.</summary>
    private const int MostPoints = 24;

    /// <summary>How far one press of a key moves a point: along the time, and as a part of the height of the picture.</summary>
    private const float KeyStep = 0.02f;

    private readonly KeyChange keyChange = new();
    private string shownPlace = "";
    private IReadOnlyList<CurvePoint> points = [];
    private EffectCurve curve = new([]);
    private float top = 1f;
    private int chosen;
    private string pointName = "";
    private bool isPressed;
    private bool wasMoved;
    private Vector2 lastMouse;

    /// <summary>Whether somebody moves a point at the moment. All of it is one change.</summary>
    public bool IsDragging => (isPressed && wasMoved) || keyChange.IsGoingOn;

    /// <summary>Where the curve is on the screen, from its first point to its last one, for tests.</summary>
    public ScreenArea Picture { get; private set; }

    /// <summary>Describes the picture and what can be done with the chosen point.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="input">What the player does.</param>
    /// <param name="place">The place of the number, such as smoke.size.</param>
    /// <param name="shown">The points of its curve.</param>
    /// <returns>The new points when somebody changed something in this step, or null.</returns>
    public CurvePoint[]? Show(ToolScreen screen, InputState input, string place, IReadOnlyList<CurvePoint> shown)
    {
        keyChange.Step();
        Read(place, shown);
        OwnControl control = screen.AddOwnControl("Curve", 0f, PictureHeight);
        screen.Hint("Click to add a point, and drag a point to move it. With the keyboard, Enter goes to the next point, the arrow keys move it, and Delete removes it.");
        ScreenArea inner = control.Area.Shrink(PointSize / 2f * screen.Scale);
        Picture = inner;

        // The mouse was down until now when it clicked. Otherwise the click came from a key, wherever the mouse rests.
        bool wasKey = control.WasClicked && !isPressed;
        CurvePoint[]? changed = UseMouse(control, input, inner, screen.Scale);

        if (control.HasFocus && !control.IsHeld)
        {
            changed ??= UseKeys(screen, isNext: wasKey);
        }

        Paint(screen, control.Area, inner);
        return changed ?? ShowPoint(screen);
    }

    private void Read(string place, IReadOnlyList<CurvePoint> shown)
    {
        if (ReferenceEquals(shown, points) && place == shownPlace)
        {
            return;
        }

        if (place != shownPlace)
        {
            chosen = 0;
            isPressed = false;
            keyChange.Settle();
        }

        shownPlace = place;
        points = shown;
        curve = new EffectCurve(shown);
        chosen = Math.Clamp(chosen, 0, shown.Count - 1);
        NamePoint();

        // The picture keeps its scale while somebody drags. Otherwise the point would run away from the mouse.
        if (!isPressed)
        {
            FitTop();
        }
    }

    private void FitTop()
    {
        ReadOnlySpan<float> heights = [1f, 2f, 5f, HighestValue];
        float highest = points.Max(point => point.Value);
        top = HighestValue;

        foreach (float height in heights)
        {
            if (highest <= height)
            {
                top = height;
                return;
            }
        }
    }

    private void Choose(int index)
    {
        chosen = index;
        NamePoint();
    }

    private void NamePoint()
    {
        pointName = $"Point {chosen + 1} of {points.Count}";
    }

    private bool IsEnd(int index)
    {
        return index == 0 || index == points.Count - 1;
    }

    private CurvePoint[]? UseMouse(OwnControl control, InputState input, ScreenArea inner, float scale)
    {
        if (!control.IsHeld || input.MousePosition is not Vector2 mouse || inner.IsEmpty)
        {
            if (isPressed)
            {
                isPressed = false;
                FitTop();
            }

            return null;
        }

        bool isNew = !isPressed;
        isPressed = true;

        if (isNew)
        {
            wasMoved = false;
            lastMouse = mouse;
            keyChange.Settle();

            if (FindPoint(mouse, inner, Reach * scale) is int found)
            {
                Choose(found);
                return null;
            }

            wasMoved = true;
            return Add(FindValue(mouse, inner));
        }

        if (mouse == lastMouse)
        {
            return null;
        }

        lastMouse = mouse;
        wasMoved = true;
        CurvePoint wanted = FindValue(mouse, inner);
        return Move(wanted.At, wanted.Value);
    }

    private CurvePoint[]? UseKeys(ToolScreen screen, bool isNext)
    {
        if (isNext)
        {
            keyChange.Settle();
            Choose((chosen + 1) % points.Count);
        }

        if (screen.WasKeyPressed(EditingKey.Delete) || screen.WasKeyPressed(EditingKey.Backspace))
        {
            return Remove();
        }

        float along = (screen.WasKeyPressed(EditingKey.Right) ? KeyStep : 0f) - (screen.WasKeyPressed(EditingKey.Left) ? KeyStep : 0f);
        float up = (screen.WasKeyPressed(EditingKey.Up) ? KeyStep : 0f) - (screen.WasKeyPressed(EditingKey.Down) ? KeyStep : 0f);

        if (along == 0f && up == 0f)
        {
            return null;
        }

        CurvePoint point = points[chosen];
        CurvePoint[]? moved = Move(point.At + along, point.Value + (up * top));

        if (moved is not null)
        {
            keyChange.Begin();
        }

        return moved;
    }

    /// <summary>Shows exact numbers for the chosen point, and buttons for whoever does not know the keys.</summary>
    private CurvePoint[]? ShowPoint(ToolScreen screen)
    {
        const float StepOfFields = 0.01f;
        CurvePoint point = points[chosen];
        CurvePoint[]? changed = null;
        screen.Note(pointName);
        float at = point.At;
        float value = point.Value;
        screen.BeginDisabled(IsEnd(chosen));

        if (screen.NumberField("When##curve", ref at, 0f, 1f, StepOfFields))
        {
            changed = Move(at, value);
        }

        screen.Hint("0 is the beginning, and 1 the end. The first and the last point stay there.");
        screen.EndDisabled();

        if (screen.NumberField("Times##curve", ref value, 0f, HighestValue, StepOfFields))
        {
            changed = Move(point.At, value);
        }

        screen.Hint("By how much the number is multiplied then.");
        screen.BeginDisabled(points.Count >= MostPoints);

        if (screen.Button("Add a point"))
        {
            changed = AddBeside();
        }

        screen.Hint("Adds one in the middle between this point and the next.");
        screen.EndDisabled();
        screen.SameLine();
        screen.BeginDisabled(IsEnd(chosen));

        if (screen.Button("Remove it"))
        {
            changed = Remove();
        }

        screen.EndDisabled();
        return changed;
    }

    private int? FindPoint(Vector2 mouse, ScreenArea inner, float reach)
    {
        int? found = null;
        float nearest = reach;

        for (int index = 0; index < points.Count; index++)
        {
            float distance = Vector2.Distance(mouse, FindPlace(points[index], inner));

            if (distance <= nearest)
            {
                nearest = distance;
                found = index;
            }
        }

        return found;
    }

    private Vector2 FindPlace(CurvePoint point, ScreenArea inner)
    {
        return new Vector2(inner.Left + (point.At * inner.Width), inner.Bottom - (Math.Min(1f, point.Value / top) * inner.Height));
    }

    private CurvePoint FindValue(Vector2 mouse, ScreenArea inner)
    {
        return new CurvePoint { At = (mouse.X - inner.Left) / inner.Width, Value = (inner.Bottom - mouse.Y) / inner.Height * top };
    }

    /// <summary>Adds a point where nothing is yet, and chooses it.</summary>
    private CurvePoint[]? Add(CurvePoint added)
    {
        int next = 1;

        while (next < points.Count - 1 && points[next].At < added.At)
        {
            next++;
        }

        // Close beside another point, there is no room for one more.
        float least = points[next - 1].At + LeastDistance;
        float most = points[next].At - LeastDistance;

        if (least > most || points.Count >= MostPoints)
        {
            return null;
        }

        CurvePoint[] changed = [.. points.Take(next), Limit(added.At, added.Value, least, most), .. points.Skip(next)];
        chosen = next;
        return changed;
    }

    private CurvePoint[]? AddBeside()
    {
        int from = Math.Min(chosen, points.Count - 2);
        float middle = (points[from].At + points[from + 1].At) / 2f;
        return Add(new CurvePoint { At = middle, Value = curve.GetValue(middle) });
    }

    private CurvePoint[]? Move(float at, float value)
    {
        CurvePoint before = points[chosen];
        CurvePoint after = IsEnd(chosen)
            ? Limit(before.At, value, before.At, before.At)
            : Limit(at, value, points[chosen - 1].At + LeastDistance, points[chosen + 1].At - LeastDistance);

        if (after == before)
        {
            return null;
        }

        CurvePoint[] changed = [.. points];
        changed[chosen] = after;
        return changed;
    }

    private CurvePoint[]? Remove()
    {
        if (IsEnd(chosen))
        {
            return null;
        }

        CurvePoint[] left = [.. points.Where((_, index) => index != chosen)];
        chosen--;
        return left;
    }

    /// <summary>Rounds a point, and keeps it between its neighbors.</summary>
    private static CurvePoint Limit(float at, float value, float least, float most)
    {
        const int Decimals = 3;
        return new CurvePoint
        {
            // Two points of a file can be closer to each other than the editor puts them.
            At = least > most ? least : Math.Clamp((float)Math.Round(at, Decimals), least, most),
            Value = Math.Clamp((float)Math.Round(value, Decimals), 0f, HighestValue),
        };
    }

    private void Paint(ToolScreen screen, ScreenArea area, ScreenArea inner)
    {
        const float LineHeight = 2f;
        const float FillStrength = 0.25f;
        PanelColors colors = screen.Style.Colors;
        screen.PaintBox(area, colors.Field, hasRoundCorners: true);

        if (inner.IsEmpty)
        {
            return;
        }

        float line = LineHeight * screen.Scale;

        // At this height, the number is as it is written.
        float usual = inner.Bottom - (inner.Height / top);
        screen.PaintBox(new ScreenArea(inner.Left, usual, inner.Width, MathF.Max(1f, line / 2f)), colors.Line);
        int columns = Math.Max(1, (int)(inner.Width / line));
        float width = inner.Width / columns;
        float before = FindTop(0f);

        for (int column = 0; column < columns; column++)
        {
            // Each column reaches to the height of the next one, so that a steep line has no gaps.
            float after = FindTop((column + 1f) / columns);
            float high = Math.Min(before, after);
            float left = inner.Left + (column * width);
            screen.PaintBox(new ScreenArea(left, high, width, inner.Bottom - high), colors.On with { Alpha = FillStrength });
            screen.PaintBox(new ScreenArea(left, high, width, MathF.Abs(after - before) + line), colors.On);
            before = after;
        }

        for (int index = 0; index < points.Count; index++)
        {
            PaintPoint(screen, FindPlace(points[index], inner), index == chosen ? colors.Text : colors.On);
        }

        float FindTop(float share)
        {
            return inner.Bottom - (Math.Min(1f, curve.GetValue(share) / top) * inner.Height);
        }
    }

    private static void PaintPoint(ToolScreen screen, Vector2 middle, Color color)
    {
        const float RimWidth = 1.5f;
        float size = PointSize * screen.Scale;
        ScreenArea outer = new(middle.X - (size / 2f), middle.Y - (size / 2f), size, size);
        screen.PaintBox(outer, screen.Style.Colors.Field, hasRoundCorners: true);
        screen.PaintBox(outer.Shrink(RimWidth * screen.Scale), color, hasRoundCorners: true);
    }
}
