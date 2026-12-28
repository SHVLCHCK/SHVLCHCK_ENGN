// 261228_code
// 261228_documentation
using System.Numerics;

using Shvlchck.Conversations;
using Shvlchck.Menus;

namespace Shvlchck.Scenes;

/// <summary>A page with everything that was said so far. Choosing a line says it again.</summary>
/// <remarks>Make a new one each time the player opens it, let it step in place of the <see cref="SceneReader"/>, and draw it with a <see cref="SaidPagePainter"/>.</remarks>
public sealed class SaidPage
{
    private readonly SaidPageStyle style;
    private readonly ConversationStyle box;
    private readonly ILineSpeaker? speaker;

    /// <summary>Opens the page at its end, because the player most often missed what was just said.</summary>
    /// <param name="said">What was said, from <see cref="StoryProgress.ListSaid"/>.</param>
    /// <param name="style">How the page looks.</param>
    /// <param name="box">How the box with the words looks. Its design size counts for the page too.</param>
    /// <param name="speaker">Says a line again, or null in a game without voices.</param>
    public SaidPage(IReadOnlyList<SaidLine> said, SaidPageStyle style, ConversationStyle box, ILineSpeaker? speaker = null)
    {
        ArgumentNullException.ThrowIfNull(said);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(box);
        this.style = style;
        this.box = box;
        this.speaker = speaker;
        Said = said;
        List = new ScrollingList(style.List.VisibleLines, said.Count);

        // Nothing was said yet while the directions of the first line happen.
        if (said.Count > 0)
        {
            List.Select(said.Count - 1);
        }
    }

    /// <summary>Gets everything that was said, from the beginning of the story on.</summary>
    public IReadOnlyList<SaidLine> Said { get; }

    /// <summary>Gets which lines show, and which one is selected.</summary>
    public ScrollingList List { get; }

    /// <summary>Gets the line that was said again last, or null.</summary>
    public SaidLine? SaidAgain { get; private set; }

    /// <summary>Moves in the list, or says a line again. Up and down go by one line, and left and right by a page.</summary>
    /// <param name="input">What the player does.</param>
    public void Step(in MenuInput input)
    {
        if (Said.Count == 0)
        {
            return;
        }

        int move = (input.IsDownPressed ? 1 : 0) - (input.IsUpPressed ? 1 : 0)
            + ((input.IsRightPressed ? 1 : 0) - (input.IsLeftPressed ? 1 : 0)) * List.VisibleLines;

        // Going around from the last line to the first would only confuse in a long list.
        List.Select(Math.Clamp(List.Selected + move, 0, List.Count - 1));
        (int Line, bool IsOnBar)? pointed = FindLine(input);

        if (pointed is { IsOnBar: true } bar && input.IsClickDown)
        {
            List.Select(bar.Line);
        }
        else if (pointed is { IsOnBar: false } line && (input.HasMouseMoved || input.IsClickPressed))
        {
            List.Select(line.Line);
        }

        if (input.IsSelectPressed || (input.IsClickPressed && pointed is { IsOnBar: false }))
        {
            SayAgain(Said[List.Selected]);
        }
    }

    private void SayAgain(SaidLine said)
    {
        if (said.Line is StoryLine line && speaker?.Say(line, said.Place) == true)
        {
            SaidAgain = said;
        }
    }

    private (int Line, bool IsOnBar)? FindLine(in MenuInput input)
    {
        if (input.Pointer is not Vector2 pixel)
        {
            return null;
        }

        DesignFit fit = DesignFit.Create(box.DesignWidth, box.DesignHeight, input.ScreenSize);
        Vector2 place = fit.FromScreen(pixel) - new Vector2(style.X, style.ListTop);
        return List.FindLine(place, style.Width, style.List) is int line ? (line, place.X >= style.Width - style.List.BarWidth) : null;
    }
}
