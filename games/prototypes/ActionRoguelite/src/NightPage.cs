// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Plans;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>What the player did on the page with the map.</summary>
/// <param name="IsLeaving">Whether the player goes back.</param>
/// <param name="NightToPlay">The number of the night that the player wants to play, or null.</param>
internal readonly record struct NightPageResponse(bool IsLeaving, int? NightToPlay);

/// <summary>The page with the map of a night. From the title screen, the player can choose any number there. It never draws.</summary>
internal sealed class NightPage
{
    private readonly Tunnels tunnels;
    private readonly MenuStyle style;
    private readonly NightPageLook look;
    private readonly int[] digits;

    /// <param name="tunnels">What makes the plans.</param>
    /// <param name="style">The style of the menus, which says how large the design is.</param>
    /// <param name="look">Where everything is on the page.</param>
    /// <param name="number">The night that shows first.</param>
    /// <param name="current">The night that goes on when the page belongs to a pause, or null when the player chooses one.</param>
    public NightPage(Tunnels tunnels, MenuStyle style, NightPageLook look, int number, SavedNight? current = null)
    {
        this.tunnels = tunnels;
        this.style = style;
        this.look = look;
        Current = current;
        digits = new int[tunnels.File.Nights.ToString(CultureInfo.InvariantCulture).Length];
        SelectedDigit = digits.Length - 1;
        Show(number);
    }

    /// <summary>The night that goes on, or null when the player chooses one.</summary>
    public SavedNight? Current { get; }

    /// <summary>The digits of the number, from left to right.</summary>
    public IReadOnlyList<int> Digits => digits;

    /// <summary>Which digit the player changes, counted from the left.</summary>
    public int SelectedDigit { get; private set; }

    public int Number => digits.Aggregate(0, (number, digit) => (number * 10) + digit);

    /// <summary>The plan of the night, or null when there is no night with this number.</summary>
    public Plan? Plan { get; private set; }

    /// <summary>Gives the box of a digit. Its upper half raises the digit, and its lower half lowers it.</summary>
    public MenuBox GetDigitBox(int digit)
    {
        float middle = (style.DesignWidth / 2f) + ((digit - ((digits.Length - 1) / 2f)) * look.DigitWidth);
        return new MenuBox(middle - (look.DigitWidth / 2f), look.DigitsTop, look.DigitWidth, look.Digits.LineHeight);
    }

    /// <summary>Gives the box of a word that can be clicked: 0 is for playing the night, and 1 for going back.</summary>
    public MenuBox GetButton(int button)
    {
        (float width, float height) = (look.ButtonSize[0], look.ButtonSize[1]);
        float left = Current is null ? (style.DesignWidth / 2f) + ((button - 1) * width) : (style.DesignWidth - width) / 2f;
        return new MenuBox(left, look.ButtonsTop, width, height);
    }

    /// <summary>Plays one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="typedDigit">A digit that the player typed, or null.</param>
    public NightPageResponse Step(in MenuInput input, int? typedDigit)
    {
        int? clicked = FindClicked(input);

        if (input.IsBackPressed || input.IsPausePressed || clicked == 1 || (Current is not null && input.IsSelectPressed))
        {
            return new NightPageResponse(IsLeaving: true, NightToPlay: null);
        }

        if (Current is not null)
        {
            return default;
        }

        ChangeNumber(input, typedDigit);
        bool isChosen = input.IsSelectPressed || clicked == 0;
        return new NightPageResponse(IsLeaving: false, isChosen && Plan is not null ? Number : null);
    }

    private void ChangeNumber(in MenuInput input, int? typedDigit)
    {
        int way = (input.IsRightPressed ? 1 : 0) - (input.IsLeftPressed ? 1 : 0);
        SelectedDigit = (SelectedDigit + way + digits.Length) % digits.Length;

        if (typedDigit is int typed)
        {
            // As on a pocket calculator, a typed digit comes in from the right.
            Show(((Number * 10) + typed) % (int)MathF.Pow(10f, digits.Length));
            return;
        }

        int change = (input.IsUpPressed ? 1 : 0) - (input.IsDownPressed ? 1 : 0) + FindClickedDigit(input);

        if (change != 0)
        {
            digits[SelectedDigit] = (digits[SelectedDigit] + change + 10) % 10;
            Show(Number);
        }
    }

    private void Show(int number)
    {
        for (int digit = digits.Length - 1, left = number; digit >= 0; digit--, left /= 10)
        {
            digits[digit] = left % 10;
        }

        Plan = number >= 1 && number <= tunnels.File.Nights ? tunnels.MakePlan(number) : null;
    }

    private int FindClickedDigit(in MenuInput input)
    {
        if (FindClick(input) is not Vector2 place)
        {
            return 0;
        }

        for (int digit = 0; digit < digits.Length; digit++)
        {
            MenuBox box = GetDigitBox(digit);

            if (Contains(box, place))
            {
                SelectedDigit = digit;
                return place.Y < box.Center.Y ? 1 : -1;
            }
        }

        return 0;
    }

    private int? FindClicked(in MenuInput input)
    {
        if (FindClick(input) is not Vector2 place)
        {
            return null;
        }

        return Current is null && Contains(GetButton(0), place) ? 0 : Contains(GetButton(1), place) ? 1 : null;
    }

    private Vector2? FindClick(in MenuInput input)
    {
        return input.IsClickPressed && input.Pointer is Vector2 pointer
            ? DesignFit.Create(style.DesignWidth, style.DesignHeight, input.ScreenSize).FromScreen(pointer)
            : null;
    }

    private static bool Contains(in MenuBox box, Vector2 place)
    {
        return place.X >= box.Left && place.X < box.Right && place.Y >= box.Top && place.Y < box.Bottom;
    }

    /// <summary>Tells tests and tools what shows.</summary>
    public void ReportState(GameState state)
    {
        state.Add("chosenNight", Number);
        state.Add("isNight", Plan is not null);
    }
}
