// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels.Tests;

/// <summary>Areas side by side, scrolling, names and mistakes.</summary>
public sealed class AreaTests
{
    private static readonly string[] Names = ["left", "right", "bottom", "rest"];

    private readonly Dictionary<string, ScreenArea> seen = [];

    [Fact]
    public void AreasShareTheWindow()
    {
        using TestTool tool = new(DescribeFour);

        Assert.Equal(new ScreenArea(0f, 0f, 200f, 600f), seen["left"]);
        Assert.Equal(new ScreenArea(600f, 0f, 200f, 600f), seen["right"]);

        // Each border takes 8 pixels.
        Assert.Equal(new ScreenArea(208f, 500f, 384f, 100f), seen["bottom"]);
        Assert.Equal(new ScreenArea(208f, 0f, 384f, 492f), seen["rest"]);
    }

    [Fact]
    public void ABorderIsDraggedAndGoesBackWithADoubleClick()
    {
        using TestTool tool = new(DescribeFour);

        tool.Drag(new Vector2(204f, 100f), new Vector2(304f, 300f));
        Assert.Equal(300f, seen["left"].Width);
        Assert.Equal(300f, tool.Screen.GetAreaSize("left"));

        tool.Drag(new Vector2(596f, 100f), new Vector2(546f, 100f));
        Assert.Equal(250f, seen["right"].Width);
        tool.Drag(new Vector2(400f, 496f), new Vector2(400f, 0f));
        Assert.True(seen["rest"].Height >= 100f);

        tool.MoveTo(new Vector2(304f, 100f));
        tool.Play("wait 40 steps\npress press\npress press\nwait 1 step");
        Assert.Equal(200f, seen["left"].Width);
    }

    [Fact]
    public void ABorderIsMovedWithTheArrowKeys()
    {
        using TestTool tool = new(DescribeFour);
        tool.PressKeys("tab");
        Assert.Equal("left button", tool.Keyboard);
        tool.PressKeys("tab");

        tool.PressKeys("right", "right", "left with shift");
        tool.Play("wait 1 step");

        // Two steps of 10 to the right and ten steps back, but never smaller than the smallest size.
        Assert.Equal(120f, seen["left"].Width);
    }

    [Fact]
    public void AnAreaScrollsToAPlaceOnlyWhenTheProgramSaysSo()
    {
        const float LineHeight = 50f;
        int? wanted = 15;
        float top = 0f;
        using TestTool tool = new(screen =>
        {
            screen.BeginArea("area", AreaSide.Rest, options: AreaOptions.NoPadding);
            ScreenArea lines = screen.AddOwnControl("lines", 100f, 20f * LineHeight).Area;
            top = lines.Top;

            if (wanted is int line)
            {
                screen.ScrollTo(lines with { Top = lines.Top + (line * LineHeight), Height = LineHeight });
                wanted = null;
            }

            screen.EndArea();
        });

        // It also works in the first step, in which nobody knows yet how much there is.
        tool.Play("wait 1 step");
        Assert.Equal(600f, top + (16f * LineHeight));

        tool.MoveTo(new Vector2(50f, 100f));
        tool.Play("turn wheel up 20\nwait 2 steps");
        float atTop = top;
        wanted = 3;
        tool.Play("wait 2 steps");
        Assert.Equal(atTop, top);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(20, 15)]
    [InlineData(100, 60)]
    [InlineData(300, 2000)]
    [InlineData(5000, 30)]
    public void AVerySmallWindowIsNoProblem(int width, int height)
    {
        using TestTool tool = new(DescribeFour, width, height);
        tool.PressKeys("tab", "tab", "right", "tab", "tab", "left", "enter");
        tool.MoveTo(new Vector2(width / 2f, height / 2f));
        tool.Play("turn wheel down 5\npress press\nhold press for 3 steps");

        ScreenArea window = new(0f, 0f, width, height);

        foreach (ScreenArea area in seen.Values)
        {
            Assert.True(float.IsFinite(area.Left) && area.Width >= 0f && area.Height >= 0f);
            Assert.True(area.IsEmpty || area.Intersect(window) == area);
        }
    }

    /// <summary>A small window must not destroy how the player arranged everything in a large one.</summary>
    [Fact]
    public void AnAreaKeepsItsSizeForALargerWindow()
    {
        ScreenSize size = new(800, 600);
        using TestTool tool = new(DescribeFour);
        tool.Screen.SetAreaSize("left", 350f);
        tool.Play("wait 1 step");
        Assert.Equal(350f, seen["left"].Width);

        using TestTool small = new(DescribeFour, 300, 200);
        small.Screen.SetAreaSize("left", 350f);
        small.Play("wait 1 step");
        Assert.True(seen["left"].Width < 200f);
        Assert.Equal(350f, small.Screen.GetAreaSize("left"));
        Assert.Equal(800, size.Width);
    }

    [Fact]
    public void AFullAreaScrollsAndTheKeyboardBringsControlsIntoSight()
    {
        using TestTool tool = new(screen =>
        {
            seen["list"] = screen.BeginArea("list", AreaSide.Left, 300f);
            DescribeButtons(screen, 40);
            screen.EndArea();
        });
        Assert.True(tool.Get("Button 30").Visible.IsEmpty);

        tool.MoveTo(new Vector2(100f, 100f));
        tool.Play("turn wheel down 30\nwait 1 step");
        Assert.True(tool.Get("Button 0").Visible.IsEmpty);
        Assert.False(tool.Get("Button 39").Visible.IsEmpty);

        tool.PressKeys("tab");
        tool.Play("wait 2 steps");
        Assert.Equal("Button 0", tool.Keyboard);
        Assert.Equal(tool.Get("Button 0").Area, tool.Get("Button 0").Visible);
        tool.PressKeys("tab with shift", "tab with shift");
        tool.Play("wait 2 steps");
        Assert.Equal(tool.Get(tool.Keyboard!).Area, tool.Get(tool.Keyboard!).Visible);
    }

