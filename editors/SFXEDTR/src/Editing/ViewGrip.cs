// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Lets somebody drag to look at water, a material, a meadow or a sky from another side, click on water to make rings or to throw in a ball, roll the ball of a meadow, and leave marks in the ground.</summary>
internal sealed class ViewGrip
{
    /// <summary>How far the mouse can go while it is held and still make a ring, because nobody holds it quite still.</summary>
    private const float LongestClick = 5f;

    private bool wasHeld;
    private Vector2 heldAt;
    private Vector2 lastMouse;
    private bool isDragging;
    private bool holdsBall;
    private bool isDrawing;

    /// <summary>Uses the mouse. Call it in the area of the view, after its picture.</summary>
    public void Show(ToolScreen screen, InputState input, EffectStage stage, ScreenArea area)
    {
        if (!(stage.HasWater || stage.HasMaterial || stage.HasMeadow || stage.HasSky || stage.HasPond) || area.IsEmpty)
        {
            LetGo(stage);
            return;
        }

        OwnControl control = screen.AddOwnControl("water", 0f, 0f);
        screen.Hint(stage.Pond is PondScene pond ? DescribePond(pond.Touchable) : stage.HasMarks ? "Drag over the ground to leave marks. Drag in the sky or far away to look from another side."
            : stage.HasMeadow ? "Drag the ball to roll it through the grass, or hold the mouse button beside it and drag to look from another side."
            : !stage.HasWater ? "Hold the mouse button and drag to look from another side."
            : stage.HasBalls
            ? "Click on the water to drop a ball that floats. Hold the mouse button and drag to look from another side."
            : "Click on the water to make rings. Hold the mouse button and drag to look from another side.");
        Vector2 mouse = input.MousePosition ?? lastMouse;
        ScreenSize view = new((int)area.Width, (int)area.Height);

        if (control.IsHeld && !wasHeld)
        {
            heldAt = mouse;
            lastMouse = mouse;
            isDragging = false;
            holdsBall = control.IsHovered && stage.HoldBall(mouse - new Vector2(area.Left, area.Top), view);
            isDrawing = control.IsHovered && !holdsBall && stage.BeginMarks(mouse - new Vector2(area.Left, area.Top), view);
        }

        if (!control.IsHeld && holdsBall)
        {
            holdsBall = false;
            stage.LetBallGo();
        }

        isDrawing &= control.IsHeld;
        isDragging |= control.IsHeld && Vector2.Distance(mouse, heldAt) > LongestClick * screen.Scale;

        if (holdsBall)
        {
            stage.PullBall(mouse - new Vector2(area.Left, area.Top), view);
        }
        else if (isDrawing)
        {
            stage.DrawMarks(mouse - new Vector2(area.Left, area.Top), view);
        }
        else if (control.IsHeld && isDragging)
        {
            stage.TurnCamera(mouse - lastMouse, view);
        }

        // A camera that goes on by itself would work against the mouse.
        stage.IsCameraHeld = control.IsHeld;
        lastMouse = mouse;
        wasHeld = control.IsHeld;

        if (control.WasClicked && stage.HasMeadow && !control.IsHovered)
        {
            stage.KickBall();
        }

        if (control.WasClicked && stage.HasPond && !isDragging)
        {
            TouchPond(stage, control, mouse - new Vector2(area.Left, area.Top), view);
        }

        if (!control.WasClicked || !stage.HasWater)
        {
            return;
        }

        if (!control.IsHovered)
        {
            stage.TouchWaterInMiddle();
        }
        else if (!isDragging)
        {
            stage.TouchWaterAt(mouse - new Vector2(area.Left, area.Top), view);
        }
    }

    private static string DescribePond(PondTouch touchable)
    {
        const string Drag = " Hold the mouse button and drag to look around.";
        return touchable switch
        {
            PondTouch.Slime => "Click on the slime to push it away." + Drag,
            PondTouch.Jelly => "Click beside the jelly to hit it from there." + Drag,
            _ => "Click on the water to let the figure jump in. While it is on its way, a click throws a pebble." + Drag,
        };
    }

    private static void TouchPond(EffectStage stage, OwnControl control, Vector2 spot, ScreenSize view)
    {
        if (control.IsHovered)
        {
            stage.TouchPondAt(spot, view);
        }
        else
        {
            stage.TouchPondInMiddle();
        }
    }

    private void LetGo(EffectStage stage)
    {
        wasHeld = false;
        isDragging = false;
        isDrawing = false;

        if (holdsBall)
        {
            holdsBall = false;
            stage.LetBallGo();
        }
    }
}
