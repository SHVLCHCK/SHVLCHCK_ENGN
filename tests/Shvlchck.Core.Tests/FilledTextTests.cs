// 270101_code
// 270101_documentation
namespace Shvlchck.Core.Tests;

public sealed class FilledTextTests
{
    [Fact]
    public void NamesBecomeValuesAndKeysStay()
    {
        Assert.Equal("Beaten: 3 of 4.5. Map: {back-to-map}", "Beaten: {beaten} of {all}. Map: {back-to-map}".Fill(("beaten", 3), ("all", 4.5f)));
    }
}
