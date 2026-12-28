// 261227_code
// 261227_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A row of squares with things in them. The player drags a thing to a free square, and only food fits into the last one.</summary>
internal sealed class InventoryGame : Game
{
    private readonly Camera camera = new() { ViewHeight = 10f, MinimumViewWidth = 12f };
    private readonly DragAndDrop<int, int> drag = new(new DragSettings { ClickDistance = 0.012f });
    private readonly Inventory inventory;

    private SpriteSheet? white;
    private Vector2 mouse;

    public InventoryGame()
    {
        inventory = new Inventory(camera);
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
    }

    protected override void Update(StepTime time, InputState input)
    {
        // Losing the focus lets go of the button too, so ask for it first. A game with a pause does the same there.
        if (input.WasFocusLost)
        {
            drag.Interrupt();
            return;
        }

        DragInput dragInput = new()
        {
            MousePosition = input.MousePosition,
            HasMouseMoved = input.HasMouseMoved,
            ScreenSize = input.ScreenSize,
            IsGrabPressed = input.WasPressed("menu-click"),
            IsGrabReleased = input.WasReleased("menu-click"),
            StepsToNext = (input.WasPressed("menu-right") ? 1 : 0) - (input.WasPressed("menu-left") ? 1 : 0),
            IsChoosePressed = input.WasPressed("menu-select"),
            IsBackPressed = input.WasPressed("menu-back"),
        };

        if (drag.Step(dragInput, inventory) is { End: DragEnd.Dropped, Thing: int from, Place: int to })
        {
            inventory.Move(from, to);
        }

        if (input.MousePosition is Vector2 position && camera.ScreenToWorld(position, input.ScreenSize) is Vector3 place)
        {
            mouse = new Vector2(place.X, place.Y);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);

        for (int square = 0; square < inventory.Items.Length; square++)
        {
            bool isTarget = drag.Place == square && drag.IsAccepted;
            Draw(frame, Inventory.GetCenter(square), Inventory.SquareSize, isTarget ? new Color(0.3f, 0.5f, 0.3f) : new Color(0.2f, 0.2f, 0.3f), layer: 0);

            if (inventory.Items[square] is Item item)
            {
                Draw(frame, FindItem(square), size: 1f, item == Item.Apple ? new Color(0.8f, 0.2f, 0.2f) : new Color(0.7f, 0.6f, 0.4f), layer: 1);
            }
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("items", string.Join(", ", inventory.Items.Select(item => item?.ToString() ?? "-")));
        state.Add("carried", drag.Carried is int carried ? inventory.Items[carried]?.ToString() : null);
        state.Add("target", drag.Place?.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>A thing is below the mouse, above the square where it would go, or a little higher when the player points at it.</summary>
    private Vector2 FindItem(int square)
    {
        Vector2 lift = new(0f, 0.3f);

        if (drag.Carried != square)
        {
            return Inventory.GetCenter(square) + (drag.Pointed == square ? lift : Vector2.Zero);
        }

        return drag.FollowsMouse ? mouse : Inventory.GetCenter(drag.IsAccepted ? drag.Place!.Value : square) + lift;
    }

    private void Draw(Frame frame, Vector2 center, float size, Color color, int layer)
    {
        frame.Draw(new Sprite(white!) { Position = new Vector3(center, 0f), Size = new Vector2(size), Tint = color, Layer = layer });
    }
}
