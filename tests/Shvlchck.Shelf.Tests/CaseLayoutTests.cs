// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Editors.Shelf;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>Where boards and cartridges go in windows of different sizes.</summary>
public sealed class CaseLayoutTests
{
    private static readonly CaseFile Look = ReadLook();

    [Fact]
    public void AnOrdinaryWindowHasTwoBoardsAndFiveColumns()
    {
        CaseLayout layout = new(Look, 1280f, 720f, cartridges: 2);

        Assert.Equal((5, 1, 2), (layout.Columns, layout.Rows, layout.Boards));
        Assert.Equal((326f, 622f, 708f), (layout.FindBoard(0), layout.FindBoard(1), layout.Bottom));
        Assert.Equal((150f, 382f), (layout.FindMiddle(0), layout.FindMiddle(1)));
        Assert.Equal((40f, 1240f), (layout.InnerLeft, layout.InnerRight));
    }

    [Theory]
    [InlineData(1920f, 7)]
    [InlineData(1280f, 5)]
    [InlineData(538f, 2)]
    [InlineData(537f, 1)]
    [InlineData(1f, 1)]
    public void AsManyCartridgesStandOnABoardAsFit(float width, int columns)
    {
        Assert.Equal(columns, new CaseLayout(Look, width, 720f, cartridges: 2).Columns);
    }

    [Theory]
    [InlineData(1f, 2)]
    [InlineData(1015f, 2)]
    [InlineData(1016f, 3)]
    [InlineData(1312f, 4)]
    public void AHigherWindowHasMoreBoards(float height, int boards)
    {
        CaseLayout layout = new(Look, 1280f, height, cartridges: 2);

        Assert.Equal(boards, layout.Boards);
        Assert.True(layout.Bottom >= Math.Max(708f, height - 12f));
    }

    [Fact]
    public void MoreCartridgesGoToTheNextBoardAndAnEmptyOneFollows()
    {
        CaseLayout layout = new(Look, 1280f, 720f, cartridges: 11);

        Assert.Equal((3, 4), (layout.Rows, layout.Boards));
        Assert.Equal((150f, 622f), (layout.FindMiddle(5), layout.FindBoardOf(5)));
        Assert.Equal((150f, 918f), (layout.FindMiddle(10), layout.FindBoardOf(10)));
        Assert.Equal(1300f, layout.Bottom);
    }

    private static CaseFile ReadLook()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/Shelf/src/data"));
        return data.Read(CaseFile.FileName, CaseFile.Format);
    }
}
