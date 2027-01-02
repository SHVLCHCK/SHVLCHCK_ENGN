// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>Buttons that lie on a table, which the mouse, keys and a gamepad can reach. A game builds its own pages on it, such as one for choosing a deck.</summary>
/// <param name="camera">The camera above the lying table, from <see cref="CardTableFile.CreateCamera"/>.</param>
public abstract class TablePage(Camera camera) : IDragMap<TableSpot, TableSpot>
{
    private readonly Camera buttonCamera = camera;

    /// <summary>Gets all buttons that can be seen now.</summary>
    public List<TableButton> Buttons { get; } = [];

    /// <summary>Gets what can be pressed or dragged now.</summary>
    public List<TableSpot> Active { get; } = [];

    /// <summary>Gets what the keys can reach now, also to read a card that cannot be used.</summary>
    public List<TableSpot> Reachable { get; } = [];

    IReadOnlyList<TableSpot> IDragGame<TableSpot, TableSpot>.Things => Active;

    IReadOnlyList<TableSpot> IDragGame<TableSpot, TableSpot>.Places => Reachable;

    /// <inheritdoc/>
    public TableSpot? FindThing(Vector2 mouse, ScreenSize screen)
    {
        return FindSpot(mouse, screen) is TableSpot spot && Active.Contains(spot) ? spot : null;
    }

    /// <inheritdoc/>
    public virtual TableSpot? FindPlace(Vector2 mouse, ScreenSize screen)
    {
        return FindSpot(mouse, screen);
    }

    /// <inheritdoc/>
    public virtual bool CanDrop(TableSpot thing, TableSpot place)
    {
        return false;
    }

    /// <inheritdoc/>
    public TableSpot? GetThingAt(TableSpot place)
    {
        return Active.Contains(place) ? place : null;
    }

    /// <inheritdoc/>
    public Vector2 GetCenter(TableSpot place, ScreenSize screen)
    {
        return buttonCamera.WorldToScreen(FindRestingMiddle(place), screen) ?? default;
    }

    /// <summary>Finds whatever is below the mouse, also when it cannot be used now.</summary>
    /// <param name="mouse">Where the mouse is, in pixels.</param>
    /// <param name="screen">How large the picture is.</param>
    /// <returns>What is there, or null.</returns>
    public virtual TableSpot? FindSpot(Vector2 mouse, ScreenSize screen)
    {
        if (buttonCamera.ScreenToGround(mouse, screen) is not Vector3 place)
        {
            return null;
        }

        // The last one is drawn over the others.
        for (int index = Buttons.Count - 1; index >= 0; index--)
        {
            if (Buttons[index].Place.Contains(place))
            {
                return Buttons[index].Spot;
            }
        }

        return null;
    }

    /// <summary>Gives the middle of something on the table.</summary>
    /// <param name="spot">What it is.</param>
    /// <returns>The place on the lying table.</returns>
    public virtual Vector3 FindMiddle(TableSpot spot)
    {
        return Buttons.Find(button => button.Spot == spot)?.Place.Middle ?? default;
    }

    /// <summary>Gives the middle that something has when nothing scrolls any more, so that the keys find the way while a list still moves.</summary>
    /// <param name="spot">What it is.</param>
    /// <returns>The place on the lying table.</returns>
    protected virtual Vector3 FindRestingMiddle(TableSpot spot)
    {
        return FindMiddle(spot);
    }

    /// <summary>Adds a button that can be pressed.</summary>
    /// <param name="spot">Which one it is.</param>
    /// <param name="text">What it says.</param>
    /// <param name="place">Where it is.</param>
    /// <param name="isMain">Whether it is what most players want to press next.</param>
    /// <param name="isChosen">Whether it shows something that is chosen already.</param>
    protected void AddButton(TableSpot spot, string text, TableArea place, bool isMain = false, bool isChosen = false)
    {
        AddButton(new TableButton(spot, text, place, isMain, isChosen));
    }

    /// <summary>Adds a button that can be pressed.</summary>
    /// <param name="button">The button.</param>
    protected void AddButton(TableButton button)
    {
        Buttons.Add(button);
        Active.Add(button.Spot);
        Reachable.Add(button.Spot);
    }

    /// <summary>Forgets all buttons and everything that can be reached, before they are added anew.</summary>
    protected void ClearSpots()
    {
        Buttons.Clear();
        Active.Clear();
        Reachable.Clear();
    }
}
