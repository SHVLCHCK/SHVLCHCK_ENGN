// 261230_code
// 261230_documentation
using System.Globalization;
using Shvlchck.Composing.Files;
using Shvlchck.Music;
using Shvlchck.Music.Notes;
using Shvlchck.Music.Settings;
using Xunit;

namespace Shvlchck.Composing.Tests;

public sealed class ProjectChangeTests
{
    private readonly SoundtrackProject project = SoundtrackProject.Compose(1, "Adventure", "Chiptune");

    /// <summary>The list has the buttons that were pressed in the old editor, and a checksum of what it would have saved after each.</summary>
    [Fact]
    public void EveryChangeDoesTheSameAsInTheOldEditor()
    {
        SoundtrackProject changed = project;
        int lineNumber = 0;

        foreach (string[] line in EditorReferences.ReadLines("changes.txt"))
        {
            lineNumber++;
            changed = Change(changed, line[0], line[1]);
            Assert.True(line[2] == EditorReferences.GetChecksum(changed), $"Line {lineNumber} of changes.txt, {line[0]} {line[1]}, differs.");
        }

        Assert.Equal(300, lineNumber);
    }

    [Fact]
    public void AVariationKeepsTheLockedPartsAndBars()
    {
        SoundtrackProject locked = project with { Locks = new SongLocks().Toggle(SongLayer.Melody).Toggle(SongSection.A, 2) };

        SoundtrackProject varied = locked.Vary(99);

        Section before = project.Song.Score.A;
        Section after = varied.Song.Score.A;
        Assert.Equal(GetNotes(before, SongLayer.Melody), GetNotes(after, SongLayer.Melody));
        Assert.All(Enum.GetValues<SongLayer>(), part => Assert.Equal(
            GetNotes(before, part).Where(note => note.Start / MusicTime.TicksPerBar == 2),
            GetNotes(after, part).Where(note => note.Start / MusicTime.TicksPerBar == 2)));
        Assert.NotEqual(GetNotes(before, SongLayer.Bass), GetNotes(after, SongLayer.Bass));
        Assert.Equal(before.Chords, after.Chords);
    }

    [Fact]
    public void ALockIsTurnedOffAgainAndOnlyTheFirstTenBarsHaveOne()
    {
        SongLocks locks = new SongLocks().Toggle(SongLayer.Pad).Toggle(SongSection.Outro, 9);

        Assert.True(locks.HasPart(SongLayer.Pad) && locks.HasBar(SongSection.Outro, 9));
        Assert.False(locks.HasPart(SongLayer.Bass) || locks.HasBar(SongSection.Outro, 8) || locks.HasBar(SongSection.Break, 9));
        Assert.Equal(default, locks.Toggle(SongLayer.Pad).Toggle(SongSection.Outro, 9));
        Assert.Equal(locks, locks.Toggle(SongSection.A, 10).Toggle(SongSection.A, -1));
        Assert.False(locks.HasBar(SongSection.Break, 19));
    }

    [Theory]
    [InlineData("Simple", "Complex")]
    [InlineData("Slower", "Faster")]
    [InlineData("Sadder", "Happier")]
    public void ARemixTurnsItsOppositeOff(string firstName, string secondName)
    {
        (Remix first, Remix second) = (Enum.Parse<Remix>(firstName), Enum.Parse<Remix>(secondName));
        SoundtrackProject changed = project.ToggleRemix(Remix.Swing).ToggleRemix(first);

        Assert.Equal(Remix.Swing | second, changed.ToggleRemix(second).Song.Remix);
        Assert.Equal(Remix.Swing | first, changed.ToggleRemix(second).ToggleRemix(first).Song.Remix);
        Assert.Equal(Remix.Swing, changed.ToggleRemix(first).Song.Remix);
    }

    [Fact]
    public void ANoteIsAddedInTheKeyAndRemovedAgain()
    {
        const int Tick = (3 * MusicTime.TicksPerStep) + 5;
        SoundtrackProject empty = ClearMelody(project);

        SoundtrackProject added = empty.ToggleNote(SongSection.A, SongLayer.Melody, Tick, 61);

        Note note = Assert.Single(GetNotes(added.Song.Score.A, SongLayer.Melody));
        Assert.Equal(3 * MusicTime.TicksPerStep, note.Start);
        Assert.InRange(note.Pitch, 59, 61);
        Assert.Empty(GetNotes(added.ToggleNote(SongSection.A, SongLayer.Melody, Tick, note.Pitch).Song.Score.A, SongLayer.Melody));
    }

