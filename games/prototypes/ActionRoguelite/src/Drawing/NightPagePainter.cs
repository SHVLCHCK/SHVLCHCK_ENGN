// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;
using Shvlchck.LevelPlans;
using Shvlchck.MapRooms;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws the page with the map of a night.</summary>
/// <param name="look">What the page and the signs look like.</param>
/// <param name="painter">Writes the texts as in all other menus.</param>
/// <param name="shapes">Draws boxes and lines.</param>
/// <param name="shelf">The pictures of the signs.</param>
internal sealed class NightPagePainter(NightLookFile look, MenuPainter painter, PlainShapes shapes, PictureShelf shelf)
{
    /// <summary>How large the star is behind the sign of the place where she is, as a part of the sign.</summary>
    private const float StarShare = 1.13f;

    /// <summary>How strongly a sign shows of a place that she can no longer reach or has not taken.</summary>
    private const float MissedShare = 0.45f;

    private readonly NightPageLook page = look.Page;
    private readonly Dictionary<string, SpriteSheet> signs = look.Signs.ToDictionary(
        sign => sign.Key, sign => new SpriteSheet(shelf.Get(sign.Value.Picture), 1f));

    /// <summary>Draws the page.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="night">The page.</param>
    /// <param name="style">The style of the menus, with the size of text that the player chose.</param>
    /// <param name="nights">How many nights there are.</param>
    public void Draw(Frame frame, NightPage night, MenuStyle style, int nights)
    {
        DesignFit fit = DesignFit.Create(style.DesignWidth, style.DesignHeight, frame.ScreenSize);
        float middle = style.DesignWidth / 2f;
        shapes.Cover(frame, style.Shade with { Alpha = 0.92f });
        painter.Write(frame, page.Heading, page.Text, middle, page.HeadingTop);
        DrawNumber(frame, night, style, fit);

        if (night.Plan is LevelPlan plan)
        {
            DrawMap(frame, fit, plan, night.Current, new MenuBox(page.Map[0], page.Map[1], page.Map[2], page.Map[3]));
        }

        DrawLegend(frame, fit, style);
        string help = night.Current is not null
            ? page.HelpInPause
            : night.Plan is null
                ? page.WrongNumber.Replace("{nights}", nights.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                : page.Help;
        painter.Write(frame, help, page.Text, middle, page.HelpTop);
        DrawButtons(frame, night, style, fit);
    }

    /// <summary>Draws only the map of a plan, such as for comparing several nights.</summary>
    public void DrawMap(Frame frame, DesignFit fit, LevelPlan plan, SavedNight? night, MenuBox area)
    {
        LevelPlanMap map = new(plan);

        foreach (LevelPlanPlace place in plan.Places)
        {
            foreach (int next in place.LeadsTo)
            {
                bool isTaken = night is not null && IsTaken(night, place.Number, next);
                shapes.DrawLine(
                    frame,
                    fit.ToScreen(Find(place)),
                    fit.ToScreen(Find(plan.Places[next])),
                    page.LineWidth * fit.Scale * (isTaken ? 2f : 1f),
                    isTaken ? page.TakenLine : page.Line);
            }
        }

        foreach (LevelPlanPlace place in plan.Places)
        {
            DrawPlace(frame, fit, Find(place), place, night);
        }

        // The hall is below all levels, so its number would promise too much.
        foreach (int level in plan.Places.Where(place => place.Kind != RoomKinds.Hall).Select(place => place.Level).Distinct())
        {
            string name = page.Level.Replace("{level}", (level + 1).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            painter.Write(frame, name, page.Text, area.Left + (map.FindMiddle(level) * area.Width), area.Top - page.Text.LineHeight);
        }

        Vector2 Find(LevelPlanPlace place)
        {
            return new Vector2(area.Left, area.Top) + (map.Find(place) * new Vector2(area.Width, area.Height));
        }
    }

    private void DrawPlace(Frame frame, DesignFit fit, Vector2 middle, LevelPlanPlace place, SavedNight? night)
    {
        if (night?.Place == place.Number)
        {
            DrawStar(frame, fit.ToScreen(middle), page.SignSize * StarShare * fit.Scale, page.TakenLine with { Alpha = 1f });
        }

        bool isMissed = night is not null && place.Number < night.Place && !night.Visited.Contains(place.Number);
        Color tint = isMissed ? new Color(MissedShare, MissedShare, MissedShare) : Color.White;
        DrawSign(frame, fit, place.Kind, middle, page.SignSize, tint);
    }

    /// <summary>Two boxes that are turned against each other are a star with eight points.</summary>
    private void DrawStar(Frame frame, Vector2 middle, float size, Color color)
    {
        shapes.DrawBox(frame, middle, new Vector2(size), color);
        Vector2 half = Vector2.Transform(new Vector2(size / 2f, 0f), Matrix3x2.CreateRotation(MathF.PI / 4f));
        shapes.DrawLine(frame, middle - half, middle + half, size, color);
    }

    private void DrawSign(Frame frame, DesignFit fit, string kind, Vector2 middle, float size, Color tint)
    {
        frame.DrawOnScreen(new Sprite(signs[kind])
        {
            Position = new Vector3(fit.ToScreen(middle), 0f),
            Size = new Vector2(size * fit.Scale),
            Tint = tint,
        });
    }

    private void DrawNumber(Frame frame, NightPage night, MenuStyle style, DesignFit fit)
    {
        for (int digit = 0; digit < night.Digits.Count; digit++)
        {
            MenuBox box = night.GetDigitBox(digit);
            bool isSelected = night.Current is null && digit == night.SelectedDigit;

            if (isSelected)
            {
                DrawBox(frame, fit, box, style.SelectedRowColor);
            }

            TextStyle text = isSelected ? page.Digits with { Color = style.SelectedColor } : page.Digits;
            painter.Write(frame, night.Digits[digit].ToString(CultureInfo.InvariantCulture), text, box.Center.X, box.Top);
        }
    }

    private void DrawLegend(Frame frame, DesignFit fit, MenuStyle style)
    {
        float width = (style.DesignWidth - (2f * page.Map[0])) / look.Signs.Count;
        float left = page.Map[0];
        float size = page.Text.LineHeight * 1.3f;

        foreach ((string kind, SignEntry sign) in look.Signs)
        {
            DrawSign(frame, fit, kind, new Vector2(left + (size / 2f), page.LegendTop + (page.Text.LineHeight / 2f)), size, Color.White);
            TextStyle text = page.Text with { LineHeight = page.Text.LineHeight * 0.8f };
            painter.Write(frame, sign.Name, text, left + (size * 1.2f), page.LegendTop + (page.Text.LineHeight * 0.1f), TextAlignment.Left);
            left += width;
        }
    }

    private void DrawButtons(Frame frame, NightPage night, MenuStyle style, DesignFit fit)
    {
        for (int button = night.Current is null ? 0 : 1; button < page.Buttons.Count; button++)
        {
            MenuBox box = night.GetButton(button);
            bool isMain = button == 0 || night.Current is not null;

            if (isMain && (night.Plan is not null || night.Current is not null))
            {
                DrawBox(frame, fit, box, style.SelectedRowColor);
            }

            float top = box.Center.Y - (style.Item.LineHeight / 2f);
            painter.Write(frame, page.Buttons[button], isMain ? style.Item with { Color = style.SelectedColor } : style.Item, box.Center.X, top);
        }
    }

    private void DrawBox(Frame frame, DesignFit fit, MenuBox box, Color color)
    {
        shapes.DrawBox(frame, fit.ToScreen(box.Center), new Vector2(box.Width, box.Height) * fit.Scale, color);
    }

    /// <summary>She took a way when she was at both ends of it, one after the other.</summary>
    private static bool IsTaken(SavedNight night, int from, int to)
    {
        for (int visit = 1; visit < night.Visited.Count; visit++)
        {
            if (night.Visited[visit - 1] == from && night.Visited[visit] == to)
            {
                return true;
            }
        }

        return false;
    }
}
