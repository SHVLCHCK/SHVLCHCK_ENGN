// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>The page with the cards of the upgrades, for keys, mouse and gamepad. It never draws.</summary>
internal sealed class CardPage
{
    private readonly MenuStyle style;
    private readonly CardsLook look;
    private readonly int stepsUntilChosen;
    private int stepCount;
    private Vector2? pointerBefore;

    /// <param name="choice">What she can choose from.</param>
    /// <param name="style">The style of the menus, which says how large the design is.</param>
    /// <param name="look">Where the cards are.</param>
    /// <param name="stepsPerSecond">How many steps the game plays in one second.</param>
    public CardPage(UpgradeChoice choice, MenuStyle style, CardsLook look, int stepsPerSecond)
    {
        this.style = style;
        this.look = look;
        Choice = choice;
        stepsUntilChosen = (int)MathF.Round(look.SecondsUntilChosen * stepsPerSecond);
        Selected = choice.Names.Count / 2;
    }

    public UpgradeChoice Choice { get; }

    /// <summary>Which card is selected, counted from the left.</summary>
    public int Selected { get; private set; }

    /// <summary>Whether another card was selected in the last step.</summary>
    public bool HasSelectionChanged { get; private set; }

    /// <summary>Whether the page has been open long enough that a press is no mistake.</summary>
    public bool CanChoose => stepCount >= stepsUntilChosen;

    /// <summary>Gives the box of a card in the design. The selected one is raised.</summary>
    public MenuBox GetCard(int card)
    {
        (float width, float height) = (look.CardSize[0], look.CardSize[1]);
        float left = (style.DesignWidth / 2f) + ((card - (Choice.Names.Count / 2f)) * (width + look.Gap)) + (look.Gap / 2f);
        return new MenuBox(left, look.CardsTop - (card == Selected ? look.Raised : 0f), width, height);
    }

    /// <summary>Gives the box of the button that swaps the upgrades.</summary>
    public MenuBox GetSwapButton()
    {
        (float width, float height) = (look.SwapSize[0], look.SwapSize[1]);
        return new MenuBox((style.DesignWidth - width) / 2f, look.SwapTop, width, height);
    }

    /// <summary>Whether the player clicks the button that swaps, after the page has been open long enough.</summary>
    public bool IsClickOnSwap(in MenuInput input)
    {
        if (!input.IsClickPressed || input.Pointer is not Vector2 pointer || !CanChoose)
        {
            return false;
        }

        Vector2 place = DesignFit.Create(style.DesignWidth, style.DesignHeight, input.ScreenSize).FromScreen(pointer);
        MenuBox box = GetSwapButton();
        return place.X >= box.Left && place.X < box.Right && place.Y >= box.Top && place.Y < box.Bottom;
    }

    /// <summary>Plays one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <returns>The card that the player takes, or null.</returns>
    public int? Step(in MenuInput input)
    {
        int before = Selected;
        int count = Choice.Names.Count;
        int way = (input.IsRightPressed ? 1 : 0) - (input.IsLeftPressed ? 1 : 0);
        Selected = (Selected + way + count) % count;
        int? pointed = FindPointed(input);

        // A mouse that lies still must not take the selection away from the keys.
        if (pointed is int card && (input.Pointer != pointerBefore || input.IsClickPressed))
        {
            Selected = card;
        }

        pointerBefore = input.Pointer;
        HasSelectionChanged = Selected != before;
        stepCount++;
        bool isTaken = input.IsSelectPressed || (input.IsClickPressed && pointed is not null);
        return isTaken && CanChoose ? Selected : null;
    }

    /// <summary>Tells tests and tools what shows.</summary>
    public void ReportState(GameState state)
    {
        for (int card = 0; card < Choice.Names.Count; card++)
        {
            state.Add($"card{card + 1}", Choice.Names[card]);
        }

        state.Add("selectedCard", Selected + 1);
    }

    private int? FindPointed(in MenuInput input)
    {
        if (input.Pointer is not Vector2 pointer)
        {
            return null;
        }

        Vector2 place = DesignFit.Create(style.DesignWidth, style.DesignHeight, input.ScreenSize).FromScreen(pointer);

        for (int card = 0; card < Choice.Names.Count; card++)
        {
            MenuBox box = GetCard(card);

            if (place.X >= box.Left && place.X < box.Right && place.Y >= box.Top && place.Y < box.Bottom)
            {
                return card;
            }
        }

        return null;
    }
}
