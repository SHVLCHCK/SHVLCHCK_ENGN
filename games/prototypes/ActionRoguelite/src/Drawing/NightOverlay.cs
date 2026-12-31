// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.FightViews;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Writes over the picture where she is and what there is to know, and covers it on the way to another room.</summary>
/// <param name="look">The texts and their colors.</param>
/// <param name="bagLook">The texts about things.</param>
/// <param name="fade">The color of the cover.</param>
/// <param name="font">The font.</param>
/// <param name="shapes">Draws boxes.</param>
/// <param name="bossBar">The bar with the stages of the Landlord.</param>
/// <param name="bossTitle">His name above it.</param>
internal sealed class NightOverlay(
    NightLookFile look, BagLookFile bagLook, Color fade, Font font, PlainShapes shapes, BossBar bossBar, BossTitle bossTitle)
{
    /// <summary>In heights of a line: the space at the edge of the picture and around a text.</summary>
    private const float Margin = 0.6f;

    /// <summary>In heights of a line: how far above the lower edge the texts end. The line with the keys is below them, and the ways at the back stay free.</summary>
    private const float AboveEdge = 2.3f;

    /// <summary>How wide a line can be, as a part of the width of the picture.</summary>
    private const float MostWidth = 0.8f;

    private readonly NightWords words = new(look, bagLook);

    /// <summary>Filling in a text makes a new one, so it only happens when something about it changes.</summary>
    private (string? Text, SavedNight Night, CarryingNews News, bool IsGamepadInUse) shownFor;
    private string? shown;
    private (string? Text, SavedNight Night) placeFor;
    private string place = "";

    /// <summary>Draws the texts and the cover.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="run">The night.</param>
    /// <param name="textScale">How large the player wants texts.</param>
    /// <param name="nameKeys">Puts the names of keys and buttons into a text.</param>
    /// <param name="isGamepadInUse">Whether the player uses a gamepad, which has other names for its buttons.</param>
    public void Draw(Frame frame, NightRun run, float textScale, Func<string, string> nameKeys, bool isGamepadInUse)
    {
        float lineHeight = look.Texts.LineHeight * frame.ScreenSize.Height * textScale;
        WritePlace(frame, run, lineHeight);

        if (run.Visit.Hall is { IsOver: false })
        {
            bossBar.Draw(frame, run.Visit.Enemies);
            WriteBossTitle(frame, textScale);
        }

        // On the way to another room, nobody can read.
        if (run.Cover == 0f && FindText(run, nameKeys, isGamepadInUse) is string text)
        {
            Write(frame, text, lineHeight);
        }

        if (run.Cover > 0f)
        {
            shapes.Cover(frame, fade with { Alpha = run.Cover });
        }
    }

    private string? FindText(NightRun run, Func<string, string> nameKeys, bool isGamepadInUse)
    {
        string? text = words.Find(run);

        if (shownFor.Text != text || shownFor.Night != run.Night || shownFor.News != run.Visit.News || shownFor.IsGamepadInUse != isGamepadInUse)
        {
            shownFor = (text, run.Night, run.Visit.News, isGamepadInUse);
            shown = text is null ? null : nameKeys(CarryingWords.Fill(words.Fill(text, run.Place, run.Night.Number, run.Tally), run.Visit));
        }

        return shown;
    }

    private void WritePlace(Frame frame, NightRun run, float lineHeight)
    {
        string text = words.FindPlace(run.Place);

        if (placeFor.Text != text || placeFor.Night != run.Night)
        {
            placeFor = (text, run.Night);
            place = words.Fill(text, run.Place, run.Night.Number, run.Night.Tally);
        }

        frame.DrawOnScreen(new Text(font, place)
        {
            LineHeight = lineHeight,
            Position = new Vector3(frame.ScreenSize.Width - (lineHeight * Margin), lineHeight * Margin, 0f),
            Alignment = TextAlignment.Right,
            Color = look.Texts.PlaceColor,
        });
    }

    private void WriteBossTitle(Frame frame, float textScale)
    {
        frame.DrawOnScreen(new Text(font, bossTitle.Text)
        {
            LineHeight = bossTitle.LineHeight * frame.ScreenSize.Height * textScale,
            Position = new Vector3(frame.ScreenSize.Width / 2f, bossTitle.Top * frame.ScreenSize.Height, 0f),
            Alignment = TextAlignment.Center,
            Color = bossTitle.Color,
        });
    }

    private void Write(Frame frame, string content, float lineHeight)
    {
        ScreenSize screen = frame.ScreenSize;
        Text text = new(font, content)
        {
            LineHeight = lineHeight,
            Alignment = TextAlignment.Center,
            Color = look.Texts.Color,
            WrapWidth = screen.Width * MostWidth,
        };
        Vector2 size = text.Measure();
        Vector2 middle = new(screen.Width / 2f, screen.Height - (lineHeight * AboveEdge) - (size.Y / 2f));
        shapes.DrawBox(frame, middle, size + new Vector2(lineHeight * Margin * 2f), look.Texts.Behind);
        frame.DrawOnScreen(text with { Position = new Vector3(middle.X, middle.Y - (size.Y / 2f), 0f) });
    }
}
