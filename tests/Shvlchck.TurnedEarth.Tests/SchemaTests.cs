// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Balance.Files;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TurnedEarth.Tests;

public sealed class SchemaTests
{
    /// <summary>When a record of a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (BadgerFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/badger.schema.json"),
            (BattleFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/battle.schema.json"),
            (BattlesFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/battles.schema.json"),
            (CameraFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/camera.schema.json"),
            (EffectsFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/effects.schema.json"),
            (FairnessFile.Format.CreateSchema(), "games/TurnedEarth/balance/schemas/fairness.schema.json"),
            (GroundFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/ground.schema.json"),
            (GroundPicturesFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/grounds.schema.json"),
            (HudFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/hud.schema.json"),
            (LightingFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/lighting.schema.json"),
            (LookFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/look.schema.json"),
            (MenusFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/menus.schema.json"),
            (MusicFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/music.schema.json"),
            (PiecesFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/pieces.schema.json"),
            (PlanningFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/planning.schema.json"),
            (PointingFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/pointing.schema.json"),
            (SoundsFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/sounds.schema.json"),
            (StoryFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/story.schema.json"),
            (ThingPicturesFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/things.schema.json"),
            (WatchingFile.Format.CreateSchema(), "games/TurnedEarth/src/schemas/watching.schema.json"));
    }
}
