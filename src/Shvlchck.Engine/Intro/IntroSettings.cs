// 261230_code
// 261230_documentation
using System.Text.Json;
using Shvlchck.Core;

namespace Shvlchck.Engine.Intro;

/// <summary>What the player chose that counts for the intro too.</summary>
/// <remarks>
/// The settings belong to <c>Shvlchck.Menus</c>, which not every game uses and which reads them later. So this looks for the few names that
/// it needs, first in the player's own file and then in the one of the game for new players. It never complains about a file, because the
/// game does that itself a moment later.
/// </remarks>
/// <param name="MainVolume">The volume of everything together, from 0 to 100.</param>
/// <param name="MusicVolume">The volume of the music, from 0 to 100.</param>
/// <param name="IsFullScreen">Whether the game covers the whole screen.</param>
/// <param name="IsSilentInBackground">Whether nothing is heard while the player uses another program.</param>
internal sealed record IntroSettings(int MainVolume, int MusicVolume, bool IsFullScreen, bool IsSilentInBackground)
{
    /// <summary>The same name as in <c>Shvlchck.Menus</c>. A test compares them.</summary>
    internal const string FileName = "settings.json";

    private const int LoudestVolume = 100;

    /// <summary>Gets the main volume in the form that the mixer takes.</summary>
    public float MainLoudness => ToLoudness(MainVolume);

    /// <summary>Gets the volume of the music in the form that the mixer takes.</summary>
    public float MusicLoudness => ToLoudness(MusicVolume);

    /// <summary>Reads the settings of the player, and those for a new player where the player has none.</summary>
    public static IntroSettings Read(PlayerFiles files, GameData data)
    {
        using JsonDocument? ofPlayer = TryParse(files.TryReadBytes(FileName));
        using JsonDocument? ofGame = TryParse(data.FileNames.Contains(FileName) ? data.ReadBytes(FileName) : null);

        return new IntroSettings(
            FindVolume("mainVolume"), FindVolume("musicVolume"), FindSwitch("isFullScreen"), FindSwitch("isSilentInBackground"));

        int FindVolume(string name)
        {
            return FindVolumeIn(ofPlayer, name) ?? FindVolumeIn(ofGame, name) ?? LoudestVolume;
        }

        bool FindSwitch(string name)
        {
            return FindSwitchIn(ofPlayer, name) ?? FindSwitchIn(ofGame, name) ?? false;
        }
    }

    private static JsonDocument? TryParse(byte[]? bytes)
    {
        if (bytes is null)
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(bytes, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static int? FindVolumeIn(JsonDocument? file, string name)
    {
        return Find(file, name) is JsonElement { ValueKind: JsonValueKind.Number } value && value.TryGetInt32(out int volume)
            ? Math.Clamp(volume, 0, LoudestVolume)
            : null;
    }

    private static bool? FindSwitchIn(JsonDocument? file, string name)
    {
        return Find(file, name)?.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null,
        };
    }

    private static JsonElement? Find(JsonDocument? file, string name)
    {
        return file?.RootElement.ValueKind == JsonValueKind.Object && file.RootElement.TryGetProperty(name, out JsonElement value)
            ? value
            : null;
    }

    /// <summary>The same curve as in <c>Shvlchck.Menus</c>: half the volume is a quarter of the loudness. A test compares them.</summary>
    private static float ToLoudness(int percent)
    {
        float part = percent / 100f;
        return part * part;
    }
}
