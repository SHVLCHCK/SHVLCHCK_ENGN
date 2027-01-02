// 270101_code
// 270101_documentation
// Only with the times.
using Shvlchck.Core;
using Shvlchck.Games.Blank.Shared;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Records;

namespace Shvlchck.Games.Blank.BestTimes;

/// <summary>The page with the best times. It is a place like all others, so the title screen has a line for it.</summary>
internal sealed class BestTimesSpace : ISpace, IDisposable
{
    private readonly ResultsMenu page;
    private readonly Font font;
    private readonly MenuPainter painter;

    public BestTimesSpace(SpaceTools tools)
    {
        BestTimesFile file = tools.Data.Read(BestTimesFile.FileName, BestTimesFile.Format);
        GameRecords records = GameRecords.Load(
            tools.Data, BestTimesFile.RecordsFileName, new SafePlayerFiles(tools.PlayerFiles), [BestTimesFile.ListName]);
        ResultLine[] lines = [.. records.GetResults(BestTimesFile.ListName)
            .Select(result => new ResultLine(records.Format(BestTimesFile.ListName, result.Value)))];

        MenuStyle style = tools.Data.Read(MenusFile.FileName, MenusFile.Format).Style;
        page = new ResultsMenu(file.Page, style, [new ResultsList(file.ListTitle, lines)]);
        font = Font.Load(tools.Data, style.Font, tools.Graphics);
        painter = new MenuPainter(style, font, tools.Graphics);
    }

    public string TopText => "";

    public string HelpText => "";

    public bool KeepsAllKeys => true;

    public bool IsOver { get; private set; }

    public void Step(InputState input)
    {
        IsOver = page.Step(input).IsLeaving;
    }

    public void Draw(Frame frame, float blend)
    {
        painter.Draw(frame, page);
    }

    public void ReportState(GameState state)
    {
        page.ReportState(state);
    }

    public void Dispose()
    {
        font.Dispose();
    }
}