    /// <summary>What is scrolled out of sight must not be clicked through whatever is there instead.</summary>
    [Fact]
    public void AHiddenControlCannotBeClicked()
    {
        int clicks = 0;
        using TestTool tool = new(
            screen =>
            {
                screen.BeginArea("bottom", AreaSide.Bottom, 300f);
                screen.EndArea();
                screen.BeginArea("list", AreaSide.Rest);
                clicks += DescribeButtons(screen, 40);
                screen.EndArea();
            });

        ScreenArea hidden = tool.Get("Button 10").Area;
        Assert.InRange(hidden.Center.Y, 310f, 600f);
        tool.Click("Button 10");
        Assert.Equal(0, clicks);
        tool.Click("Button 3");
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void ArrowKeysGoToTheNextControlInThatDirection()
    {
        using TestTool tool = new(screen =>
        {
            screen.Button("1");
            screen.SameLine();
            screen.Button("2");
            screen.SameLine();
            screen.Button("3");
            screen.Button("4");
        });

        tool.PressKeys("tab", "right", "right");
        Assert.Equal("3", tool.Keyboard);
        tool.PressKeys("left");
        Assert.Equal("2", tool.Keyboard);
        tool.PressKeys("down");
        Assert.Equal("4", tool.Keyboard);
        tool.PressKeys("up", "tab with shift");
        Assert.Equal("4", tool.Keyboard);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void EverythingGrowsWithTheSystemOnWholePixels(float scale)
    {
        using TestTool tool = new(DescribeFour, 1600, 1200, scale);

        Assert.Equal(scale, tool.Screen.Scale);
        Assert.Equal(200f * scale, seen["left"].Width);
        ScreenArea button = tool.Get("left button").Area;
        Assert.Equal(MathF.Round(30f * scale), button.Height, 1f);
        Assert.Equal(new Vector4(MathF.Round(button.Left), MathF.Round(button.Top), MathF.Round(button.Width), MathF.Round(button.Height)),
            new Vector4(button.Left, button.Top, button.Width, button.Height));
    }

    [Fact]
    public void ThePlayerCanMakeEverythingLarger()
    {
        using TestTool tool = new(DescribeFour, displayScale: 1.5f);
        float before = tool.Get("left button").Area.Height;

        tool.Screen.Zoom = 2f;
        tool.Play("wait 1 step");

        Assert.Equal(3f, tool.Screen.Scale);
        Assert.Equal(2f * before, tool.Get("left button").Area.Height);
        Assert.Throws<ArgumentException>(() => tool.Screen.Zoom = 4f);
        Assert.Throws<ArgumentException>(() => tool.Screen.Zoom = float.NaN);
    }

    [Fact]
    public void ALineOfAListCanHaveControlsWithTheSameNames()
    {
        List<int> removed = [];
        using TestTool tool = new(screen =>
        {
            for (int index = 0; index < 3; index++)
            {
                screen.BeginNames(index);

                if (screen.Button("Remove"))
                {
                    removed.Add(index);
                }

                screen.EndNames();
            }
        });

        tool.PressKeys("tab", "tab", "enter");

        Assert.Equal([1], removed);
    }

    [Fact]
    public void TwoControlsWithOneNameAreAMistake()
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => new TestTool(screen =>
        {
            screen.Button("Save");
            screen.Button("Save");
        }));

        Assert.Equal("SHV17001", error.Code);
        Assert.Contains("\"Save##2\"", error.Message);
    }

    [Fact]
    public void AForgottenEndIsAMistake()
    {
        AssertWrongOrder(screen => screen.BeginArea("left", AreaSide.Left, 100f), "The area 'left' was not ended.");
        AssertWrongOrder(screen => screen.BeginNames(1), "BeginNames was called more often");
        AssertWrongOrder(screen => screen.BeginDisabled(), "BeginDisabled was called more often");
        AssertWrongOrder(screen => screen.BeginDisabled(false), "BeginDisabled was called more often");
        AssertWrongOrder(screen => screen.EndDisabled(), "EndDisabled was called more often");
        AssertWrongOrder(screen => screen.EndNames(), "EndNames");
        AssertWrongOrder(screen => screen.EndArea(), "EndArea");
    }

    [Fact]
    public void TheStateSaysWhereToPoint()
    {
        using TestTool tool = new(DescribeFour);
        tool.PressKeys("tab");

        Assert.Contains("\"keyboard\": \"left button\"", tool.Report);
        Assert.Contains("\"name\": \"rest button\"", tool.Report);
    }

    private static void AssertWrongOrder(Action<ToolScreen> describe, string expected)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => new TestTool(describe));

        Assert.Equal("SHV17002", error.Code);
        Assert.Contains(expected, error.Message);
    }

    private static int DescribeButtons(ToolScreen screen, int count)
    {
        int clicks = 0;

        for (int index = 0; index < count; index++)
        {
            clicks += screen.Button($"Button {index}") ? 1 : 0;
        }

        return clicks;
    }

    private void DescribeFour(ToolScreen screen)
    {
        foreach (string name in Names)
        {
            (AreaSide side, float size) = name switch
            {
                "left" => (AreaSide.Left, 200f),
                "right" => (AreaSide.Right, 200f),
                "bottom" => (AreaSide.Bottom, 100f),
                _ => (AreaSide.Rest, 0f),
            };
            seen[name] = screen.BeginArea(name, side, size);
            screen.Button(name + " button");
            screen.EndArea();
        }
    }
}
