// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Inventory;
using Shvlchck.Menus;

namespace Shvlchck.InventoryViews;

/// <summary>Knows where everything of the page is in a window of one size.</summary>
/// <param name="Look">The places in the design.</param>
/// <param name="Fit">How the design lies in the window.</param>
internal readonly record struct InventoryLayout(InventoryLayoutLook Look, DesignFit Fit)
{
    /// <summary>Takes the design that can be drawn largest, so that a narrow window gets the narrow one.</summary>
    public static InventoryLayout Choose(InventoryLookFile look, ScreenSize screen)
    {
        InventoryLayout best = default;

        for (int number = 0; number < look.Layouts.Count; number++)
        {
            InventoryLayoutLook layout = look.Layouts[number];
            DesignFit fit = DesignFit.Create(layout.Width, layout.Height, screen);

            if (best.Look is null || fit.Scale > best.Fit.Scale)
            {
                best = new InventoryLayout(layout, fit);
            }
        }

        return best;
    }

    /// <summary>Gives the box of a square in the design.</summary>
    /// <param name="layout">The design.</param>
    /// <param name="grid">The name of the grid.</param>
    /// <param name="square">The number of the square.</param>
    public static MenuBox GetSquare(InventoryLayoutLook layout, string grid, int square)
    {
        InventoryGridLook look = layout.Grids[grid];
        float step = layout.SquareSize + (look.Gap ?? layout.Gap);
        return new MenuBox(look.Left + (square % look.Columns * step), look.Top + (square / look.Columns * step), layout.SquareSize, layout.SquareSize);
    }

    /// <summary>Gives the box of a button in the design.</summary>
    /// <param name="layout">The design.</param>
    /// <param name="button">Its number in the file.</param>
    public static MenuBox GetButton(InventoryLayoutLook layout, int button)
    {
        (float width, float height) = (layout.ButtonSize[0], layout.ButtonSize[1]);
        return new MenuBox(
            layout.Buttons[0] + (button % layout.ButtonColumns * (width + layout.Gap)),
            layout.Buttons[1] + (button / layout.ButtonColumns * (height + layout.Gap)),
            width,
            height);
    }

    /// <summary>Gives the box around all squares of a grid.</summary>
    public MenuBox GetAround(ThingGridRule grid)
    {
        MenuBox first = GetSquare(Look, grid.Name, 0);
        MenuBox endOfRow = GetSquare(Look, grid.Name, Math.Min(Look.Grids[grid.Name].Columns, grid.Squares.Count) - 1);
        MenuBox last = GetSquare(Look, grid.Name, grid.Squares.Count - 1);
        return new MenuBox(first.Left, first.Top, endOfRow.Right - first.Left, last.Bottom - first.Top);
    }

    /// <summary>Finds out whether the mouse is over a box.</summary>
    /// <param name="box">The box in the design.</param>
    /// <param name="mouse">Where the mouse is, in pixels.</param>
    /// <param name="around">How far beside the box still counts, so that there is no gap between two squares.</param>
    public bool IsOver(MenuBox box, Vector2 mouse, float around = 0f)
    {
        Vector2 place = Fit.FromScreen(mouse);
        return place.X >= box.Left - around && place.X < box.Right + around && place.Y >= box.Top - around && place.Y < box.Bottom + around;
    }
}
