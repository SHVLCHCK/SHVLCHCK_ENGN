// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Music.Following;

/// <summary>Finds mistakes in <c>music.json</c> that no schema can find.</summary>
internal static class GameMusicCheck
{
    /// <summary>Finds what is wrong with the file itself, before a song is read.</summary>
    /// <param name="file">What was read.</param>
    /// <param name="contents">The bytes of the file, to find places in it.</param>
    /// <param name="names">The names that the game uses.</param>
    /// <returns>The mistakes with their places in the file.</returns>
    public static IReadOnlyList<string> FindMistakes(GameMusicFile file, byte[] contents, GameMusicNames names)
    {
        string[] unusable = [.. (file.Places?.Keys ?? []).Where(name => name.AsSpan().ContainsAny(".[]")).Select(name =>
            $"{JsonPlaceFinder.FindName(contents, "places", name)}: The name '{name}' cannot be used. Leave out dots and brackets.")];

        // Such a name cannot be a part of a path, so the place of any other mistake could not be found.
        return unusable.Length > 0
            ? unusable
            : Write(contents, FindMistakesInNames(file).Concat(FindMistakesInPlaces(file)).Concat(FindMissingNames(file, names)));
    }

    /// <summary>Finds states that a song does not have. Every state that can be heard with a song has to be in it.</summary>
    /// <param name="file">What was read.</param>
    /// <param name="contents">The bytes of the file, to find places in it.</param>
    /// <param name="songs">All songs by their files.</param>
    /// <returns>The mistakes with their places in the file.</returns>
    public static IReadOnlyList<string> FindMissingStates(GameMusicFile file, byte[] contents, IReadOnlyDictionary<string, Song> songs)
    {
        List<(string, string)> mistakes = [];

        if (file.Song is string usual)
        {
            AddMissingStates(file, null, songs[usual], mistakes);
        }

        foreach (string place in file.Places?.Keys ?? [])
        {
            AddMissingStates(file, place, songs[file.Places![place].Song ?? file.Song!], mistakes);
        }

        return [.. Write(contents, mistakes).Distinct()];
    }

    private static IReadOnlyList<string> Write(byte[] contents, IEnumerable<(string Path, string Message)> mistakes)
    {
        return [.. mistakes.Select(mistake => $"{JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}")];
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesInNames(GameMusicFile file)
    {
        if (file.Moods.Count == 0)
        {
            yield return ("moods", "There is no mood. Add one, such as { \"name\": \"calm\", \"state\": \"exploration\" }.");
        }

        for (int index = 0; index < file.Moods.Count; index++)
        {
            if (file.Moods.Take(index).Any(mood => mood.Name == file.Moods[index].Name))
            {
                yield return ($"moods[{index}].name", $"The mood '{file.Moods[index].Name}' is there twice. Give one of them another name.");
            }
        }

        for (int index = 0; index < file.Tunes?.Count; index++)
        {
            if (file.Tunes.Take(index).Any(tune => tune.Name == file.Tunes[index].Name))
            {
                yield return ($"tunes[{index}].name", $"The tune '{file.Tunes[index].Name}' is there twice. Give one of them another name.");
            }
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesInPlaces(GameMusicFile file)
    {
        if (file.Song is null && file.Places is null)
        {
            yield return ("volume", "There is no song. Add 'song', with the name of a file such as songs/forest.song.");
        }

        foreach ((string name, MusicPlaceEntry place) in file.Places ?? new Dictionary<string, MusicPlaceEntry>())
        {
            if (place.Song is null && file.Song is null)
            {
                yield return ($"places.{name}", $"The place '{name}' has no song. Give it a 'song', or add a 'song' for all places.");
            }

            if (place.State is not null && place.States is not null)
            {
                yield return ($"places.{name}.states", "With 'state', one state is heard for all moods. Remove 'state' or 'states'.");
            }

            foreach (string mood in place.States?.Keys ?? [])
            {
                if (file.Moods.All(entry => entry.Name != mood))
                {
                    yield return ($"places.{name}.states", $"There is no mood '{mood}'. {Advise(mood, file.Moods.Select(entry => entry.Name))}");
                }
            }
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMissingNames(GameMusicFile file, GameMusicNames names)
    {
        return FindMissing("mood", "moods", names.Moods, file.Moods.Select(mood => mood.Name), file.Moods.SkipLast(1).Select(mood => mood.Name))
            .Concat(FindMissing("place", "places", names.Places, file.Places?.Keys ?? [], file.Places?.Keys ?? []))
            .Concat(FindMissing("tune", "tunes", names.Tunes, file.Tunes?.Select(tune => tune.Name) ?? [], file.Tunes?.Select(tune => tune.Name) ?? []))
            .Select(mistake => (HasGroup(file, mistake.Group) ? mistake.Group : "volume", mistake.Message));
    }

    /// <param name="kind">What the names are for, such as mood.</param>
    /// <param name="group">Where they are in the file.</param>
    /// <param name="used">The names in the code of the game. Without any, nothing is checked.</param>
    /// <param name="given">The names in the file.</param>
    /// <param name="needed">Those of them that do nothing when the game never uses them.</param>
    private static IEnumerable<(string Group, string Message)> FindMissing(
        string kind, string group, IReadOnlyCollection<string> used, IEnumerable<string> given, IEnumerable<string> needed)
    {
        if (used.Count == 0)
        {
            return [];
        }

        return used.Except(given).Select(name => (group, $"The game uses the {kind} '{name}', which is not in '{group}'. Add it. {Advise(name, given)}"))
            .Concat(needed.Except(used).Select(name => (group, $"The game has no {kind} '{name}'. Remove it, or correct its name. The game uses {string.Join(", ", used.Select(known => $"'{known}'"))}.")));
    }

    private static bool HasGroup(GameMusicFile file, string group)
    {
        return group switch
        {
            "places" => file.Places is not null,
            "tunes" => file.Tunes is not null,
            _ => true,
        };
    }

    private static void AddMissingStates(GameMusicFile file, string? place, Song song, List<(string Path, string Message)> mistakes)
    {
        MusicPlaceEntry? entry = place is null ? null : file.Places![place];

        for (int mood = 0; mood < file.Moods.Count; mood++)
        {
            string state = file.GetState(entry, mood);

            if (!song.StateNames.Contains(state))
            {
                string name = file.Moods[mood].Name;
                string path = entry?.State is not null ? $"places.{place}.state"
                    : entry?.States?.ContainsKey(name) == true ? $"places.{place}.states.{name}"
                    : $"moods[{mood}].state";
                mistakes.Add((path, $"The song {song.Name} has no state '{state}'. {Advise(state, song.StateNames)}"));
            }
        }
    }

    /// <summary>Says which name was meant, or which ones there are.</summary>
    internal static string Advise(string name, IEnumerable<string> names)
    {
        string list = string.Join(", ", names.Select(known => $"'{known}'"));
        string known = list.Length == 0 ? "There is none yet." : $"There are {list}.";
        return CloseName.Find(name, names) is string close ? $"Did you mean '{close}'? {known}" : known;
    }
}
