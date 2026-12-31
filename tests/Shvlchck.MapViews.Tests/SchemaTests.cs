// 261230_code
// 261230_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.MapViews.Tests;

public sealed class SchemaTests
{
    [Fact]
    public void TheSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (MapGroundFile.Format.CreateSchema(), "schemas/map-ground.schema.json"),
            (SideGroundFile.Format.CreateSchema(), "schemas/side-ground.schema.json"));
    }
}
