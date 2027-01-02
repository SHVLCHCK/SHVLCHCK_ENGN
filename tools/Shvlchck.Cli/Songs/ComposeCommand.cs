// 261230_code
// 261230_documentation
using Shvlchck.Composing;
using Shvlchck.Composing.Files;
using Shvlchck.Core;
using Shvlchck.Music.Notes;

namespace Shvlchck.Cli.Songs;

/// <summary>Composes a song and saves it as a project of the Soundtrack Editor, which games can play.</summary>
internal sealed class ComposeCommand(TextWriter output, TextWriter errors)
{
    /// <summary>The ending that song files have in a game.</summary>
    private const string GameExtension = ".song";

    private static readonly string[] NoteNames = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];

    /// <param name="songPath">Where to save the song.</param>
    /// <param name="arguments">The options after it.</param>
    public int Run(string songPath, IReadOnlyList<string> arguments)
    {
        try
        {
            RequireSongExtension(songPath);
            string fullPath = Path.GetFullPath(songPath);
            ComposeOptions options = ComposeOptions.Parse(arguments);
            SoundtrackProject project = options.Compose();
            RequireNewFile(fullPath, options);
            ProjectFiles.Save(fullPath, project, options.CanReplace);

            Score score = project.Song.Score;
            output.WriteLine($"Saved {fullPath}");
            output.WriteLine(
                $"It has the genre {score.Genre}, the style {project.Style}, the seed {score.Seed}, the key {NoteNames[score.Tonic]} {score.Mode} "
                    + $"and {score.BeatsPerMinute} beats per minute.");
            return ExitCode.Success;
        }
        catch (Exception exception) when (exception
            is SongFileException or ShvlchckException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"No song was saved. {exception.Message}");
            return ExitCode.Failed;
        }
    }

    private static void RequireSongExtension(string path)
    {
        if (!path.EndsWith(GameExtension, StringComparison.Ordinal)
            && !path.EndsWith(ProjectFiles.Extension, StringComparison.OrdinalIgnoreCase))
        {
            throw new SongFileException(
                $"The file to save is '{path}'. Its name must end in {GameExtension} for a game, or in {ProjectFiles.Extension} for the "
                    + "Soundtrack Editor.");
        }
    }

    /// <summary>A song that someone worked on for hours must not be lost because of a name.</summary>
    private static void RequireNewFile(string path, ComposeOptions options)
    {
        if (!options.CanReplace && File.Exists(path))
        {
            throw new SongFileException($"'{path}' exists already. Choose another name, or add --replace to replace it, which cannot be undone.");
        }
    }
}
