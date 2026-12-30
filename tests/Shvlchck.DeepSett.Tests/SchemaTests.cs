// 261228_code
// 261226_documentation
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Tests.Shared;

namespace Shvlchck.DeepSett.Tests;

public sealed class SchemaTests
{
    /// <summary>When a record of a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (AreaFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/area.schema.json"),
            (AreasFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/areas.schema.json"),
            (BadgerRules.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/badger.schema.json"),
            (CameraFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/camera.schema.json"),
            (EffectsFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/effects.schema.json"),
            (EnemiesFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/enemies.schema.json"),
            (FightFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/fight.schema.json"),
            (FindingRules.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/finding.schema.json"),
            (GroundsFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/grounds.schema.json"),
            (HeroFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/hero.schema.json"),
            (InventoryFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/inventory.schema.json"),
            (ItemsFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/items.schema.json"),
            (LookFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/look.schema.json"),
            (MenusFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/menus.schema.json"),
            (MusicFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/music.schema.json"),
            (QuestsFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/quests.schema.json"),
            (SoundsFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/sounds.schema.json"),
            (TalkFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/talk.schema.json"),
            (ThingsFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/things.schema.json"),
            (TravelFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/travel.schema.json"),
            (WalkFile.Format.CreateSchema(), "games/prototypes/DeepSett/src/schemas/walk.schema.json"));
    }
}
