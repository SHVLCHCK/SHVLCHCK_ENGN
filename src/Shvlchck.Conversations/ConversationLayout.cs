// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Menus;

namespace Shvlchck.Conversations;

/// <summary>Where the boxes of a conversation are, in the unit of the design size, for drawing them and for the mouse.</summary>
internal static class ConversationLayout
{
    /// <summary>Finds the box with the text, which always has the same size.</summary>
    public static MenuBox FindPanel(ConversationStyle style)
    {
        float height = (2f * style.Margin) + style.Name.LineHeight + (style.VisibleLines * style.Text.LineHeight);
        return new MenuBox((style.DesignWidth - style.Width) / 2f, style.DesignHeight - style.SpaceBelow - height, style.Width, height);
    }

    /// <summary>Finds the box above it with the choices.</summary>
    public static MenuBox FindChoicesPanel(ConversationStyle style, int count)
    {
        MenuBox text = FindPanel(style);
        ChoicesStyle choices = style.Choices;
        float height = (2f * style.Margin) + (count * choices.RowHeight);
        return new MenuBox(text.Right - choices.Width, text.Top - choices.SpaceBelow - height, choices.Width, height);
    }

    public static MenuBox FindChoiceRow(ConversationStyle style, int count, int index)
    {
        MenuBox panel = FindChoicesPanel(style, count);
        return new MenuBox(panel.Left, panel.Top + style.Margin + (index * style.Choices.RowHeight), panel.Width, style.Choices.RowHeight);
    }

    /// <summary>Finds the choice below the mouse, or null.</summary>
    public static int? FindChoice(ConversationStyle style, int count, in ConversationInput input)
    {
        if (input.Pointer is not Vector2 pixel)
        {
            return null;
        }

        Vector2 place = DesignFit.Create(style.DesignWidth, style.DesignHeight, input.ScreenSize).FromScreen(pixel);

        for (int index = 0; index < count; index++)
        {
            if (FindChoiceRow(style, count, index).Contains(place))
            {
                return index;
            }
        }

        return null;
    }
}
