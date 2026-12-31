// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <content>The first page: the case with the cartridges, and the controls around them.</content>
internal sealed partial class ShelfProgram
{
    /// <summary>Where the next control of the first page goes, in units from the top of the page.</summary>
    private float nextTop;

    private void ShowCartridges()
    {
        ScreenArea view = Screen.BeginArea("shelf", AreaSide.Rest);
        float pageTop = ShowHeader(view);
        Cartridges.ShowCase(Screen, view, pageTop);
        CaseLayout layout = Cartridges.Layout;
        ShelfCartridge? chosen = null;

        for (int row = 0; row < layout.Rows; row++)
        {
            float top = layout.FindBoard(row) + caseLook.Cartridges.Press.Y;
            GoDownTo(top);
            chosen = Cartridges.ShowRow(Screen, row) ?? chosen;
            Use(top, caseLook.Cartridges.Press.Height);
            ShowAgentButton(layout, row);
        }

        ShowMessage(layout);
        Cartridges.ShowSentences(Screen);
        LeaveRoomForCase(layout);
        Screen.EndArea();

        if (chosen is not null)
        {
            Choose(chosen);
        }
    }

    private void Choose(ShelfCartridge cartridge)
    {
        if (cartridge.Cartridge.Does == CartridgeAction.NewGame)
        {
            Page = ShelfPage.NewGame;
            UpdateForm();
        }
        else
        {
            Cartridges.Choose(cartridge);
        }
    }

    /// <summary>Shows the name of the engine and the button for the manual at the right.</summary>
    /// <returns>Where the page begins, in pixels. That is above the window when the page is scrolled.</returns>
    private float ShowHeader(ScreenArea view)
    {
        const string Title = "SHVLCHCK";
        PanelSizes sizes = Screen.Style.Sizes;
        Vector2 titleSize = Screen.MeasureHeading(Title) / Screen.Scale;
        float manualWidth = FindButtonWidth("Manual");
        float titleRight = sizes.AreaPadding + titleSize.X + sizes.Spacing;
        Screen.Heading(Title);
        Screen.SameLine();
        Screen.Indent((view.Width / Screen.Scale) - sizes.AreaPadding - 1f - manualWidth - titleRight);
        Screen.SetNextWidth(manualWidth);

        if (Screen.Button("Manual"))
        {
            OpenOrCloseManual();
        }

        Screen.Hint("F1 opens it from everywhere.");
        Screen.SameLine();
        float lineTop = AddEmptyPlace("top of the page").Top;
        float lineHeight = Math.Max(titleSize.Y, sizes.ControlHeight);
        Vector2 notePlace = new(
            view.Left + MathF.Round(sizes.AreaPadding * Screen.Scale),
            lineTop + MathF.Round((titleSize.Y + sizes.Spacing) * Screen.Scale));
        Screen.PaintText("Pick a cartridge.", notePlace, Screen.Style.Colors.FaintText);
        nextTop = sizes.AreaPadding;
        Use(nextTop, lineHeight);
        return lineTop - MathF.Round(sizes.AreaPadding * Screen.Scale);
    }

    /// <summary>The button for an AI agent stands under the cartridge that makes a new game.</summary>
    private void ShowAgentButton(in CaseLayout layout, int row)
    {
        int newGame = Cartridges.FindNewGame();

        if (newGame < 0 || newGame / layout.Columns != row)
        {
            return;
        }

        float width = FindButtonWidth(AgentButton);
        float top = layout.FindBoard(row) + caseLook.Button.Y;
        GoDownTo(top);
        Screen.Indent(MathF.Floor(layout.FindMiddle(newGame) - (width / 2f)) - Screen.Style.Sizes.AreaPadding);
        Screen.SetNextWidth(width);

        if (Screen.Button(AgentButton))
        {
            OpenAgentPage();
        }

        Use(top, Screen.Style.Sizes.ControlHeight);
    }

    /// <summary>Shows what the shelf does in a box on the wall, below the last cartridges.</summary>
    private void ShowMessage(in CaseLayout layout)
    {
        string status = Cartridges.FindStatus(stepNumber, stepsPerSecond);

        if (status.Length == 0)
        {
            return;
        }

        CaseMessage sizes = caseLook.Message;
        float spacing = Screen.Style.Sizes.Spacing;
        float controlHeight = Screen.Style.Sizes.ControlHeight;
        bool hasDetails = Cartridges.Details.Length > 0;
        float room = Math.Max(1f, layout.Width - (2f * (sizes.X + sizes.Padding)));
        Vector2 text = Screen.MeasureText(status, room * Screen.Scale) / Screen.Scale;
        float top = layout.FindBoard(layout.Rows - 1) + sizes.Y;
        float width = Math.Max(text.X, hasDetails ? FindButtonWidth(DetailsButton) : 0f) + (2f * sizes.Padding);
        float height = text.Y + (hasDetails ? spacing + controlHeight : 0f) + (2f * sizes.Padding);
        ScreenArea box = Cartridges.PaintMessageBox(sizes.X, top, width, height);
        float padding = MathF.Round(sizes.Padding * Screen.Scale);
        Screen.PaintText(status, new Vector2(box.Left + padding, box.Top + padding), wrapWidth: MathF.Ceiling(room * Screen.Scale));

        if (hasDetails)
        {
            float buttonTop = top + sizes.Padding + text.Y + spacing;
            GoDownTo(buttonTop);
            Screen.Indent(sizes.X + sizes.Padding - Screen.Style.Sizes.AreaPadding);
            ShowDetails(Cartridges.Details);
            Use(buttonTop, controlHeight);
        }
    }

    /// <summary>The case is only painted, so the page has to learn how high it is before it can scroll.</summary>
    private void LeaveRoomForCase(in CaseLayout layout)
    {
        // The page adds its own space below the last control. Together they end where the page does.
        float end = layout.Bottom + caseLook.Frame.Bottom - Screen.Style.Sizes.AreaPadding;
        GoDownTo(end - 1f);
        AddEmptyPlace("bottom of the page");
    }

    /// <summary>Takes a place that nobody can use or see.</summary>
    private ScreenArea AddEmptyPlace(string name)
    {
        Screen.BeginDisabled();
        ScreenArea place = Screen.AddOwnControl(name, 1f, 1f).Area;
        Screen.EndDisabled();
        return place;
    }

    /// <summary>Leaves room so that the next control begins at a place. The page can only go down.</summary>
    private void GoDownTo(float top)
    {
        Screen.Space(Math.Max(0f, top - nextTop));
        nextTop = Math.Max(nextTop, top);
    }

    /// <summary>Remembers that a control was put at a place.</summary>
    private void Use(float top, float height)
    {
        nextTop = Math.Max(nextTop, top) + height + Screen.Style.Sizes.Spacing;
    }

    private float FindButtonWidth(string text)
    {
        return MathF.Ceiling(Screen.MeasureText(text).X / Screen.Scale) + (2f * Screen.Style.Sizes.ControlPadding);
    }
}
