// 261228_code
// 261228_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Panels.Tests;

public sealed class PanelStyleTests
{
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((PanelStyle.Format.CreateSchema(), "schemas/panels.schema.json"));
    }
}
