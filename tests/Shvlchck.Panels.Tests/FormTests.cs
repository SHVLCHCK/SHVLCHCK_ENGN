// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels.Tests;

/// <summary>The controls of a form, in which the names stand in one column and the controls in another.</summary>
public sealed class FormTests : IDisposable
{
    private const int FewestLines = 3;
    private const int MostLines = 6;
    private const float ButtonWidth = 90f;

    private readonly TestTool tool;
    private string title = "";
    private string folder = "";
    private string description = "";
    private bool isDropClicked;
    private bool wasButtonClicked;

    public FormTests()
    {
        tool = new TestTool(screen =>
        {
            screen.AlignsNamesRight = true;
            screen.TextField("Title", ref title);
            screen.LeaveRoomRight(ButtonWidth);
            screen.TextField("Folder", ref folder);
            screen.SameLine();
            screen.SetNextWidth(ButtonWidth);
            wasButtonClicked |= screen.Button("Choose");
            screen.TextArea("Description", ref description, lines: FewestLines, mostLines: MostLines, isNameBeside: true);
            isDropClicked |= screen.AddNamedOwnControl("Files", 60f).WasClicked;
        });
    }

    public void Dispose()
    {
        tool.Dispose();
    }

    [Fact]
    public void AllControlsBeginInOneColumn()
    {
        float left = tool.Get("Title").Area.Left;

        Assert.Equal(left, tool.Get("Folder").Area.Left);
        Assert.Equal(left, tool.Get("Description").Area.Left);
        Assert.Equal(left, tool.Get("Files").Area.Left);
    }

    [Fact]
    public void AButtonBesideAFieldEndsWhereTheOtherFieldsEnd()
    {
        ScreenArea field = tool.Get("Folder").Area;
        ScreenArea button = tool.Get("Choose").Area;

        Assert.Equal(field.Top, button.Top);
        Assert.True(field.Right < button.Left);
        Assert.Equal(tool.Get("Title").Area.Right, button.Right);
    }

    [Fact]
    public void TheRoomIsLeftOnlyForTheNextControl()
    {
        Assert.Equal(tool.Get("Title").Area.Right, tool.Get("Description").Area.Right);
    }

    [Fact]
    public void TheButtonWorksWithTheMouse()
    {
        tool.Click("Choose");

        Assert.True(wasButtonClicked);
    }

    [Fact]
    public void ATextGrowsWithItsLinesAndThenScrolls()
    {
        float lineHeight = 18f;
        float empty = tool.Get("Description").Area.Height;
        tool.Click("Description");

        tool.Play("paste \"1\\n2\\n3\\n4\\n5\"\nwait 1 step");
        float grown = tool.Get("Description").Area.Height;
        tool.Play("paste \"\\n6\\n7\\n8\\n9\"\nwait 1 step");
        float full = tool.Get("Description").Area.Height;

        Assert.Equal(empty + (2 * lineHeight), grown);
        Assert.Equal(empty + ((MostLines - FewestLines) * lineHeight), full);
        Assert.Equal("1\n2\n3\n4\n5\n6\n7\n8\n9", description);
    }

    [Fact]
    public void TheNamedOwnControlWorksWithTheMouseAndTheKeyboard()
    {
        tool.Click("Files");
        Assert.True(isDropClicked);
        isDropClicked = false;

        tool.PressKeys("enter");

        Assert.True(isDropClicked);
    }

    [Fact]
    public void AFieldThatGrowsCannotGrowToLessThanItStartsWith()
    {
        string text = "";

        Assert.Throws<ArgumentOutOfRangeException>(() => new TestTool(
            screen => screen.TextArea("Text", ref text, lines: FewestLines, mostLines: FewestLines - 1)));
    }

    /// <summary>A name that stands against its field leaves the left side of the line empty.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NamesStandWhereTheProgramWants(bool isRight)
    {
        string value = "";
        using TestTool form = new(
            screen =>
            {
                screen.AlignsNamesRight = isRight;
                screen.TextField("A", ref value);
            },
            canDraw: true);
        ScreenArea field = form.Get("A").Area;

        Image picture = form.TakeScreenshot();

        Assert.Equal(isRight, IsPlain(picture, field, left: 0, width: (int)field.Left / 2));
        Assert.Equal(!isRight, IsPlain(picture, field, left: (int)field.Left / 2, width: (int)field.Left / 2));
    }

    private static bool IsPlain(Image picture, ScreenArea line, int left, int width)
    {
        Color background = picture.GetPixel(left, (int)line.Top);

        for (int x = left; x < left + width - 2; x++)
        {
            for (int y = (int)line.Top; y < (int)line.Bottom; y++)
            {
                if (picture.GetPixel(x, y) != background)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
