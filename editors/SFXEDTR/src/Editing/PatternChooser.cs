// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Shows which painted pattern a part has, with its picture. A click opens the pictures of all patterns to choose from.</summary>
internal sealed class PatternChooser(PatternPictures pictures)
{
    private const float LineHeight = 36f;
    private const float CellSize = 46f;
    private const float FrameWidth = 3f;

    private static readonly EffectPattern[] Patterns = Enum.GetValues<EffectPattern>();
    private static readonly string[] Names = [.. Patterns.Select(pattern => ValueNames.MakeReadable(pattern.ToString()))];

    /// <summary>The value whose pictures are open.</summary>
    private string? openPlace;

    /// <summary>Closes the pictures, such as for another part.</summary>
    public void Close()
    {
        openPlace = null;
    }

    /// <summary>Describes the choice.</summary>
    /// <param name="screen">Where it is shown.</param>
    /// <param name="shownName">What people read.</param>
    /// <param name="place">The place in the file, such as wall.pattern.</param>
    /// <param name="about">What the value does.</param>
    /// <param name="chosen">The pattern of the part.</param>
    /// <returns>Another pattern when somebody chose one, or null.</returns>
    public EffectPattern? Show(ToolScreen screen, string shownName, string place, string about, EffectPattern chosen)
    {
        // A click counts from the next step on, so that everything below it stays where it is until then.
        bool isOpen = openPlace == place;
        OwnControl control = screen.AddNamedOwnControl(shownName, LineHeight);
        screen.Hint($"{about} A click shows all of them.");
        PaintLine(screen, control, chosen);

        if (control.WasClicked)
        {
            openPlace = isOpen ? null : place;
        }

        return isOpen ? ShowPictures(screen, place, chosen) : null;
    }

    private void PaintLine(ToolScreen screen, OwnControl control, EffectPattern chosen)
    {
        PanelColors colors = screen.Style.Colors;
        screen.PaintBox(control.Area, control.IsHovered ? colors.Hovered : colors.Field, hasRoundCorners: true);
        ScreenArea inner = control.Area.Shrink(FrameWidth * screen.Scale);

        if (inner.IsEmpty)
        {
            return;
        }

        PaintPicture(screen, new ScreenArea(inner.Left, inner.Top, inner.Height, inner.Height), chosen);
        string name = Names[Array.IndexOf(Patterns, chosen)];
        Vector2 size = screen.MeasureText(name);
        screen.PaintText(name, new Vector2(inner.Left + inner.Height + (2f * FrameWidth * screen.Scale), inner.Top + ((inner.Height - size.Y) / 2f)));
    }

    private EffectPattern? ShowPictures(ToolScreen screen, string place, EffectPattern chosen)
    {
        EffectPattern? found = null;
        float spacing = screen.Style.Sizes.Spacing;
        int columns = Math.Max(1, (int)((screen.GetFreeWidth() + spacing) / (CellSize + spacing)));

        for (int index = 0; index < Patterns.Length; index++)
        {
            if (index % columns != 0)
            {
                screen.SameLine();
            }

            OwnControl control = screen.AddOwnControl($"{place} {Names[index]}", CellSize, CellSize);
            screen.Hint(Names[index]);
            PaintCell(screen, control, Patterns[index], isChosen: Patterns[index] == chosen);

            if (control.WasClicked)
            {
                found = Patterns[index];
            }
        }

        return found == chosen ? null : found;
    }

    private void PaintCell(ToolScreen screen, OwnControl control, EffectPattern pattern, bool isChosen)
    {
        PanelColors colors = screen.Style.Colors;
        screen.PaintBox(control.Area, isChosen ? colors.On : control.IsHovered ? colors.Hovered : colors.Button, hasRoundCorners: true);
        PaintPicture(screen, control.Area.Shrink(FrameWidth * screen.Scale), pattern);
    }

    private void PaintPicture(ToolScreen screen, ScreenArea area, EffectPattern pattern)
    {
        if (!area.IsEmpty)
        {
            screen.PaintSprite(pictures.CreateSprite(pattern) with
            {
                Position = new Vector3(area.Left + (area.Width / 2f), area.Top + (area.Height / 2f), 0f),
                Size = new Vector2(area.Width, area.Height),
            });
        }
    }
}
