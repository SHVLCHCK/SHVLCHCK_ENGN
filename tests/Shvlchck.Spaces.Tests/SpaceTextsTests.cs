// 261231_code
// 261231_documentation
using Shvlchck.Games.Spaces.Shared;

namespace Shvlchck.Spaces.Tests;

public sealed class SpaceTextsTests
{
    [Fact]
    public void NamesBecomeValuesAndKeysStay()
    {
        Assert.Equal("Beaten: 3 of 4.5. Map: {back-to-map}", "Beaten: {beaten} of {all}. Map: {back-to-map}".Fill(("beaten", 3), ("all", 4.5f)));
    }
}
