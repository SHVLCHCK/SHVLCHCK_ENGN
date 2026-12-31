// 261231_code
// 261231_documentation
using Shvlchck.Games.Spaces.Fights.FromAbove;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Games.Spaces.Moving.BetweenAreas;
using Shvlchck.Games.Spaces.Moving.FromAbove;
using Shvlchck.Games.Spaces.Moving.RunAndJump;
using Shvlchck.Games.Spaces.QuestsAndThings.QuestsKeysAndChests;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Spaces.Tests;

public sealed class SchemaTests
{
    /// <summary>When a record for a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        const string Folder = "games/Spaces/src/schemas";
        SavedSchema.AssertAreCurrent(
            (MenusFile.Format.CreateSchema(), $"{Folder}/menus.schema.json"),
            (MapLook.Format.CreateSchema(), $"{Folder}/map.schema.json"),
            (BlocksLook.Format.CreateSchema(), $"{Folder}/blocks.schema.json"),
            (FromAboveFile.Format.CreateSchema(), $"{Folder}/from-above.schema.json"),
            (RunAndJumpFile.Format.CreateSchema(), $"{Folder}/run-and-jump.schema.json"),
            (BetweenAreasFile.Format.CreateSchema(), $"{Folder}/between-areas.schema.json"),
            (AreaFile.Format.CreateSchema(), $"{Folder}/area.schema.json"),
            (FightFromAboveFile.Format.CreateSchema(), $"{Folder}/fight-from-above.schema.json"),
            (QuestFile.Format.CreateSchema(), $"{Folder}/quest-map.schema.json"));
    }
}
