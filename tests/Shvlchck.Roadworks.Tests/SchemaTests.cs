// 261226_code
// 261226_documentation
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roadworks.Tests;

public sealed class SchemaTests
{
    /// <summary>When a record of a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (AreaFile.Format.CreateSchema(), "games/Roadworks/src/schemas/area.schema.json"),
            (CamerasFile.Format.CreateSchema(), "games/Roadworks/src/schemas/camera.schema.json"),
            (CarFile.Format.CreateSchema(), "games/Roadworks/src/schemas/car.schema.json"),
            (HudFile.Format.CreateSchema(), "games/Roadworks/src/schemas/hud.schema.json"),
            (LookFile.Format.CreateSchema(), "games/Roadworks/src/schemas/look.schema.json"),
            (MenusFile.Format.CreateSchema(), "games/Roadworks/src/schemas/menus.schema.json"),
            (WorldFile.Format.CreateSchema(), "games/Roadworks/src/schemas/world.schema.json"));
    }
}
