// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>
/// Small handles in the view. One moves the place of the effect, which is its lamp when it has one, and the one above it raises it. A
/// second pair does the same with the point to which an effect flies or shines.
/// </summary>
internal sealed class PlaceGrip
{
    /// <summary>How far one press of a key moves a point, in units of the world.</summary>
    private const float KeyStep = 0.25f;

    private const float HandleSize = 15f;
    private const float RaiserSize = 11f;
    private const float RaiserDistance = 46f;

    /// <summary>How far beside a handle the mouse can be, because a small thing that moves is hard to hit.</summary>
    private const float Reach = 17f;

    private Held held;
    private StagePoint point;
    private Vector2 grabbedAt;
    private Vector2 spotWhenGrabbed;
    private Vector2 lastMouse;

    private enum Held
    {
        Nothing,
        Point,
        Raiser,

        /// <summary>The mouse went down beside the handles, so it moves nothing until it is let go.</summary>
        Beside,
    }

    /// <summary>Shows the handles and moves the points. Call it in the area of the view, after its picture.</summary>
    public void Show(ToolScreen screen, InputState input, EffectStage stage, ScreenArea area)
    {
        if (!stage.CanMove || area.IsEmpty)
        {
            held = Held.Nothing;
            stage.IsCameraHeld = false;
            return;
        }

        point = stage.HasSecondPoint ? point : StagePoint.Place;
        ScreenSize view = new((int)area.Width, (int)area.Height);
        Vector2 corner = new(area.Left, area.Top);
        OwnControl control = screen.AddOwnControl(stage.Rooms is not null ? "rooms" : stage.HasLamp ? "lamp" : "place", 0f, 0f);
        bool wasDoubleClicked = control.WasDoubleClicked && held is Held.Point or Held.Raiser;

        if (control.HasFocus)
        {
            UseKeys(screen, stage, isNext: control.WasClicked && !control.IsHovered);
        }

        if (wasDoubleClicked)
        {
            stage.PutBack(point);
        }

        UseMouse(control.IsHeld, input.MousePosition - corner, screen.Scale, stage, view);
        stage.IsCameraHeld = held is Held.Point or Held.Raiser;

        // They would only cover the effect while nobody wants to move it.
        if (control.IsHovered || control.IsHeld || control.HasFocus)
        {
            Paint(screen, input.MousePosition - corner, corner, stage, view);
        }
    }

    private static ReadOnlySpan<StagePoint> FindPoints(EffectStage stage)
    {
        return stage.HasSecondPoint ? [StagePoint.Place, StagePoint.Second] : [StagePoint.Place];
    }

    private static Vector2 FindRaiser(Vector2 place, float scale)
    {
        return place - new Vector2(0f, RaiserDistance * scale);
    }

    /// <summary>Finds the handle at the mouse.</summary>
    private static (StagePoint Point, Held Handle) FindHandle(Vector2 mouse, float scale, EffectStage stage, ScreenSize view)
    {
        float reach = Reach * scale;

        // The second point is drawn over the first one, so it is also found first.
        for (int index = FindPoints(stage).Length - 1; index >= 0; index--)
        {
            StagePoint found = FindPoints(stage)[index];

            if (stage.FindInView(found, view) is not Vector2 place)
            {
                continue;
            }

            if (Vector2.Distance(mouse, place) <= reach)
            {
                return (found, Held.Point);
            }

            if (stage.CanRaise && Vector2.Distance(mouse, FindRaiser(place, scale)) <= reach)
            {
                return (found, Held.Raiser);
            }
        }

        return (StagePoint.Place, Held.Beside);
    }

    private void UseKeys(ToolScreen screen, EffectStage stage, bool isNext)
    {
        if (isNext && stage.HasSecondPoint)
        {
            point = point == StagePoint.Place ? StagePoint.Second : StagePoint.Place;
        }

        ReadOnlySpan<(EditingKey Key, Vector3 Way)> ways =
        [
            (EditingKey.Left, -Vector3.UnitX),
            (EditingKey.Right, Vector3.UnitX),
            (EditingKey.Up, -Vector3.UnitZ),
            (EditingKey.Down, Vector3.UnitZ),
            (EditingKey.PageUp, Vector3.UnitY),
            (EditingKey.PageDown, -Vector3.UnitY),
        ];

        foreach ((EditingKey key, Vector3 way) in ways)
        {
            if (screen.WasKeyPressed(key))
            {
                stage.MoveBy(point, way * KeyStep);
            }
        }

        if (screen.WasKeyPressed(EditingKey.Home))
        {
            stage.PutBack(point);
        }
    }

