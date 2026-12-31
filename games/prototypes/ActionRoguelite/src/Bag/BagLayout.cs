// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Bag;

/// <summary>Knows where everything of the page with the bag is in a window of one size.</summary>
/// <param name="Look">The places in the design.</param>
/// <param name="Fit">How the design lies in the window.</param>
internal readonly record struct BagLayout(BagLayoutLook Look, DesignFit Fit)
{
    /// <summary>Takes the design that can be drawn largest, so that a narrow window gets the narrow one.</summary>
    public static BagLayout Choose(BagLookFile look, ScreenSize screen)
    {
        BagLayout best = default;

        for (int number = 0; number < look.Layouts.Count; number++)
        {
            BagLayoutLook layout = look.Layouts[number];
            DesignFit fit = DesignFit.Create(layout.Width, layout.Height, screen);

            if (best.Look is null || fit.Scale > best.Fit.Scale)
            {
                best = new BagLayout(layout, fit);
            }
        }

        return best;
    }

    /// <summary>Gives where the squares of a grid are.</summary>
    public BagGridLook GetGrid(int grid)
    {
        return grid switch
        {
            Belongings.Bag => Look.Bag,
            Belongings.Chest => Look.Chest,
            _ => Look.Worn,
        };
    }

    /// <summary>Gives the box of a square in the design.</summary>
    public MenuBox GetSquare(SquarePlace place)
    {
        BagGridLook grid = GetGrid(place.Grid);
        float step = Look.SquareSize + (grid.Gap ?? Look.Gap);
        return new MenuBox(
            grid.Left + (place.Square % grid.Columns * step), grid.Top + (place.Square / grid.Columns * step), Look.SquareSize, Look.SquareSize);
    }

    /// <summary>Gives the box around all squares of a grid.</summary>
    public MenuBox GetAround(int grid, int squares)
    {
        MenuBox first = GetSquare(new SquarePlace(grid, 0));
        MenuBox endOfRow = GetSquare(new SquarePlace(grid, Math.Min(GetGrid(grid).Columns, squares) - 1));
        MenuBox last = GetSquare(new SquarePlace(grid, squares - 1));
        return new MenuBox(first.Left, first.Top, endOfRow.Right - first.Left, last.Bottom - first.Top);
    }

    /// <summary>Gives the box of a button in the design.</summary>
    /// <param name="button">Its number in the file.</param>
    public MenuBox GetButton(int button)
    {
        (float width, float height) = (Look.ButtonSize[0], Look.ButtonSize[1]);
        return new MenuBox(
            Look.Buttons[0] + (button % Look.ButtonColumns * (width + Look.Gap)),
            Look.Buttons[1] + (button / Look.ButtonColumns * (height + Look.Gap)),
            width,
            height);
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
