// 261228_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CallASpade.Tests;

public sealed class SchemaTests
{
    /// <summary>When a record of a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (DeckFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/deck.schema.json"),
            (DraggingFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/dragging.schema.json"),
            (GuestsFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/guests.schema.json"),
            (HudFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/hud.schema.json"),
            (LessonFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/lesson.schema.json"),
            (LinesFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/lines.schema.json"),
            (LookFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/look.schema.json"),
            (MenusFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/menus.schema.json"),
            (MotionFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/motion.schema.json"),
            (MusicFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/music.schema.json"),
            (PlanningFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/planning.schema.json"),
            (RoomFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/room.schema.json"),
            (SoundsFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/sounds.schema.json"),
            (StoryFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/story.schema.json"),
            (TableFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/table.schema.json"),
            (TreasuresFile.Format.CreateSchema(), "games/prototypes/CallASpade/src/schemas/treasures.schema.json"));
    }
}
