// 261230_code
// 261230_documentation
namespace Shvlchck.Menus.Tests;

public sealed class NoticeTests
{
    [Fact]
    public void WordsStayForAWhile()
    {
        Notice notice = new(stepsToStay: 2);
        Assert.Null(notice.Words);

        notice.Add("Found: Key");
        notice.Step();
        Assert.Equal("Found: Key", notice.Words);
        notice.Step();
        Assert.Null(notice.Words);
    }

    [Fact]
    public void MoreWordsStandBehindTheOthersAndAllStayAsLong()
    {
        Notice notice = new(stepsToStay: 2);
        notice.Add("Found: Key");
        notice.Step();
        notice.Add("New: Open the gate.");
        notice.Step();

        Assert.Equal("Found: Key  New: Open the gate.", notice.Words);
        notice.Clear();
        Assert.Null(notice.Words);
        notice.Add("Empty.");
        Assert.Equal("Empty.", notice.Words);
    }
}
