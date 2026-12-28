// 261228_code
// 261228_documentation
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

public sealed class EditorDataTests
{
    /// <summary>When the record in EditorFile.cs changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((EditorFile.Format.CreateSchema(), "editors/SFXEDTR/src/schemas/editor.schema.json"));
    }
}
