// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Shvlchck.Core.Data;

namespace Shvlchck.Cli.Places;

/// <summary>Adds the lines for a place to the files that a game has only once. What the game has already stays as it is.</summary>
internal static partial class GameEdits
{
    /// <summary>The menus come after the actions of the game itself.</summary>
    private const string FirstMenuAction = "menu-up";

    /// <summary>The setting that every game has. Other volumes stand in the same part of the page.</summary>
    private const string EffectsVolume = "effectsVolume";

    /// <summary>Says whether the list of places has one with this name.</summary>
    public static bool HasPlace(string spaceList, Place place)
    {
        return spaceList.Contains($"\"{place.Name}\"", StringComparison.Ordinal);
    }

    /// <summary>Writes the line of a place at the end of the list.</summary>
    /// <exception cref="PlaceException">Somebody wrote the list in another way.</exception>
    public static string AddPlace(string spaceList, PlaceNeeds needs)
    {
        Match end = EndOfList().Match(spaceList);

        if (!end.Success)
        {
            throw new PlaceException(
                "The list of places in src/SpaceList.cs does not end as in a new game. Its first list, All, must end with '];' in a line of its own.");
        }

        Place place = needs.Place;
        string line = $"        new(\"{place.Name}\", \"{place.Title}\", \"{place.About}\", tools => new {needs.Namespace}.{place.TypeName}(tools)),";
        return spaceList.Insert(end.Groups["end"].Index, line + end.Groups["newline"].Value);
    }

    /// <summary>Adds the keys and buttons that the game does not have yet.</summary>
    /// <param name="input">The game's input.json.</param>
    /// <param name="commonInput">The one of Common Ground.</param>
    /// <param name="actions">The names of the actions that a place needs.</param>
    public static string AddActions(string input, string commonInput, IEnumerable<string> actions)
    {
        foreach (string action in actions.Where(action => JsonTextPatch.Find(input, "actions", action) is null))
        {
            input = JsonTextPatch.Set(input, ["actions", action], JsonTextPatch.Find(commonInput, "actions", action)!, before: FirstMenuAction);
        }

        return input;
    }

    /// <summary>Adds lines to the page where the player chooses keys.</summary>
    /// <param name="menus">The game's menus.json.</param>
    /// <param name="commonMenus">The one of Common Ground.</param>
    /// <param name="actions">The names of the actions that a place needs.</param>
    public static string AddKeyLines(string menus, string commonMenus, IReadOnlyCollection<string> actions)
    {
        HashSet<string> present = [.. FindKeyActions(menus)];
        string[] common = [.. FindKeyActions(commonMenus)];

        for (int index = 0; index < common.Length; index++)
        {
            if (actions.Contains(common[index]) && !present.Contains(common[index]))
            {
                menus = JsonTextPatch.AddToList(menus, ["keys", "actions"], JsonTextPatch.Find(commonMenus, "keys", "actions", $"[{index}]")!);
            }
        }

        return menus;
    }

    /// <summary>Adds the lines for volumes to the page with the settings, below the one for the sounds.</summary>
    /// <param name="settingsPage">The game's settings-page.json.</param>
    /// <param name="commonPage">The one of Common Ground.</param>
    /// <param name="settings">The names of the settings that a place needs.</param>
    public static string AddSettings(string settingsPage, string commonPage, IEnumerable<string> settings)
    {
        foreach (string setting in settings.Where(setting => FindSetting(settingsPage, setting) is null))
        {
            if (FindSetting(settingsPage, EffectsVolume) is (int part, _) && FindSetting(commonPage, setting) is (int commonPart, int commonLine))
            {
                string line = JsonTextPatch.Find(commonPage, "parts", $"[{commonPart}]", "lines", $"[{commonLine}]")!;
                settingsPage = JsonTextPatch.AddToList(settingsPage, ["parts", $"[{part}]", "lines"], line);
            }
        }

        return settingsPage;
    }

    /// <summary>Adds the engine's libraries that a place needs to a project in the engine's repository, in the order of the alphabet.</summary>
    public static string AddLibraries(string project, IEnumerable<string> libraries)
    {
        foreach (string library in libraries.Where(library => !project.Contains($"/{library}.csproj", StringComparison.Ordinal)))
        {
            Match[] references = References().Matches(project).ToArray();

            if (references.Length == 0)
            {
                return project;
            }

            Match? next = references.FirstOrDefault(reference => string.CompareOrdinal(reference.Groups["library"].Value, library) > 0);
            Match model = next ?? references[^1];
            string line = model.Value.Replace(model.Groups["library"].Value, library, StringComparison.Ordinal);
            project = project.Insert(next?.Index ?? model.Index + model.Length, line);
        }

        return project;
    }

    private static IEnumerable<string> FindKeyActions(string menus)
    {
        return JsonNode.Parse(menus)?["keys"]?["actions"]?.AsArray().Select(line => (string)line!["action"]!) ?? [];
    }

    private static (int Part, int Line)? FindSetting(string settingsPage, string setting)
    {
        JsonArray parts = JsonNode.Parse(settingsPage)!["parts"]!.AsArray();

        for (int part = 0; part < parts.Count; part++)
        {
            string?[] lines = [.. parts[part]!["lines"]!.AsArray().Select(line => (string?)line!["setting"])];

            if (lines.IndexOf(setting) is int line and >= 0)
            {
                return (part, line);
            }
        }

        return null;
    }

    [GeneratedRegex(@"All \{ get; \} =(?<newline>\r?\n).*?(?<end>(?<=\n)    \];)", RegexOptions.Singleline)]
    private static partial Regex EndOfList();

    [GeneratedRegex(@"(?m)^ *<ProjectReference Include=""[^""]*/(?<library>Shvlchck\.\w+)\.csproj"" />\r?\n")]
    private static partial Regex References();
}