    [Fact]
    public void NotesOutsideTheSectionOrOfARemixAreNotChanged()
    {
        int end = project.Song.Score.A.LengthInTicks;
        SoundtrackProject remixed = project.ToggleRemix(Remix.Sadder);

        Assert.Same(project, project.ToggleNote(SongSection.A, SongLayer.Bass, end, 40));
        Assert.Same(project, project.ToggleNote(SongSection.A, SongLayer.Bass, -1, 40));
        Assert.Same(project, project.ToggleNote(SongSection.A, SongLayer.Bass, 0, 128));
        Assert.True(project.CanChangeNotes());
        Assert.False(remixed.CanChangeNotes());
        Assert.Same(remixed, remixed.ToggleNote(SongSection.A, SongLayer.Bass, 0, 40));
        Assert.True(remixed.KeepArrangement().CanChangeNotes());
    }

    /// <summary>The old editor saved such a song with pitches below 0, and could not open the file again.</summary>
    [Fact]
    public void AVeryLowSongCanStillBeOpenedAndPlayed()
    {
        SoundtrackProject low = project.ToggleNote(SongSection.A, SongLayer.Bass, 0, 2);

        for (int count = 0; count < 3; count++)
        {
            low = low.ToggleRemix(Remix.Sadder).KeepArrangement();
        }

        low = low.ToggleRemix(Remix.Sadder);
        byte[] file = ProjectWriter.Write(low);

        Assert.All(low.Arrange().Score.A.Tracks.SelectMany(track => track.Notes), note => Assert.InRange(note.Pitch, 0, 127));
        Assert.Equal(EditorReferences.Save(low), EditorReferences.Save(ProjectReader.Read(file, "low")));
        Assert.NotNull(Song.Read(file, "low", "low"));
    }

    private static SoundtrackProject Change(SoundtrackProject project, string kind, string text)
    {
        string[] values = text.Split(',');

        return kind switch
        {
            "Start" => SoundtrackProject.Compose(1, "Adventure", "Chiptune"),
            "Compose" => project.ComposeAgain(ParseSeed(text)),
            "Genre" => project.ChangeGenre(text),
            "Style" => project.ChangeStyle(text),
            "Template" => project.UseTemplate(SongTemplate.Find(text)),
            "Mood" => project with
            {
                Song = project.Song with { Mood = new Mood(ParseNumber(values[0]), ParseNumber(values[1]), ParseNumber(values[2])) },
            },
            "Remix" => project.ToggleRemix(Enum.Parse<Remix>(text)),
            "LockPart" => project with { Locks = project.Locks.Toggle(Enum.Parse<SongLayer>(text)) },
            "LockBar" => project with { Locks = project.Locks.Toggle(Enum.Parse<SongSection>(values[0]), ParseWhole(values[1])) },
            "Vary" => project.Vary(ParseSeed(text)),
            "Keep" => project.KeepArrangement(),
            "Note" => project.ToggleNote(
                Enum.Parse<SongSection>(values[0]), Enum.Parse<SongLayer>(values[1]), ParseWhole(values[2]), ParseWhole(values[3])),
            _ => throw new InvalidOperationException($"The tests do not know the change '{kind}'."),
        };
    }

    private static SoundtrackProject ClearMelody(SoundtrackProject project)
    {
        Section section = project.Song.Score.A;
        Section empty = section with
        {
            Tracks = [.. section.Tracks.Select(track => track.Role == SongLayer.Melody ? track with { Notes = [] } : track)],
        };
        return project with { Song = project.Song with { Score = project.Song.Score with { A = empty } } };
    }

    private static IReadOnlyList<Note> GetNotes(Section section, SongLayer part)
    {
        return section.Tracks.Single(track => track.Role == part).Notes;
    }

    private static ulong ParseSeed(string text)
    {
        return ulong.Parse(text, CultureInfo.InvariantCulture);
    }

    private static int ParseWhole(string text)
    {
        return int.Parse(text, CultureInfo.InvariantCulture);
    }

    private static float ParseNumber(string text)
    {
        return float.Parse(text, CultureInfo.InvariantCulture);
    }
}
