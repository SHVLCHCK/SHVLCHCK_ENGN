// 261226_code
// 261226_documentation
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Talking;
using Shvlchck.Tests.Shared;

namespace Shvlchck.DeepSett.Tests;

public sealed class SchemaTests
{
    /// <summary>When a record of a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (AreaFile.Format.CreateSchema(), "games/DeepSett/src/schemas/area.schema.json"),
            (AreasFile.Format.CreateSchema(), "games/DeepSett/src/schemas/areas.schema.json"),
            (BadgerRules.Format.CreateSchema(), "games/DeepSett/src/schemas/badger.schema.json"),
            (CameraFile.Format.CreateSchema(), "games/DeepSett/src/schemas/camera.schema.json"),
            (ConversationFile.Format.CreateSchema(), "games/DeepSett/src/schemas/conversation.schema.json"),
            (EffectsFile.Format.CreateSchema(), "games/DeepSett/src/schemas/effects.schema.json"),
            (EnemiesFile.Format.CreateSchema(), "games/DeepSett/src/schemas/enemies.schema.json"),
            (FightFile.Format.CreateSchema(), "games/DeepSett/src/schemas/fight.schema.json"),
            (FindingRules.Format.CreateSchema(), "games/DeepSett/src/schemas/finding.schema.json"),
            (GroundsFile.Format.CreateSchema(), "games/DeepSett/src/schemas/grounds.schema.json"),
            (HeroFile.Format.CreateSchema(), "games/DeepSett/src/schemas/hero.schema.json"),
            (InventoryFile.Format.CreateSchema(), "games/DeepSett/src/schemas/inventory.schema.json"),
            (ItemsFile.Format.CreateSchema(), "games/DeepSett/src/schemas/items.schema.json"),
            (LookFile.Format.CreateSchema(), "games/DeepSett/src/schemas/look.schema.json"),
            (MenusFile.Format.CreateSchema(), "games/DeepSett/src/schemas/menus.schema.json"),
            (MusicFile.Format.CreateSchema(), "games/DeepSett/src/schemas/music.schema.json"),
            (QuestsFile.Format.CreateSchema(), "games/DeepSett/src/schemas/quests.schema.json"),
            (SoundsFile.Format.CreateSchema(), "games/DeepSett/src/schemas/sounds.schema.json"),
            (TalkFile.Format.CreateSchema(), "games/DeepSett/src/schemas/talk.schema.json"),
            (ThingsFile.Format.CreateSchema(), "games/DeepSett/src/schemas/things.schema.json"),
            (TravelFile.Format.CreateSchema(), "games/DeepSett/src/schemas/travel.schema.json"),
            (WalkFile.Format.CreateSchema(), "games/DeepSett/src/schemas/walk.schema.json"));
    }
}
