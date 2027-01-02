// 261230_code
// 261230_documentation
using System.Globalization;
using Shvlchck.Composing.Writing;
using Shvlchck.Core;
using Shvlchck.Music;
using Xunit;

namespace Shvlchck.Composing.Tests;

/// <summary>New songs are saved exactly as the old editor saves them, so they also have the same notes, sounds and mixer.</summary>
public sealed class CompositionTests
{
    public static TheoryData<string> Genres => [.. Genre.All.Select(genre => genre.Name)];

    [Theory]
    [MemberData(nameof(Genres))]
    public void SongsAreTheSameAsInTheOldEditor(string genre)
    {
        string[][] songs = [.. EditorReferences.ReadLines("songs.txt").Where(values => values[1] == genre)];

        Assert.Equal(43, songs.Length);
        Assert.All(songs, values =>
        {
            SoundtrackProject project = SoundtrackProject.Compose(ulong.Parse(values[0], CultureInfo.InvariantCulture), genre, values[2]);
            Assert.Equal(values[3], EditorReferences.GetChecksum(project));
        });
    }

    [Fact]
    public void TemplatesAreTheSameAsInTheOldEditor()
    {
        string[][] templates = [.. EditorReferences.ReadLines("templates.txt")];

        Assert.Equal(templates.Select(values => values[0]), SongTemplate.All.Select(template => template.Name));
        Assert.All(templates, values =>
            Assert.Equal(values[1], EditorReferences.GetChecksum(SoundtrackProject.Compose(SongTemplate.Find(values[0])))));
    }

    [Fact]
    public void TheSameSeedComposesTheSameSong()
    {
        SoundtrackProject song = SoundtrackProject.Compose(7, "Rock", "Handheld");

        Assert.Equal(EditorReferences.Save(song), EditorReferences.Save(SoundtrackProject.Compose(7, "Rock", "Handheld")));
        Assert.NotEqual(EditorReferences.Save(song), EditorReferences.Save(SoundtrackProject.Compose(8, "Rock", "Handheld")));
    }

    [Fact]
    public void AnUnknownNameIsExplainedWithTheNamesThatExist()
    {
        ShvlchckException genre = Assert.Throws<ShvlchckException>(() => SoundtrackProject.Compose(1, "Adventur", "Chiptune"));
        ShvlchckException style = Assert.Throws<ShvlchckException>(() => SoundtrackProject.Compose(1, "Adventure", "Loud"));
        ShvlchckException template = Assert.Throws<ShvlchckException>(() => SongTemplate.Find("boss fight"));

        Assert.StartsWith("SHV7101: There is no genre named 'Adventur'. Did you mean 'Adventure'?", genre.Message);
        Assert.Contains("There is no style named 'Loud'. It must be one of these: ", style.Message);
        Assert.Contains("'Soft pads'", style.Message);
        Assert.Contains("Did you mean 'Boss fight'?", template.Message);
    }

    /// <summary>Games refuse a song with a mistake, so none of the genres may ever compose one.</summary>
    [Theory]
    [MemberData(nameof(Genres))]
    public void GamesCanPlayWhatWasComposed(string genre)
    {
        SoundtrackProject project = SoundtrackProject.Compose(12, genre, "Electronic");

        Assert.True(Song.Read(Files.ProjectWriter.Write(project), "new", "new").CreateRenderer().LoopLength > 0);
    }
}
