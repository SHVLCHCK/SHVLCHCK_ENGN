// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Story;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Writes a page of the story below the village, and the words of the Landlord in his hall.</summary>
/// <param name="story">The texts.</param>
/// <param name="look">The colors and the size of texts, which are those of a night.</param>
/// <param name="font">The font.</param>
/// <param name="shapes">Draws boxes.</param>
internal sealed class StoryPainter(StoryFile story, NightLookFile look, Font font, PlainShapes shapes)
{
    /// <summary>In heights of a line: the space at the edge of the picture and around a text.</summary>
    private const float Margin = 0.6f;

    /// <summary>How wide a page can be, as a part of the width of the picture.</summary>
    private const float MostWidth = 0.86f;

    /// <summary>Where the words of the Landlord end, as a part of the height, so that they stay below his bar.</summary>
    private const float SpeechTop = 0.17f;

    private (string Hint, bool IsGamepadInUse) shownFor;
    private string hint = "";

    /// <summary>Draws a page at the lower edge, over a little less light.</summary>
    public void DrawPage(Frame frame, StoryPage page, float textScale, Func<string, string> nameKeys, bool isGamepadInUse)
    {
        ScreenSize screen = frame.ScreenSize;
        float lineHeight = look.Texts.LineHeight * screen.Height * textScale;

        if (shownFor != (story.Texts.Hint, isGamepadInUse))
        {
            shownFor = (story.Texts.Hint, isGamepadInUse);
            hint = nameKeys(story.Texts.Hint);
        }

        Text words = Create(page.Text, lineHeight, look.Texts.Color, screen);
        Text small = Create(hint, lineHeight * 0.8f, look.Texts.PlaceColor, screen);
        Vector2 wordsSize = words.Measure();
        Vector2 smallSize = small.Measure();
        float nameHeight = page.Who is null ? 0f : lineHeight * 1.3f;
        float height = nameHeight + wordsSize.Y + smallSize.Y + (lineHeight * 0.5f);
        float top = screen.Height - height - (lineHeight * 1.5f);
        Vector2 box = new(MathF.Max(wordsSize.X, smallSize.X) + (lineHeight * Margin * 2f), height + (lineHeight * Margin * 2f));
        shapes.DrawBox(frame, new Vector2(screen.Width / 2f, top + (height / 2f)), box, look.Texts.Behind);

        if (page.Who is string who)
        {
            Text name = Create(who, lineHeight, look.Texts.PlaceColor, screen);
            frame.DrawOnScreen(name with { Position = new Vector3(screen.Width / 2f, top, 0f) });
        }

        frame.DrawOnScreen(words with { Position = new Vector3(screen.Width / 2f, top + nameHeight, 0f) });
        frame.DrawOnScreen(small with { Position = new Vector3(screen.Width / 2f, top + height - smallSize.Y, 0f) });
    }

    /// <summary>Draws what the Landlord says, below the bar with his stages.</summary>
    public void DrawSpeech(Frame frame, string words, float textScale)
    {
        ScreenSize screen = frame.ScreenSize;
        float lineHeight = look.Texts.LineHeight * screen.Height * textScale;
        Text text = Create(words, lineHeight, look.Texts.Color, screen);
        Vector2 size = text.Measure();
        Vector2 middle = new(screen.Width / 2f, (screen.Height * SpeechTop) + (size.Y / 2f));
        shapes.DrawBox(frame, middle, size + new Vector2(lineHeight * Margin * 2f), look.Texts.Behind);
        frame.DrawOnScreen(text with { Position = new Vector3(middle.X, middle.Y - (size.Y / 2f), 0f) });
    }

    private Text Create(string content, float lineHeight, Color color, ScreenSize screen)
    {
        return new Text(font, content)
        {
            LineHeight = lineHeight,
            Alignment = TextAlignment.Center,
            Color = color,
            WrapWidth = screen.Width * MostWidth,
        };
    }
}
