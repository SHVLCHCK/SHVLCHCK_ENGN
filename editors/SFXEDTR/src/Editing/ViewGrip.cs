// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Lets somebody drag to look at water, a material or a sky from another side, and click on water to make rings or to throw in a ball.</summary>
internal sealed class ViewGrip
{
    /// <summary>How far the mouse can go while it is held and still make a ring, because nobody holds it quite still.</summary>
    private const float LongestClick = 5f;

    private bool wasHeld;
    private Vector2 heldAt;
    private Vector2 lastMouse;
    private bool isDragging;

    /// <summary>Uses the mouse. Call it in the area of the view, after its picture.</summary>
    public void Show(ToolScreen screen, InputState input, EffectStage stage, ScreenArea area)
    {
        if (!(stage.HasWater || stage.HasMaterial || stage.HasSky) || area.IsEmpty)
        {
            wasHeld = false;
            isDragging = false;
            return;
        }

        OwnControl control = screen.AddOwnControl("water", 0f, 0f);
        screen.Hint(!stage.HasWater ? "Hold the mouse button and drag to look from another side."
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
        }

        isDragging |= control.IsHeld && Vector2.Distance(mouse, heldAt) > LongestClick * screen.Scale;

        if (control.IsHeld && isDragging)
        {
            stage.TurnCamera(mouse - lastMouse, view);
        }

        // A camera that goes on by itself would work against the mouse.
        stage.IsCameraHeld = control.IsHeld;
        lastMouse = mouse;
        wasHeld = control.IsHeld;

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
}
