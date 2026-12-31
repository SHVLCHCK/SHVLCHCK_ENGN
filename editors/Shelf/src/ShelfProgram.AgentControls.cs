// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <content>The controls of the page about AI agents that the panels do not have: links and a button with a folder on it.</content>
internal sealed partial class ShelfProgram
{
    /// <summary>A sentence that ends with words that open a page on the web.</summary>
    /// <param name="before">The text before the link.</param>
    /// <param name="words">The words of the link, which are also the name of the control.</param>
    private void ShowTextWithLink(string before, string words, string address, string hint)
    {
        Screen.Text(before);
        Screen.SameLine();
        Vector2 size = Screen.MeasureText(words);
        OwnControl link = Screen.AddOwnControl(words, MathF.Ceiling(size.X) / Screen.Scale, size.Y / Screen.Scale);
        Screen.Hint(hint);
        PanelColors colors = Screen.Style.Colors;
        Color color = link.IsHovered ? colors.Text : colors.Focus;
        float line = MathF.Max(1f, MathF.Round(Screen.Scale));
        Screen.PaintText(words, new Vector2(link.Area.Left, link.Area.Top), color);
        Screen.PaintBox(link.Area with { Top = link.Area.Bottom - line, Height = line }, color);

        if (link.WasClicked)
        {
            window!.ShowWebPage(address);
        }
    }

    /// <summary>A square button with a folder on it, as high as a field.</summary>
    /// <returns>True when the player pressed it.</returns>
    private bool ShowFolderButton(string name, float side, string hint)
    {
        Screen.SetNextWidth(side);
        OwnControl button = Screen.AddOwnControl(name, side, side);
        Screen.Hint(hint);
        PanelColors colors = Screen.Style.Colors;
        float line = MathF.Max(1f, MathF.Round(Screen.Scale));
        Color fill = button.IsHeld ? colors.Pressed : button.IsHovered ? colors.Hovered : colors.Button;
        Screen.PaintBox(button.Area, button.IsHovered ? colors.Text : colors.Line, hasRoundCorners: true);
        Screen.PaintBox(button.Area.Shrink(line), fill, hasRoundCorners: true);
        PaintFolder(button.Area, colors.Text);
        return button.WasClicked;
    }

    /// <summary>A folder is a flat box with a small flap on its upper left.</summary>
    private void PaintFolder(ScreenArea button, Color color)
    {
        float unit = MathF.Max(1f, MathF.Round(Screen.Scale));
        Vector2 center = button.Center;
        float left = MathF.Round(center.X - (8f * unit));
        float top = MathF.Round(center.Y - (6f * unit));
        Screen.PaintBox(new ScreenArea(left, top, 7f * unit, 3f * unit), color);
        Screen.PaintBox(new ScreenArea(left, top + (2f * unit), 16f * unit, 10f * unit), color);
    }
}
