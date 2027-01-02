// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Cli.Tests;
using Shvlchck.Composing.Files;
using Shvlchck.Core;
using Shvlchck.Music;
using Shvlchck.Music.Settings;
using Xunit;

namespace Shvlchck.Composing.Tests;

public sealed class ProjectFileTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    /// <summary>In this project of the old editor, every value differs from what a new song has.</summary>
    [Fact]
    public void AProjectOfTheOldEditorIsSavedAgainWithoutADifference()
    {
        byte[] file = EditorReferences.Read("everything.json");

        SoundtrackProject project = ProjectReader.Read(file, "everything.json");

        Assert.Equal(Encoding.UTF8.GetString(file).ReplaceLineEndings("\n"), EditorReferences.Save(project));
        Assert.Equal("Burg & Höhle", project.Details.Name);
        Assert.Equal(@"D:\Sounds\My band's ""best"".sf2", project.SoundFont);
        Assert.True(project.Locks.HasPart(SongLayer.Bass) && project.Locks.HasBar(SongSection.B, 3));
        Assert.NotNull(project.SavedArrangement);
    }

    [Theory]
    [InlineData("version1.zip")]
    [InlineData("version3.json")]
    [InlineData("version4.json")]
    [InlineData("version5-short.json")]
    public void AnOlderOrShorterProjectBecomesTheSameAsInTheOldEditor(string name)
    {
        string expected = EditorReferences.ReadLines("older.txt").Single(values => values[0] == name)[1];

        Assert.Equal(expected, EditorReferences.GetChecksum(ProjectReader.Read(EditorReferences.Read(name), name)));
    }

    /// <summary>A song that somebody finished must not change when the code that arranges songs does.</summary>
    [Fact]
    public void ASavedArrangementIsUsedUntilTheSongChanges()
    {
        SoundtrackProject project = SoundtrackProject.Compose(1, "Adventure", "Chiptune").ToggleRemix(Remix.Slower);
        SavedArrangement saved = project.CreateSavedArrangement()! with { TempoScale = 0.5 };
        SoundtrackProject opened = ProjectReader.Read(ProjectWriter.Write(project with { SavedArrangement = saved }), "song");

        Assert.Equal(0.5, opened.Arrange().TempoScale);
        Assert.Equal(opened.Song.BeatsPerMinute * 0.5, opened.PlayedBeatsPerMinute);
        Assert.NotEqual(0.5, opened.ToggleRemix(Remix.Swing).Arrange().TempoScale);
        Assert.Equal(0.5, opened.ToggleRemix(Remix.Swing).ToggleRemix(Remix.Swing).Arrange().TempoScale);
    }

    [Theory]
    [InlineData("{}", "SHV7004", "is not a project of the Soundtrack Editor")]
    [InlineData("[]", "SHV7004", "is not a project of the Soundtrack Editor")]
    [InlineData("PK and then nothing", "SHV7004", "is a zip file without a project")]
    [InlineData("{ \"schemaVersion\": 6 }", "SHV7006", "'my.file' cannot be opened.")]
    [InlineData("{ \"schemaVersion\": 5 }", "SHV7001", "my.file, line 1: 'project' is missing.")]
    [InlineData("{\n \"schemaVersion\": ", "SHV7001", "my.file, line 2")]
    [InlineData("{ \"schemaVersion\": 3, \"project\": {} }", "SHV7001", "'project.song' is missing.")]
    public void AFileThatIsNoProjectIsExplained(string contents, string code, string message)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => ProjectReader.Read(Encoding.UTF8.GetBytes(contents), "my.file"));

        Assert.Equal(code, error.Code);
        Assert.Contains(message, error.Message);
    }

    /// <summary>The file is changed before it is read, so its lines are other ones.</summary>
    [Fact]
    public void AMistakeInAnOlderFileIsExplainedWithoutALine()
    {
        string file = Encoding.UTF8.GetString(EditorReferences.Read("version3.json")).Replace("\"tempo\":155", "\"tempo\":0");

        ShvlchckException error = Assert.Throws<ShvlchckException>(() => ProjectReader.Read(Encoding.UTF8.GetBytes(file), "old.file"));

        Assert.Contains("tempo", error.Message);
        Assert.DoesNotContain("line", error.Message);
    }

    /// <summary>In a current file such a value is a typing mistake. The older test file has one too, and is opened.</summary>
    [Fact]
    public void AnUnknownValueInACurrentFileIsExplained()
    {
        string file = Encoding.UTF8.GetString(EditorReferences.Read("version5-short.json")).Replace("\"octave\":", "\"octaev\":");

        ShvlchckException error = Assert.Throws<ShvlchckException>(() => ProjectReader.Read(Encoding.UTF8.GetBytes(file), "song"));

        Assert.Contains("octaev", error.Message);
    }

    [Fact]
    public void AProjectIsSavedInANewFolderAndOpenedAgain()
    {
        SoundtrackProject project = SoundtrackProject.Compose(5, "Horror", "Realistic");
        string path = folder.PathTo("new", "song" + ProjectFiles.Extension);

        ProjectFiles.Save(path, project);

        Assert.Equal(EditorReferences.Save(project), EditorReferences.Save(ProjectFiles.Open(path)));
        Assert.Equal((byte)'{', File.ReadAllBytes(path)[0]);
        Assert.Single(Directory.GetFiles(folder.PathTo("new")));
    }

    [Fact]
    public void AFileIsOnlyReplacedWhenThatIsAllowed()
    {
        SoundtrackProject project = SoundtrackProject.Compose(5, "Horror", "Realistic");
        string path = folder.PathTo("song.song");
        File.WriteAllText(path, "old");

        Assert.ThrowsAny<IOException>(() => ProjectFiles.Save(path, project, canReplace: false));
        Assert.Equal("old", File.ReadAllText(path));

        ProjectFiles.Save(path, project);
        Assert.Equal(ProjectWriter.Write(project), File.ReadAllBytes(path));
        Assert.Single(Directory.GetFiles(folder.FullPath));
    }
}
