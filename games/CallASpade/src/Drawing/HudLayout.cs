// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Menus;

namespace Shvlchck.Games.CallASpade.Drawing;

/// <summary>What a button over the table does.</summary>
internal enum HudAction
{
    HideHand,
    Menu,
}

/// <summary>Knows where the buttons over the table are, for drawing them and for the mouse.</summary>
internal sealed class HudLayout(HudFile hud)
{
    /// <summary>The buttons in the order in which they are drawn.</summary>
    public IReadOnlyList<(HudAction Action, HudButton Button)> Buttons { get; } =
    [
        (HudAction.HideHand, hud.Buttons.Hide),
        (HudAction.Menu, hud.Buttons.Menu),
    ];

    /// <summary>Finds how the places in the file fit into a window.</summary>
    public DesignFit GetFit(ScreenSize screen)
    {
        return DesignFit.Create(hud.DesignWidth, hud.DesignHeight, screen);
    }

    /// <summary>Finds the button below the mouse.</summary>
    /// <returns>What the button does, or null when there is none.</returns>
    public HudAction? FindButton(Vector2 mouse, ScreenSize screen)
    {
        Vector2 place = GetFit(screen).FromScreen(mouse);

        foreach ((HudAction action, HudButton button) in Buttons)
        {
            if (IsInside(place, new Vector2(button.X, button.Y), new Vector2(button.Width, button.Height)))
            {
                return action;
            }
        }

        return null;
    }

    /// <summary>Finds the upper left corner of a number in the row that asks how deep the claw digs.</summary>
    /// <param name="index">The place of the number, from 0.</param>
    /// <param name="count">How many numbers there are.</param>
    public Vector2 GetDepthCorner(int index, int count)
    {
        DepthRow row = hud.Depths;
        float width = (count * row.Size) + ((count - 1) * row.Space);
        return new Vector2(row.CenterX - (width / 2f) + (index * (row.Size + row.Space)), row.Y);
    }

    /// <summary>Finds the number below the mouse in that row.</summary>
    /// <returns>Its place, from 0, or null.</returns>
    public int? FindDepth(Vector2 mouse, ScreenSize screen, int count)
    {
        Vector2 place = GetFit(screen).FromScreen(mouse);

        for (int index = 0; index < count; index++)
        {
            if (IsInside(place, GetDepthCorner(index, count), new Vector2(hud.Depths.Size)))
            {
                return index;
            }
        }

        return null;
    }

    private static bool IsInside(Vector2 place, Vector2 corner, Vector2 size)
    {
        return place.X >= corner.X && place.X < corner.X + size.X && place.Y >= corner.Y && place.Y < corner.Y + size.Y;
    }
}
