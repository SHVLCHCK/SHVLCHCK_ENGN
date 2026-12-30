// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Manuals;

namespace Shvlchck.Panels;

/// <content>The manual of the program.</content>
public sealed partial class ToolScreen
{
    /// <summary>Longer lines are hard to read. It counts in heights of a line of text.</summary>
    private const float WidestManualLines = 46f;

    /// <summary>The page of the manual, as a control that the keyboard can steer.</summary>
    private const string ManualPageName = "manual page";

    /// <summary>
    /// Shows the manual in all the room that is left in the area: buttons for going through it, and the page below them. Give it an area of
    /// its own, or all of the window.
    /// </summary>
    /// <remarks>
    /// On the page, the up and down arrows go through the text and select each link on the way, the left and right ones turn pages, Enter
    /// follows a link, and Backspace or Escape goes back. All of it works with the mouse too.
    /// </remarks>
    /// <param name="manual">The manual.</param>
    /// <returns>Whether the player wants to leave it, and a page on the web to open.</returns>
    public ManualPanelResponse Manual(ManualPanel manual)
    {
        ArgumentNullException.ThrowIfNull(manual);
        ManualPanelTexts texts = manual.Texts;
        bool isGoingBack = Button(texts.Back);
        SameLine();
        BeginDisabled(manual.Reading is null or { IsInContents: true });
        bool isGoingToContents = Button(texts.Contents);
        EndDisabled();
        SameLine();
        BeginDisabled(manual.Reading is not { HasPrevious: true });
        bool isGoingToPrevious = Button(texts.Previous);
        EndDisabled();
        SameLine();
        BeginDisabled(manual.Reading is not { HasNext: true });
        bool isGoingToNext = Button(texts.Next);
        EndDisabled();
        SameLine();
        Note(manual.PageNumbers);

        ScreenArea whole = Current.Place(Current.GetRoom(), MathF.Max(1f, Current.Free.Height));
        float width = MathF.Round(Math.Clamp(whole.Width - (2 * Look.ScrollBarWidth), 1f, WidestManualLines * Look.TextHeight));
        ScreenArea page = whole with { Left = whole.Left + MathF.Round((whole.Width - width) / 2f), Width = width };
        ManualReading reading = manual.Fit(Look, page.Width, page.Height);
        uint id = FindId(ManualPageName);
        bool wasButtonUsed = isGoingBack || isGoingToContents || isGoingToPrevious || isGoingToNext;

        // After a click on a button, the keys go through the page at once. Somebody who chose it with the keyboard may want it again.
        if (manual.WantsKeyboard || (wasButtonUsed && !isFocusShown))
        {
            manual.WantsKeyboard = false;
            focusId = id;
            isFocusAField = false;
        }

        ManualPanelResponse response = default;

        if (isGoingToContents)
        {
            reading.ShowContents();
        }
        else if (isGoingToPrevious || isGoingToNext)
        {
            reading.TurnPage(isGoingToNext ? 1 : -1);
        }

        Touch touch = AddControl(id, ManualPageName, ControlKind.Own, page);
        isGoingBack |= layer == topLayer && keys.TakePress(EditingKey.Escape);

        if (isGoingBack)
        {
            response = new ManualPanelResponse(IsLeaving: !reading.GoBack(), AddressToOpen: null);
        }
        else
        {
            ReadingResponse read = reading.Step(ReadManualInput(manual, touch), time.StepSeconds);
            response = new ManualPanelResponse(read.IsLeaving, read.AddressToOpen);
        }

        ScrollManual(manual, reading, whole, id);
        PaintManual(manual, reading, page);
        PaintFocus(touch);
        return response;
    }

    private ReadingInput ReadManualInput(ManualPanel manual, in Touch touch)
    {
        bool hasMouseMoved = mouse != manual.LastMouse;
        manual.LastMouse = mouse;
        ReadingInput input = new()
        {
            Pointer = touch.IsHovered ? mouse - new Vector2(touch.Area.Left, touch.Area.Top) : null,
            HasPointerMoved = hasMouseMoved,
            IsClicked = touch.WasClicked,
        };

        if (!touch.HasFocus)
        {
            return input;
        }

        return input with
        {
            Presses = (int)TakeSteps(EditingKey.Up, EditingKey.Down),
            Screens = (int)TakeSteps(EditingKey.PageUp, EditingKey.PageDown),
            IsPreviousPressed = keys.TakePress(EditingKey.Left),
            IsNextPressed = keys.TakePress(EditingKey.Right),
            IsSelectPressed = WasChosenWithKeys(touch),
            IsBackPressed = keys.TakePress(EditingKey.Backspace),
        };
    }

