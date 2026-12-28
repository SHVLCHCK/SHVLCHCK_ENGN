// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Playback;
using Shvlchck.Games.WellSpoken.Telling;
using Shvlchck.Menus;

namespace Shvlchck.Games.WellSpoken.Reading;

/// <summary>The page with everything that was said so far. Choosing a line says it again.</summary>
internal sealed class SaidPage
{
    private readonly ReadingFile file;
    private readonly LineSpeaker speaker;

    /// <summary>Opens the page at its end, because the player most often missed what was just said.</summary>
    public SaidPage(ReadingFile file, LineSpeaker speaker, IReadOnlyList<SaidLine> said)
    {
        this.file = file;
        this.speaker = speaker;
        Said = said;
        List = new ScrollingList(file.SaidPage.List.VisibleLines, said.Count);
        List.Select(said.Count - 1);
    }

    public IReadOnlyList<SaidLine> Said { get; }

    public ScrollingList List { get; }

    /// <summary>The line that was said again last, or null.</summary>
    public SaidLine? SaidAgain { get; private set; }

    /// <summary>Moves in the list, or says a line again.</summary>
    public void Step(in MenuInput input)
    {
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
        if (said.Line is SceneLine line && speaker.Say(line, said.Place))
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

        SaidPageStyle style = file.SaidPage;
        DesignFit fit = DesignFit.Create(file.Box.DesignWidth, file.Box.DesignHeight, input.ScreenSize);
        Vector2 place = fit.FromScreen(pixel) - new Vector2(style.X, style.ListTop);
        return List.FindLine(place, style.Width, style.List) is int line ? (line, place.X >= style.Width - style.List.BarWidth) : null;
    }
}
