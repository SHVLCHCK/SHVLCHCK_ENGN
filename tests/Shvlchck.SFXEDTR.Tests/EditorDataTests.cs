// 261229_code
// 261228_documentation
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

public sealed class EditorDataTests
{
    /// <summary>When the record in EditorFile.cs changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (BackdropsFile.Format.CreateSchema(), "editors/SFXEDTR/src/schemas/backdrops.schema.json"),
            (WeaponPlacesFile.Format.CreateSchema(), "editors/SFXEDTR/src/schemas/weapon-places.schema.json"),
            (EditorFile.Format.CreateSchema(), "editors/SFXEDTR/src/schemas/editor.schema.json"),
            (EffectSceneFile.Format.CreateSchema(), "editors/SFXEDTR/src/schemas/effect-scene.schema.json"),
            (TourFile.Format.CreateSchema(), "editors/SFXEDTR/src/schemas/tour.schema.json"));
    }
}
