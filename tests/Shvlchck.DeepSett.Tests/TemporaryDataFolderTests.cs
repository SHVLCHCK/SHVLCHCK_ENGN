// 261226_code
// 261226_documentation
using System.Text;

namespace Shvlchck.DeepSett.Tests;

public sealed class TemporaryDataFolderTests
{
    [Fact]
    public void ATextWithSeveralLinesIsFoundInAFileWithWindowsLineEndings()
    {
        using TemporaryDataFolder folder = new();
        folder.Write("areas.json", "first\r\nsecond\r\n");

        folder.Change("areas.json", "first\nsecond", "changed");

        Assert.Equal("changed\n", Encoding.UTF8.GetString(folder.Data.ReadBytes("areas.json")));
    }
}
