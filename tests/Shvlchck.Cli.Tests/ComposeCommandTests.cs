// 261230_code
// 261230_documentation
using Shvlchck.Cli.Songs;
using Shvlchck.Composing;
using Shvlchck.Composing.Files;
using Shvlchck.Music;

namespace Shvlchck.Cli.Tests;

public sealed class ComposeCommandTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ASongIsComposedAndGamesCanPlayIt()
    {
        string path = folder.PathTo("music", "cave.song");

        Assert.Equal(ExitCode.Success, Run(path, "--seed", "42", "--style", "Soft pads", "--genre", "Horror"));

        Assert.Equal(ProjectWriter.Write(SoundtrackProject.Compose(42, "Horror", "Soft pads")), File.ReadAllBytes(path));
        Assert.NotNull(Song.Read(File.ReadAllBytes(path), "cave", "cave"));
        Assert.Contains($"Saved {path}", output.ToString());
        Assert.Contains("the genre Horror, the style Soft pads, the seed 42, the key ", output.ToString());
        Assert.Empty(errors.ToString());
    }

    [Fact]
    public void WithoutOptionsItIsTheSongThatTheEditorStartsWith()
    {
        string path = folder.PathTo("song" + ProjectFiles.Extension);

        Assert.Equal(ExitCode.Success, Run(path));

        Assert.Equal(ProjectWriter.Write(SoundtrackProject.Compose(1, "Adventure", "Chiptune")), File.ReadAllBytes(path));
    }

    [Fact]
    public void ATemplateIsComposed()
    {
        string path = folder.PathTo("boss.song");

        Assert.Equal(ExitCode.Success, Run(path, "--template", "Boss fight"));

        Assert.Equal(ProjectWriter.Write(SoundtrackProject.Compose(SongTemplate.Find("Boss fight"))), File.ReadAllBytes(path));
    }

    [Fact]
    public void AFileIsOnlyReplacedWhenAsked()
    {
        string path = folder.PathTo("mine.song");
        File.WriteAllText(path, "hours of work");

        Assert.Equal(ExitCode.Failed, Run(path));
        Assert.Equal("hours of work", File.ReadAllText(path));
        Assert.Contains("add --replace to replace it", errors.ToString());

        Assert.Equal(ExitCode.Success, Run(path, "--replace"));
        Assert.StartsWith("{", File.ReadAllText(path));
    }

    [Theory]
    [InlineData("Its name must end in .song", "song.wav")]
    [InlineData("--seed is '-1'. It must be a whole number from 0", "a.song", "--seed", "-1")]
    [InlineData("--seed is '18446744073709551616'", "a.song", "--seed", "18446744073709551616")]
    [InlineData("--genre needs a value after it", "a.song", "--genre")]
    [InlineData("--genre is there twice", "a.song", "--genre", "Rock", "--genre", "Rock")]
    [InlineData("'pads' is not an option", "a.song", "--style", "Soft", "pads")]
    [InlineData("A template already has a seed", "a.song", "--template", "Boss fight", "--seed", "3")]
    [InlineData("There is no genre named 'Rok'. Did you mean 'Rock'?", "a.song", "--genre", "Rok")]
    public void AMistakeIsExplainedAndNothingIsSaved(string message, string name, params string[] options)
    {
        Assert.Equal(ExitCode.Failed, Run(folder.PathTo(name), options));

        Assert.StartsWith("No song was saved. ", errors.ToString());
        Assert.Contains(message, errors.ToString());
        Assert.Empty(Directory.GetFiles(folder.FullPath));
    }

    private int Run(string path, params string[] options)
    {
        return new ComposeCommand(output, errors).Run(path, options);
    }
}
