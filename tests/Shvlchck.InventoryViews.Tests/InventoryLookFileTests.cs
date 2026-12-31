// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.InventoryViews.Tests;

/// <summary>The mistakes in the look of a page that its schema cannot find.</summary>
public sealed class InventoryLookFileTests
{
    [Fact]
    public void TheSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((InventoryLookFile.Format.CreateSchema(), "schemas/inventory-look.schema.json"));
    }

    [Theory]
    [InlineData("\"left\": 400, \"top\": 60", "\"left\": 120, \"top\": 60", 8, "Square 0 of the grid 'chest' lies on top of this: Square 0 of the grid 'bag'.")]
    [InlineData("\"left\": 400, \"top\": 60", "\"left\": 700, \"top\": 60", 8, "Square 1 of the grid 'chest' is outside of the design, which is 800 by 450.")]
    [InlineData("\"buttons\": [20, 600]", "\"buttons\": [20, 790]", 22, "The button 'Use' is outside of the design")]
    [InlineData("\"hint\": [20, 460, 360, 100]", "\"hint\": [20, 460]", 21, "'hint' needs 4 numbers, but it has 2.")]
    [InlineData("\"noRoom\": \"No room.\", ", "", 43, "'answers' needs a text for 'noRoom'.")]
    [InlineData("\"closed\": { \"chest\"", "\"closed\": { \"box\"", 42, "There is no grid 'box'. The grids are 'bag', 'chest', 'worn'.")]
    [InlineData("{ \"command\": \"close\", \"text\": \"Back\" }", "{ \"command\": \"sort\", \"text\": \"Back\" }", 25, "'buttons' needs exactly one for 'close'")]
    public void AMistakeIsFoundInItsLine(string right, string wrong, int line, string expected)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => PageExample.Load(PageExample.Look.Replace(right, wrong, StringComparison.Ordinal)));
        Assert.Equal("SHV34001", error.Code);
        Assert.Contains($"page.json, line {line}, column", error.Message, StringComparison.Ordinal);
        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
    }

    /// <summary>A thing must not disappear because somebody makes the window narrow.</summary>
    [Fact]
    public void EveryLayoutShowsTheSameGrids()
    {
        const string Second = "        \"worn\": { \"left\": 300, \"top\": 60, \"columns\": 1, \"heading\": \"\" }";
        string contents = PageExample.Look.ReplaceLineEndings("\n").Replace("\"heading\": \"Chest\" },\n" + Second, "\"heading\": \"Chest\" }", StringComparison.Ordinal);
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => PageExample.Load(contents));
        Assert.Contains("The first layout shows the grid 'worn', so this one needs it too.", error.Message, StringComparison.Ordinal);
    }
}
