// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Two small handles in the view of an effect with a lamp. One moves it over the ground, and the one above it raises it.</summary>
internal sealed class LampGrip
{
    /// <summary>How far one press of a key moves the lamp, in units of the world.</summary>
    private const float KeyStep = 0.25f;

    private const float HandleSize = 15f;
    private const float RaiserSize = 11f;
    private const float RaiserDistance = 46f;

    /// <summary>How far beside a handle the mouse can be, because a small thing that moves is hard to hit.</summary>
    private const float Reach = 17f;

    private Held held;
    private Vector2 grabbedAt;
    private Vector2 lampWhenGrabbed;
    private Vector2 lastMouse;

    private enum Held
    {
        Nothing,
        Lamp,
        Raiser,

        /// <summary>The mouse went down beside the handles, so it moves nothing until it is let go.</summary>
        Beside,
    }

    /// <summary>Shows the handles and moves the lamp. Call it in the area of the view, after its picture.</summary>
    public void Show(ToolScreen screen, InputState input, EffectStage stage, ScreenArea area)
    {
        if (!stage.CanMoveLamp || area.IsEmpty)
        {
            held = Held.Nothing;
            stage.IsCameraHeld = false;
            return;
        }

        ScreenSize view = new((int)area.Width, (int)area.Height);
        Vector2 corner = new(area.Left, area.Top);
        OwnControl control = screen.AddOwnControl("lamp", 0f, 0f);

        if (control.HasFocus)
        {
            UseKeys(screen, stage);
        }

        if (control.WasDoubleClicked && held is Held.Lamp or Held.Raiser)
        {
            stage.PutBack();
        }

        UseMouse(control.IsHeld, input.MousePosition - corner, screen.Scale, stage, view);
        stage.IsCameraHeld = held is Held.Lamp or Held.Raiser;

        // They would only cover the lamp while nobody wants to move it.
        if ((control.IsHovered || control.IsHeld || control.HasFocus) && stage.FindLampInView(view) is Vector2 lamp)
        {
            Paint(screen, corner + lamp, stage.CanRaiseLamp);
            ShowHint(screen, input.MousePosition - corner, lamp, stage.CanRaiseLamp);
        }
    }

    private static void UseKeys(ToolScreen screen, EffectStage stage)
    {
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
                stage.MoveLampBy(way * KeyStep);
            }
        }

        if (screen.WasKeyPressed(EditingKey.Home))
        {
            stage.PutBack();
        }
    }

    /// <summary>Finds the handle at the mouse.</summary>
    private static Held FindHandle(Vector2 mouse, Vector2 lamp, float scale, bool canRaise)
    {
        float reach = Reach * scale;

        if (Vector2.Distance(mouse, lamp) <= reach)
        {
            return Held.Lamp;
        }

        return canRaise && Vector2.Distance(mouse, FindRaiser(lamp, scale)) <= reach ? Held.Raiser : Held.Beside;
    }

    private static Vector2 FindRaiser(Vector2 lamp, float scale)
    {
        return lamp - new Vector2(0f, RaiserDistance * scale);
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
        else if (held == Held.Lamp && mouse != lastMouse)
        {
            stage.MoveLampTo(lampWhenGrabbed + mouse - grabbedAt, view);
        }
        else if (held == Held.Raiser && mouse != lastMouse)
        {
            stage.RaiseLamp(lastMouse.Y - mouse.Y, view);
        }

        lastMouse = mouse;
    }

    private void Grab(Vector2 mouse, float scale, EffectStage stage, ScreenSize view)
    {
        held = Held.Beside;

        // What follows the mouse is the spot below the lamp. A plane at the height of the lamp could be level with the eye.
        if (stage.FindLampInView(view) is Vector2 lamp && stage.FindLampInView(view, isOnGround: true) is Vector2 spot)
        {
            held = FindHandle(mouse, lamp, scale, stage.CanRaiseLamp);
            grabbedAt = mouse;
            lampWhenGrabbed = spot;
        }
    }

    private void Paint(ToolScreen screen, Vector2 lamp, bool canRaise)
    {
        PanelColors colors = screen.Style.Colors;
        float scale = screen.Scale;

        if (canRaise)
        {
            Vector2 raiser = FindRaiser(lamp, scale);
            screen.PaintBox(new ScreenArea(lamp.X - scale, raiser.Y, 2f * scale, lamp.Y - raiser.Y), colors.Text with { Alpha = 0.6f });
            PaintHandle(screen, raiser, RaiserSize * scale, held == Held.Raiser ? colors.On : colors.Text);
        }

        PaintHandle(screen, lamp, HandleSize * scale, held == Held.Lamp ? colors.On : colors.Text);
    }

    /// <summary>Explains the handles when the mouse is at one of them. Elsewhere in the view, a hint would only cover the effect.</summary>
    private static void ShowHint(ToolScreen screen, Vector2? mousePlace, Vector2 lamp, bool canRaise)
    {
        if (mousePlace is Vector2 mouse && FindHandle(mouse, lamp, screen.Scale, canRaise) != Held.Beside)
        {
            screen.Hint(canRaise
                ? "Drag the lamp to move it. The small handle above it raises it. A double-click puts it back."
                : "Drag the lamp to move it. A double-click puts it back.");
        }
    }

    private static void PaintHandle(ToolScreen screen, Vector2 middle, float size, Color color)
    {
        float outer = size * 1.4f;
        screen.PaintBox(new ScreenArea(middle.X - (outer / 2f), middle.Y - (outer / 2f), outer, outer), new Color(0f, 0f, 0f, 0.6f), hasRoundCorners: true);
        screen.PaintBox(new ScreenArea(middle.X - (size / 2f), middle.Y - (size / 2f), size, size), color, hasRoundCorners: true);
    }
}
