// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.PictureLibrary;
using Shvlchck.Tests.Shared;

namespace Shvlchck.IMGEDTR.Tests;

public sealed class EditorDataTests
{
    /// <summary>When the record in EditorFile.cs changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((EditorFile.Format.CreateSchema(), "editors/IMGEDTR/src/schemas/editor.schema.json"));
    }

    [Fact]
    public void EveryThemeHasAColorBehindItsPictures()
    {
        using GameData data = OpenData();
        EditorFile file = data.Read(EditorFile.FileName, EditorFile.Format);

        Assert.Equal(Enum.GetValues<PictureTheme>().Order(), file.Backgrounds.Select(background => background.Theme).Order());
    }

    [Fact]
    public void ThePersonForTheScaleIsNoReservedOne()
    {
        using GameData data = OpenData();
        ScalePerson person = data.Read(EditorFile.FileName, EditorFile.Format).Person;

        Assert.False(LibraryPictures.Load(data).FindByName(person.Picture)!.IsReserved);
    }

    internal static GameData OpenData()
    {
        return GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/IMGEDTR/src/data"));
    }
}
