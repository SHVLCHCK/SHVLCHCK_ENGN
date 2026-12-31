// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.Spaces.Map;

/// <summary>What the player did on the map in one step.</summary>
/// <param name="HasMoved">Whether another box is selected now.</param>
/// <param name="Chosen">The box that the player chose, or null.</param>
internal readonly record struct MapResponse(bool HasMoved, MapPlace? Chosen);

/// <summary>The map as a menu: which box is selected, and what the mouse, the keys and the gamepad do.</summary>
internal sealed class MapMenu(SpaceMap map, MapLook look)
{
    public SpaceMap Map => map;

    public MapPlace Selected { get; private set; } = map.Middle;

    /// <summary>Selects a space or subspace, such as the one from which the player comes back.</summary>
    public void Select(string name)
    {
        Selected = map.Places.FirstOrDefault(place => place.Entry?.Name == name) ?? Selected;
    }

    public MapResponse Step(in MenuInput input)
    {
        MapPlace before = Selected;
        MapPlace? pointed = FindPointed(input);

        // A mouse that lies still must not take the selection away from the keys.
        if (pointed is not null && (input.HasMouseMoved || input.IsClickPressed))
        {
            Selected = pointed;
        }

        if (FindDirection(input) is MapSide direction)
        {
            Selected = map.FindNext(Selected, direction);
        }

        bool isChosen = input.IsSelectPressed || (input.IsClickPressed && pointed is not null);
        return new MapResponse(Selected != before, isChosen ? Selected : null);
    }

    public void ReportState(GameState state)
    {
        state.Add("selectedPlace", Selected.Entry?.Name ?? "middle");
        state.Add("selectedState", Selected.State);
    }

    private MapPlace? FindPointed(in MenuInput input)
    {
        return input.Pointer is Vector2 pixel
            ? map.FindAt(DesignFit.Create(look.DesignWidth, look.DesignHeight, input.ScreenSize).FromScreen(pixel))
            : null;
    }

    private static MapSide? FindDirection(in MenuInput input)
    {
        return input switch
        {
            { IsUpPressed: true } => MapSide.Above,
            { IsDownPressed: true } => MapSide.Below,
            { IsLeftPressed: true } => MapSide.Left,
            { IsRightPressed: true } => MapSide.Right,
            _ => null,
        };
    }
}
