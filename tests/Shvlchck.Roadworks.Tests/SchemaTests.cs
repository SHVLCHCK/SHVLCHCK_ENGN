// 261227_code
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
            (BuggyFile.Format.CreateSchema(), "games/Roadworks/src/schemas/buggy.schema.json"),
            (CamerasFile.Format.CreateSchema(), "games/Roadworks/src/schemas/camera.schema.json"),
            (CarColorsFile.Format.CreateSchema(), "games/Roadworks/src/schemas/car-colors.schema.json"),
            (CarFile.Format.CreateSchema(), "games/Roadworks/src/schemas/car.schema.json"),
            (DriversFile.Format.CreateSchema(), "games/Roadworks/src/schemas/drivers.schema.json"),
            (HudFile.Format.CreateSchema(), "games/Roadworks/src/schemas/hud.schema.json"),
            (LookFile.Format.CreateSchema(), "games/Roadworks/src/schemas/look.schema.json"),
            (MenusFile.Format.CreateSchema(), "games/Roadworks/src/schemas/menus.schema.json"),
            (MusicFile.Format.CreateSchema(), "games/Roadworks/src/schemas/music.schema.json"),
            (RaceFile.Format.CreateSchema(), "games/Roadworks/src/schemas/race.schema.json"),
            (RoadsFile.Format.CreateSchema(), "games/Roadworks/src/schemas/roads.schema.json"),
            (RulesFile.Format.CreateSchema(), "games/Roadworks/src/schemas/rules.schema.json"),
            (SceneryFile.Format.CreateSchema(), "games/Roadworks/src/schemas/scenery.schema.json"),
            (SoundsFile.Format.CreateSchema(), "games/Roadworks/src/schemas/sounds.schema.json"),
            (TrackFile.Format.CreateSchema(), "games/Roadworks/src/schemas/track.schema.json"),
            (TracksFile.Format.CreateSchema(), "games/Roadworks/src/schemas/tracks.schema.json"),
            (WorldFile.Format.CreateSchema(), "games/Roadworks/src/schemas/world.schema.json"));
    }
}
