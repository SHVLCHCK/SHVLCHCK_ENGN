// 261230_code
// 261230_documentation
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Music;
using Shvlchck.Music.Files;
using Shvlchck.Music.Settings;

namespace Shvlchck.Composing.Files;

/// <summary>Turns a project from an older version of the Soundtrack Editor into one of the current version.</summary>
/// <remarks>
/// It only does what cannot be seen from the file alone. Sections, parts, sounds and mixer settings that did not exist yet are put in
/// by <see cref="SongFileCompleter"/>, whatever the version is.
/// </remarks>
internal static class OlderProject
{
    /// <summary>The oldest projects are zip files with this file inside.</summary>
    private const string ZipEntryName = "project.json";

    /// <summary>The first version had only this style, and no mixer.</summary>
    private const string FirstStyle = "Chiptune";

    public static bool IsZip(byte[] contents)
    {
        return contents.AsSpan().StartsWith("PK"u8);
    }

    /// <exception cref="ShvlchckException">Thrown when the zip file is damaged or has no project.</exception>
    public static byte[] Unzip(byte[] contents, string displayName)
    {
        try
        {
            using ZipArchive zip = new(new MemoryStream(contents), ZipArchiveMode.Read);

            if (zip.GetEntry(ZipEntryName) is ZipArchiveEntry entry && entry.Length <= DataFileChecker.LargestFile)
            {
                using Stream stream = entry.Open();
                using MemoryStream json = new();
                stream.CopyTo(json);
                return json.ToArray();
            }
        }
        catch (InvalidDataException)
        {
            // The message below fits to a damaged file too.
        }

        throw new ShvlchckException(
            MusicErrorCodes.NotASong, $"'{displayName}' is a zip file without a project of the Soundtrack Editor. Use a file that it saved.");
    }

    /// <param name="file">The whole file. It is changed.</param>
    /// <param name="version">The version that it says it has.</param>
    /// <returns>The text of a file of the current version.</returns>
    public static byte[] Upgrade(JsonObject file, int version)
    {
        if (file["project"] is JsonObject project)
        {
            if (version == 1)
            {
                project["style"] = FirstStyle;
                project["mix"] = JsonSerializer.SerializeToNode(BuiltInStyle.Find(FirstStyle)!.Mix, SongFileJson.Default.SongFileMixer);
            }

            AddStingerVersions(project["stingerDefinitions"] as JsonObject);
        }

        file[SongFile.Format.Origin.VersionProperty] = SongFile.Version;
        return Encoding.UTF8.GetBytes(file.ToJsonString());
    }

    /// <summary>
    /// Files did not have the other versions of the stingers before the current version. A stinger with the built-in tune gets the
    /// built-in versions. One with a tune of its own gets none, so that it is played as before.
    /// </summary>
    private static void AddStingerVersions(JsonObject? stingers)
    {
        foreach ((string name, JsonNode? value) in stingers ?? [])
        {
            if (value is JsonObject stinger && stinger["alternates"] is null)
            {
                stinger["alternates"] = HasBuiltInTune(name, stinger)
                    ? JsonSerializer.SerializeToNode(BuiltInStingers.ByName[name], SongFileJson.Default.SongFileStinger)!["alternates"]!.DeepClone()
                    : new JsonArray();
            }
        }
    }

    private static bool HasBuiltInTune(string name, JsonObject stinger)
    {
        try
        {
            StingerVersion version = stinger.Deserialize(SongFileJson.Default.StingerVersion)!;
            return version.Notes is not null && version.Drums is not null && BuiltInStingers.IsBuiltIn(name, version);
        }
        catch (JsonException)
        {
            // The whole file is checked later, and that explains the mistake.
            return false;
        }
    }
}
