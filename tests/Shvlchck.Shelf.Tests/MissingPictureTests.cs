// 270101_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Editors.Shelf;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

public sealed class MissingPictureTests
{
    [Fact]
    public void ACartridgeWithoutAPictureIsStillThereAndCanBeChosen()
    {
        using TemporaryFolder folder = new();
        string source = Path.Combine(SavedSchema.FindRepository(), "editors/Shelf/src/data");

        foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string copy = folder.PathTo("data", Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }

        // The real manual names pictures that are not here.
        Directory.CreateDirectory(folder.PathTo("docs", "man"));
        File.WriteAllText(folder.PathTo("docs", "man", "README.md"), "# Shelf\n\n## Make a new game\n");

        string cartridges = folder.PathTo("data", CartridgeFile.FileName);
        File.WriteAllText(cartridges, File.ReadAllText(cartridges).Replace("Starter-Cartridge.png", "No-Such-Picture.png"));
        using GameData data = GameData.OpenFolder(folder.PathTo("data"));
        FakePrograms programs = new();
        ShelfServices services = new(programs, _ => true, SavedSchema.FindRepository(), folder.FullPath);
        using HeadlessGame<ShelfProgram> shelf = HeadlessGame.Start(start => new ShelfProgram(start, services), data: data);
        shelf.Play("wait 1 step");

        Assert.Null(shelf.Game.Cartridges.Cartridges[2].Picture);
        Assert.True(shelf.Game.Screen.GiveKeyboardTo("Starter"));
        shelf.Play("press key enter\nwait 1 step");
        Assert.Equal(ShelfPage.NewGame, shelf.Game.Page);
    }
}
