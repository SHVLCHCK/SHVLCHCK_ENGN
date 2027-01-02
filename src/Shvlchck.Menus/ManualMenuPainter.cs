// 270102_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Manuals;

namespace Shvlchck.Menus;

/// <summary>Draws the page with the manual. What is above or below its place is cut off there.</summary>
internal sealed class ManualMenuPainter(MenuPainter painter, PlainBoxes boxes)
{
    /// <summary>How thick the line below a link is, as a part of its height.</summary>
    private const float LinkLineShare = 0.05f;

    /// <summary>How large the numbers of the pages are beside a note of a menu.</summary>
    private const float CountShare = 0.75f;

    /// <summary>The numbers of the page that shows, which are written only once.</summary>
    private (int Page, int Count, string Text) count = (-1, 0, "");

    public void Draw(Frame frame, ManualMenu menu)
    {
        PageLayout layout = menu.Reading.Layout;
        menu.Pictures.Prepare(layout);
        DesignFit fit = DesignFit.Create(menu.Style.DesignWidth, menu.Style.DesignHeight, frame.ScreenSize);
        ScreenArea clip = ToPixels(fit, menu.Page);
        MenuBox lastButton = menu.GetButton(ManualButton.Contents);
        painter.DrawPanel(frame, menu.Style, menu.Page with { Height = lastButton.Bottom - menu.Page.Top });

        foreach (PageBox box in layout.Boxes)
        {
            Color color = box.Kind switch
            {
                BoxKind.CodeBack => menu.Screen.Colors.CodeBack,
                BoxKind.Dot => menu.Screen.Text.Color,
                _ => menu.Screen.Colors.Line,
            };
            DrawBox(frame, fit, menu.ToScreen(box.Area), color, clip);
        }

        DrawSelectedLink(frame, fit, menu, clip);

        foreach (PagePicture picture in layout.Pictures)
        {
            DrawPicture(frame, fit, menu, picture, clip);
        }

        foreach (PageText text in layout.Texts)
        {
            DrawText(frame, fit, menu, text, clip);
        }

        if (menu.FindBar() is (MenuBox whole, MenuBox full))
        {
            painter.DrawBox(frame, whole, menu.Style.Slider.EmptyColor);
            painter.DrawBox(frame, full, menu.Style.Slider.FullColor);
        }

        DrawButtons(frame, fit, menu);
    }

    private void DrawSelectedLink(Frame frame, in DesignFit fit, ManualMenu menu, ScreenArea clip)
    {
        if (menu.Reading.SelectedLink < 0)
        {
            return;
        }

        float margin = menu.Screen.Text.LineHeight * 0.2f;

        foreach (PageArea area in menu.Reading.Layout.Links[menu.Reading.SelectedLink].Areas)
        {
            MenuBox box = menu.ToScreen(area);
            DrawBox(frame, fit, box with { Left = box.Left - margin, Width = box.Width + (2f * margin) }, menu.Style.SelectedRowColor, clip);
        }
    }

    private void DrawPicture(Frame frame, in DesignFit fit, ManualMenu menu, in PagePicture picture, ScreenArea clip)
    {
        ScreenArea area = ToPixels(fit, menu.ToScreen(picture.Area));

        if (IsVisible(area, clip))
        {
            frame.DrawOnScreen(
                new Sprite(menu.Pictures.Get(picture)) { Position = new Vector3(area.Center, 0f), Size = new Vector2(area.Width, area.Height) }, clip);
        }
    }

    private void DrawText(Frame frame, in DesignFit fit, ManualMenu menu, in PageText text, ScreenArea clip)
    {
        MenuBox box = menu.ToScreen(text.Area);
        ScreenArea area = ToPixels(fit, box);

        if (!IsVisible(area, clip))
        {
            return;
        }

        bool isSelected = text.Link >= 0 && text.Link == menu.Reading.SelectedLink;
        Color color = isSelected ? menu.Style.SelectedColor : FindColor(menu.Screen, text);
        frame.DrawOnScreen(new Text(menu.Font, text.Content)
        {
            Position = new Vector3(area.Left, area.Top, 0f),
            LineHeight = area.Height,
            Color = color,
            Alignment = TextAlignment.Left,
            Clip = clip,
        });

        if (text.Link >= 0)
        {
            float thickness = box.Height * LinkLineShare;
            DrawBox(frame, fit, box with { Top = box.Bottom - (2f * thickness), Height = thickness }, color, clip);
        }
    }

