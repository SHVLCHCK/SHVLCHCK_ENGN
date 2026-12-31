// 261230_code
// 261230_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Menus.Tests;

public sealed class ScreenTextFileTests
{
    [Fact]
    public void TheSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((ScreenTextFile.Format.CreateSchema(), "schemas/screen-text.schema.json"));
    }
}