    /// <summary>Scrolls with the wheel and the bar, which is the same as in every area.</summary>
    private void ScrollManual(ManualPanel manual, ManualReading reading, ScreenArea whole, uint id)
    {
        Scroller scroller = manual.Scroller;
        scroller.Fit(reading.Layout.Height, whole.Height);
        scroller.MoveTo(reading.ShownScroll);
        float before = scroller.Position;
        RunScroller(scroller, ControlName.Combine(id, 1), whole, reading.Layout.Height);

        if (scroller.Position != before)
        {
            reading.ScrollTo(scroller.Position);
        }
    }

    private void PaintManual(ManualPanel manual, ManualReading reading, ScreenArea page)
    {
        PageLayout layout = reading.Layout;
        manual.Pictures.Prepare(layout);
        ScreenArea clip = painter.Clip;

        // The mark of a link reaches a bit beyond its words.
        painter.Clip = clip.Intersect(page with { Left = page.Left - Look.Spacing, Width = page.Width + (2 * Look.Spacing) });

        // Letters are sharp only at whole pixels.
        Vector2 corner = new(page.Left, page.Top - MathF.Round(reading.ShownScroll));

        foreach (PageBox box in layout.Boxes)
        {
            painter.AddBox(Move(box.Area, corner), box.Kind switch
            {
                BoxKind.CodeBack => Style.Colors.Field,
                BoxKind.Dot => Style.Colors.Text,
                _ => Style.Colors.Line,
            });
        }

        if (reading.SelectedLink >= 0)
        {
            foreach (PageArea area in layout.Links[reading.SelectedLink].Areas)
            {
                ScreenArea mark = Move(area, corner);
                int margin = Look.Spacing / 2;
                painter.AddRoundBox(mark with { Left = mark.Left - margin, Width = mark.Width + (2 * margin) }, Style.Colors.On);
            }
        }

        foreach (PagePicture picture in layout.Pictures)
        {
            ScreenArea area = Move(picture.Area, corner);

            if (!area.Intersect(painter.Clip).IsEmpty)
            {
                painter.AddSprite(new Sprite(manual.Pictures.Get(picture))
                {
                    Position = new Vector3(area.Center, 0f),
                    Size = new Vector2(area.Width, area.Height),
                });
            }
        }

        foreach (PageText text in layout.Texts)
        {
            PaintManualText(text, Move(text.Area, corner), text.Link >= 0 && text.Link == reading.SelectedLink);
        }

        painter.Clip = clip;
    }

    private void PaintManualText(in PageText text, ScreenArea area, bool isSelected)
    {
        if (area.Intersect(painter.Clip).IsEmpty)
        {
            return;
        }

        PanelColors colors = Style.Colors;
        bool isLink = text.Link >= 0;
        Color color = (isSelected, isLink, text.Look) switch
        {
            (true, _, _) => colors.OnText,
            (_, true, _) => colors.Focus,
            (_, _, TextLook.Code) => colors.On,
            _ => colors.Text,
        };
        Lettering lettering = PanelLetters.FindLettering(text.Look);
        int height = Look.FindLineHeight(lettering);
        float top = MathF.Round(area.Center.Y - (height / 2f));
        painter.AddText(text.Content, new Vector2(area.Left, top), color, lettering);

        if (isLink)
        {
            int line = Math.Max(1, Look.Shapes.Sizes.LineWidth);
            painter.AddBox(area with { Top = top + height - line, Height = line }, color);
        }
    }

    /// <summary>Gives the place on the screen of a piece of the page, in whole pixels.</summary>
    private static ScreenArea Move(in PageArea area, Vector2 corner)
    {
        float left = MathF.Round(corner.X + area.Left);
        float top = MathF.Round(corner.Y + area.Top);
        return ScreenArea.FromSides(
            left,
            top,
            MathF.Max(left + 1f, MathF.Round(corner.X + area.Left + area.Width)),
            MathF.Max(top + 1f, MathF.Round(corner.Y + area.Top + area.Height)));
    }
}
