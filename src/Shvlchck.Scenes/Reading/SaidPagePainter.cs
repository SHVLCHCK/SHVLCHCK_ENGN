// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Scenes;

/// <summary>Draws a <see cref="SaidPage"/> on the screen, over everything else.</summary>
/// <remarks>It stays ready until the game ends. Dispose it only when the game makes another one, such as after the player chose larger words.</remarks>
public sealed class SaidPagePainter : IDisposable
{
    private readonly SaidPageStyle style;
    private readonly ConversationStyle box;
    private readonly IReadOnlyDictionary<string, SceneCastMember> cast;
    private readonly Font font;
    private readonly PlainBoxes boxes;
    private readonly ScrollingListPainter list;

    /// <summary>Prepares for drawing. Call this while the game loads.</summary>
    /// <param name="style">How the page looks.</param>
    /// <param name="box">How the box with the words looks. The page breaks every text into the same lines.</param>
    /// <param name="cast">Everybody who can speak, for their names and colors.</param>
    /// <param name="font">The font of the box.</param>
    /// <param name="graphics">The graphics card.</param>
    public SaidPagePainter(
        SaidPageStyle style, ConversationStyle box, IReadOnlyDictionary<string, SceneCastMember> cast, Font font, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(box);
        ArgumentNullException.ThrowIfNull(cast);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(graphics);
        this.style = style;
        this.box = box;
        this.cast = cast;
        this.font = font;
        boxes = new PlainBoxes(graphics);
        list = new ScrollingListPainter(style.List, font, graphics);
    }

    /// <summary>Frees what it needs on the graphics card. The font stays.</summary>
    public void Dispose()
    {
        list.Dispose();
        boxes.Dispose();
    }

    /// <summary>Draws the page.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="page">The page.</param>
    public void Draw(Frame frame, SaidPage page)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(page);
        DesignFit fit = DesignFit.Create(box.DesignWidth, box.DesignHeight, frame.ScreenSize);
        Vector2 screen = new(frame.ScreenSize.Width, frame.ScreenSize.Height);
        boxes.DrawPixels(frame, screen / 2f, screen, style.Shade);
        float middle = style.X + (style.Width / 2f);
        Write(frame, fit, style.Heading, style.HeadingText, style.HeadingText.Color, new Vector2(middle, style.HeadingTop), TextAlignment.Center);
        Write(frame, fit, style.Help, style.HelpText, style.HelpText.Color, new Vector2(middle, style.HelpTop), TextAlignment.Center);

        // Each line has a name and several rows of words, so the list only draws what is behind them.
        list.Draw(frame, page.List, fit, new Vector2(style.X, style.ListTop), style.Width, _ => string.Empty);

        for (int shown = 0; shown < page.List.ShownCount; shown++)
        {
            float top = style.ListTop + (shown * style.List.RowHeight) + (style.List.RowMargin / 2f);
            DrawLine(frame, fit, page.Said[page.List.FirstVisible + shown], new Vector2(style.X + style.List.RowMargin, top));
        }
    }

    private void DrawLine(Frame frame, in DesignFit fit, SaidLine said, Vector2 place)
    {
        if (said.Line?.Who is string who && cast.TryGetValue(who, out SceneCastMember? member))
        {
            Write(frame, fit, member.Name, style.Words, member.NameColor ?? style.Words.Color, place);
        }

        Color color = said.Line is null ? style.AnswerColor : style.Words.Color;

        foreach ((int index, string line) in box.SplitIntoLines(font, said.Text).Index())
        {
            Write(frame, fit, line, style.Words, color, place + new Vector2(0f, (index + 1) * style.Words.LineHeight));
        }
    }

    private void Write(
        Frame frame, in DesignFit fit, string content, TextStyle look, Color color, Vector2 place, TextAlignment alignment = TextAlignment.Left)
    {
        frame.DrawOnScreen(new Text(font, content)
        {
            Position = new Vector3(fit.ToScreen(place), 0f),
            LineHeight = look.LineHeight * fit.Scale,
            Color = color,
            Alignment = alignment,
        });
    }
}
