// 270101_code
// 270101_documentation
namespace Shvlchck.Panels;

/// <content>What is around the pages of an editor.</content>
public sealed partial class ToolScreen
{
    /// <summary>The room for the three controls at the right end of the bar, in units.</summary>
    private const float TopBarRightWidth = 430f;

    private const float SizeChoiceWidth = 232f;

    /// <summary>
    /// Shows the bar at the top of an editor: a tab for each page, and on the right the size of everything and the buttons for the manual and the
    /// licenses. Call it before all other areas.
    /// </summary>
    /// <param name="bar">What the bar is about.</param>
    /// <param name="manualPage">The page of the manual about what is on the screen now, or null for the list of all pages.</param>
    /// <returns>Whether the player wants to read the licenses. Call <c>ShowLicenses</c> of the window then.</returns>
    public bool TopBar(ProgramBar bar, string? manualPage = null)
    {
        ArgumentNullException.ThrowIfNull(bar);
        PanelSizes sizes = Style.Sizes;
        BeginArea("top", AreaSide.Top, sizes.ControlHeight + (2 * sizes.Spacing), options: AreaOptions.FixedSize | AreaOptions.NoPadding);
        Space(sizes.Spacing);
        AreaOptions plain = AreaOptions.FixedSize | AreaOptions.NoPadding | AreaOptions.NoLine;
        BeginArea("top left", AreaSide.Left, sizes.AreaPadding, options: plain);
        EndArea();

        BeginArea("top right", AreaSide.Right, TopBarRightWidth, options: plain);
        SetNextWidth(SizeChoiceWidth);
        Choice("Size##zoom", bar.ZoomNames, ref bar.ZoomIndex);
        Hint("How large all texts and controls are. It comes on top of the setting of Windows.");
        SameLine();

        if (Button("Manual"))
        {
            bar.OpenOrCloseManual(manualPage);
        }

        Hint("F1 opens it at the page about what is on the screen now.");
        SameLine();

        // Everybody who gets the program must be able to read these.
        bool wantsLicenses = Button("Licenses");
        EndArea();
        Tabs("pages", bar.PageNames, ref bar.OpenPage);
        EndArea();
        return wantsLicenses;
    }

    /// <summary>Shows the manual in all the room that is left, and closes it when the player leaves it.</summary>
    /// <param name="bar">The bar whose manual is open.</param>
    /// <returns>A page on the web that the player wants to see, or null. Give it to <c>ShowWebPage</c> of the window. The player was asked already.</returns>
    public string? ManualPage(ProgramBar bar)
    {
        ArgumentNullException.ThrowIfNull(bar);
        BeginArea("manual", AreaSide.Rest);
        ManualPanelResponse response = Manual(bar.Manual);
        EndArea();
        bar.IsManualOpen = !response.IsLeaving;
        return response.AddressToOpen;
    }
}
