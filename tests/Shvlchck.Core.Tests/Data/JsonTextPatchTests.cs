// 261228_code
// 261228_documentation
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Tests.Data;

public sealed class JsonTextPatchTests
{
    private const string Text = """
        {
          "name": "Größe",
          "size": 1.50,

          "parts": [
            { "id": "a", "count": [1,  2] },
            { "id": "b" }
          ],
          "empty": {}
        }
        """;

    [Fact]
    public void AValueIsReplacedAndNothingElse()
    {
        Assert.Equal(Text.Replace("[1,  2]", "7"), JsonTextPatch.Set(Text, ["parts", "[0]", "count"], "7"));
        Assert.Equal(Text.Replace("1.50", "2"), JsonTextPatch.Set(Text, ["size"], "2"));
    }

    [Fact]
    public void WindowsLineEndsStay()
    {
        string text = Text.ReplaceLineEndings("\r\n");

        Assert.Equal(text.Replace("1.50", "2"), JsonTextPatch.Set(text, ["size"], "2"));
        Assert.Contains("\r\n  \"empty\": {},\r\n  \"new\": 1\r\n}", JsonTextPatch.Set(text, ["new"], "1"));
    }

    [Fact]
    public void ANewValueLooksLikeItsNeighbors()
    {
        Assert.Contains("""{ "id": "b", "count": 3 }""", JsonTextPatch.Set(Text, ["parts", "[1]", "count"], "3"));
        Assert.Contains("""{ "x": 3 }""", JsonTextPatch.Set(Text, ["empty", "x"], "3"));
        Assert.Contains(
            "  \"speed\": 2,\n\n  \"parts\"", JsonTextPatch.Set(Text, ["speed"], "2", before: "parts").ReplaceLineEndings("\n"));
    }

    [Fact]
    public void AValueIsRemovedWithItsComma()
    {
        Assert.Contains("""{ "id": "a" }""", JsonTextPatch.Remove(Text, "parts", "[0]", "count"));
        Assert.Contains("""{ "count": [1,  2] }""", JsonTextPatch.Remove(Text, "parts", "[0]", "id"));
        Assert.Equal(Text, JsonTextPatch.Remove(Text, "missing"));
    }

    [Fact]
    public void AddingAndRemovingLeavesTheTextAsItWas()
    {
        Assert.Equal(Text, JsonTextPatch.Remove(JsonTextPatch.Set(Text, ["new"], "1"), "new"));
        Assert.Equal(Text, JsonTextPatch.Remove(JsonTextPatch.Set(Text, ["speed"], "2", before: "size"), "speed"));
    }

    [Fact]
    public void AValueIsFoundAsItIsWritten()
    {
        Assert.Equal("1.50", JsonTextPatch.Find(Text, "size"));
        Assert.Equal("[1,  2]", JsonTextPatch.Find(Text, "parts", "[0]", "count"));
        Assert.Null(JsonTextPatch.Find(Text, "parts", "[5]"));
    }

    [Fact]
    public void AGroupThatIsNotThereIsAnError()
    {
        Assert.Throws<ArgumentException>(() => JsonTextPatch.Set(Text, ["nothing", "x"], "1"));
    }

    [Fact]
    public void ATextKeepsItsLetters()
    {
        Assert.Equal("\"csb's \\\"blast\\\" ü\"", JsonTextPatch.Quote("csb's \"blast\" ü"));
    }
}