    private void UseMouse(bool isHeld, Vector2? mousePlace, float scale, EffectStage stage, ScreenSize view)
    {
        if (!isHeld || mousePlace is not Vector2 mouse)
        {
            held = Held.Nothing;
            return;
        }

        if (held == Held.Nothing)
        {
            Grab(mouse, scale, stage, view);
        }
        else if (held == Held.Point && mouse != lastMouse)
        {
            stage.MoveTo(point, spotWhenGrabbed + mouse - grabbedAt, view);
        }
        else if (held == Held.Raiser && mouse != lastMouse)
        {
            stage.Raise(point, lastMouse.Y - mouse.Y, view);
        }

        lastMouse = mouse;
    }

    private void Grab(Vector2 mouse, float scale, EffectStage stage, ScreenSize view)
    {
        (StagePoint found, held) = FindHandle(mouse, scale, stage, view);

        // What follows the mouse is the spot on the ground below. A plane at the height of the point could be level with the eye.
        if (held != Held.Beside && stage.FindInView(found, view, isOnGround: true) is Vector2 spot)
        {
            point = found;
            grabbedAt = mouse;
            spotWhenGrabbed = spot;
        }
        else
        {
            held = Held.Beside;
        }
    }

    private void Paint(ToolScreen screen, Vector2? mousePlace, Vector2 corner, EffectStage stage, ScreenSize view)
    {
        PanelColors colors = screen.Style.Colors;
        float scale = screen.Scale;

        foreach (StagePoint found in FindPoints(stage))
        {
            if (stage.FindInView(found, view) is not Vector2 place)
            {
                continue;
            }

            Vector2 middle = corner + place;
            bool isMine = found == point;
            Color still = found == StagePoint.Second ? colors.Focus : colors.Text;

            if (stage.CanRaise)
            {
                Vector2 raiser = FindRaiser(middle, scale);
                screen.PaintBox(new ScreenArea(middle.X - scale, raiser.Y, 2f * scale, middle.Y - raiser.Y), still with { Alpha = 0.6f });
                PaintHandle(screen, raiser, RaiserSize * scale, isMine && held == Held.Raiser ? colors.On : still);
            }

            PaintHandle(screen, middle, HandleSize * scale, isMine && held == Held.Point ? colors.On : still);
        }

        ShowHint(screen, mousePlace, stage, view);
    }

    /// <summary>Explains the handles when the mouse is at one of them. Elsewhere in the view, a hint would only cover the effect.</summary>
    private static void ShowHint(ToolScreen screen, Vector2? mousePlace, EffectStage stage, ScreenSize view)
    {
        if (mousePlace is not Vector2 mouse || FindHandle(mouse, screen.Scale, stage, view) is not (StagePoint found, not Held.Beside))
        {
            return;
        }

        if (stage.Rooms is RoomsScene rooms)
        {
            screen.Hint(found == StagePoint.Second || rooms.MovesByItself
                ? "Drag the listener, also into another room or into the yard. A double-click puts it back."
                : "Drag what makes the noise, also into another room or into the yard. A double-click puts it back.");
            return;
        }

        screen.Hint((found, stage.CanRaise) switch
        {
            (StagePoint.Second, true) => "Drag this point to where the effect flies or shines. The small handle above it raises it. A double-click puts it back.",
            (StagePoint.Second, false) => "Drag this point to where the effect flies or shines. A double-click puts it back.",
            (_, true) => "Drag it to move the effect. The small handle above it raises it. A double-click puts it back.",
            _ => "Drag it to move the effect. A double-click puts it back.",
        });
    }

    private static void PaintHandle(ToolScreen screen, Vector2 middle, float size, Color color)
    {
        float outer = size * 1.4f;
        screen.PaintBox(new ScreenArea(middle.X - (outer / 2f), middle.Y - (outer / 2f), outer, outer), new Color(0f, 0f, 0f, 0.6f), hasRoundCorners: true);
        screen.PaintBox(new ScreenArea(middle.X - (size / 2f), middle.Y - (size / 2f), size, size), color, hasRoundCorners: true);
    }
}