    private static Color FindColor(ManualScreen screen, in PageText text)
    {
        if (text.Link >= 0)
        {
            return screen.Colors.Link;
        }

        return text.Look switch
        {
            TextLook.Bold => screen.Colors.Bold,
            TextLook.Code => screen.Colors.Code,
            TextLook.Label => screen.Colors.Label,
            TextLook.Title => screen.Title.Color,
            TextLook.Heading => screen.SmallHeading.Color,
            _ => screen.Text.Color,
        };
    }

    private void DrawButtons(Frame frame, in DesignFit fit, ManualMenu menu)
    {
        MenuStyle style = menu.Style;

        for (ManualButton button = ManualButton.Back; button <= ManualButton.Contents; button++)
        {
            if (!menu.IsAvailable(button))
            {
                continue;
            }

            MenuBox box = menu.GetButton(button);
            bool isPointed = button == menu.PointedButton;

            if (isPointed)
            {
                painter.DrawSelectedRow(frame, box, style.SelectedRowColor);
            }
            else
            {
                painter.DrawRow(frame, box);
            }

            Write(frame, fit, menu, menu.GetText(button), box, style.Item.LineHeight, isPointed ? style.SelectedColor : style.Item.Color);
        }

        if (menu.Reading.Page >= 0 && menu.AskedAddress is null)
        {
            // It is between the buttons for the page before and the next one.
            MenuBox previous = menu.GetButton(ManualButton.Previous);
            Write(
                frame,
                fit,
                menu,
                DescribePage(menu),
                previous with { Left = previous.Center.X },
                style.Note.LineHeight * CountShare,
                style.Note.Color);
        }
    }

    private string DescribePage(ManualMenu menu)
    {
        (int page, int pages) = (menu.Reading.Page + 1, menu.Reading.PageCount);

        if (count.Page != page || count.Count != pages)
        {
            count = (page, pages, string.Create(CultureInfo.InvariantCulture, $"{page} / {pages}"));
        }

        return count.Text;
    }

    /// <summary>Writes into the middle of a box, and smaller when the text is too long for it.</summary>
    private static void Write(
        Frame frame, in DesignFit fit, ManualMenu menu, string content, in MenuBox box, float wantedLineHeight, Color color)
    {
        float lineHeight = MathF.Min(wantedLineHeight, box.Height);
        float space = MathF.Max(1f, box.Width - (2f * menu.Style.RowMargin));
        float width = menu.Font.MeasureWidth(content, lineHeight);
        lineHeight = width > space ? lineHeight * space / width : lineHeight;
        frame.DrawOnScreen(new Text(menu.Font, content)
        {
            Position = new Vector3(fit.ToScreen(box.Center - new Vector2(0f, lineHeight / 2f)), 0f),
            LineHeight = lineHeight * fit.Scale,
            Color = color,
            Alignment = TextAlignment.Center,
        });
    }

    private void DrawBox(Frame frame, in DesignFit fit, in MenuBox box, Color color, ScreenArea clip)
    {
        ScreenArea area = ToPixels(fit, box);

        if (IsVisible(area, clip))
        {
            boxes.DrawPixels(frame, area.Center, new Vector2(area.Width, area.Height), color, clip);
        }
    }

    private static bool IsVisible(in ScreenArea area, in ScreenArea clip)
    {
        return area.Bottom > clip.Top && area.Top < clip.Bottom && !area.IsEmpty;
    }

    private static ScreenArea ToPixels(in DesignFit fit, in MenuBox box)
    {
        Vector2 corner = fit.ToScreen(new Vector2(box.Left, box.Top));
        return new ScreenArea(corner.X, corner.Y, box.Width * fit.Scale, box.Height * fit.Scale);
    }
}
