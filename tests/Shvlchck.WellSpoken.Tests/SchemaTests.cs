// 261228_code
// 261228_documentation
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Tests.Shared;

namespace Shvlchck.WellSpoken.Tests;

public sealed class SchemaTests
{
    private const string Folder = "games/WellSpoken/src/schemas/";

    /// <summary>When a record in the folder Files changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (SceneFile.Format.CreateSchema(), Folder + "scene.schema.json"),
            (StoryFile.Format.CreateSchema(), Folder + "story.schema.json"),
            (CastFile.Format.CreateSchema(), Folder + "cast.schema.json"),
            (FigureFile.Format.CreateSchema(), Folder + "figure.schema.json"),
            (FacesFile.Format.CreateSchema(), Folder + "faces.schema.json"),
            (MovementFile.Format.CreateSchema(), Folder + "movement.schema.json"),
            (SceneryFile.Format.CreateSchema(), Folder + "scenery.schema.json"),
            (PlacesFile.Format.CreateSchema(), Folder + "places.schema.json"),
            (JarsFile.Format.CreateSchema(), Folder + "jars.schema.json"),
            (StageFile.Format.CreateSchema(), Folder + "stage.schema.json"),
            (SoundsFile.Format.CreateSchema(), Folder + "sounds.schema.json"),
            (ReadingFile.Format.CreateSchema(), Folder + "reading.schema.json"),
            (MenusFile.Format.CreateSchema(), Folder + "menus.schema.json"));
    }
}
