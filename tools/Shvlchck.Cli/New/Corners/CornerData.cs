// 261231_code
// 261231_documentation
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.New.Corners;

/// <summary>Takes the data away that a game with a single corner does not need, after its code was made smaller.</summary>
/// <param name="all">All files of Common Ground, as they are.</param>
/// <param name="files">The files of the new game. Their code is ready.</param>
/// <param name="corner">The corner that stays.</param>
/// <param name="others">The other corners.</param>
internal sealed partial class CornerData(GameFiles all, GameFiles files, Corner corner, IReadOnlyList<Corner> others)
{
    private const string DataFolder = "src/data/";
    private const string SchemasFolder = "src/schemas/";
    private const string Ground = DataFolder + "ground/ground.json";
    private const string Menus = DataFolder + "menus.json";
    private const string Records = DataFolder + "records.json";
    private const string Input = DataFolder + "input.json";
    private const string MenusSchema = SchemasFolder + "menus.schema.json";
    private const string MenusCode = "src/Shared/FrameFiles.cs";

    private static readonly JsonSerializerOptions SchemaStyle = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Removes everything that nobody uses any more: lines of the menus, controls, lists of results, files and schemas.</summary>
    public void RemoveUnused()
    {
        string[] lostParts = FindLost(MenuParts());
        string[] lostActions = FindLost(MenuActions());
        string[] lostControls = FindLostControls();

        files.Change(Menus, menus => ChangeMenus(menus, lostParts, lostActions, lostControls));
        files.Change(Input, input => RemoveLines(input, lostControls.Select(control => $"\"{control}\": ")));
        files.Change(Records, records => RemoveLines(records, others.Select(other => $"{{ \"name\": \"{other.Name}\",")));
        files.Change(Ground, RemoveMarksOfOthers);
        files.Change(MenusSchema, schema => ChangeSchema(schema, lostParts, lostActions));
        RemoveUnusedFiles();
    }

    private string ChangeMenus(string menus, string[] lostParts, string[] lostActions, string[] lostControls)
    {
        foreach (string part in lostParts)
        {
            menus = Regex.Replace(menus, $@"(?m)^  ""{part}"": (\{{[\s\S]*?^  \}}|\[[\s\S]*?^  \]),?\n", "");
        }

        menus = RemoveLines(
            menus,
            [
                .. lostActions.Select(action => $"\"action\": \"{action}\" }}"),
                .. lostControls.Select(control => $"{{ \"action\": \"{control}\","),
                .. others.Select(other => $"{{ \"list\": \"{other.Name}\","),
            ]);

        // The title screen has a single line for the game now, and nothing to explain.
        menus = NoteOfTitle().Replace(menus, "", count: 1);
        return Regex.Replace(menus, $@"""text"": ""[^""]*"", ""action"": ""{corner.Name}""", $"\"text\": \"Play\", \"action\": \"{corner.Name}\"");
    }

    /// <summary>A fence joins the gates of all corners, and their marks begin with the name of the corner.</summary>
    private string RemoveMarksOfOthers(string ground)
    {
        string names = string.Join('|', others.Select(other => Regex.Escape(other.Name)));
        return Regex.Replace(ground, $@", ""({names})-[\w-]+""(?=[\],])", "");
    }

    /// <summary>Finds what the C# type of the menus had before and does not have any more, as the names are in the file.</summary>
    private string[] FindLost(Regex names)
    {
        IEnumerable<string> kept = names.Matches(files.Texts[MenusCode]).Select(match => match.Value);
        return [.. names.Matches(all.Texts[MenusCode]).Select(match => match.Value).Except(kept).Select(JsonNamingPolicy.CamelCase.ConvertName)];
    }

    /// <summary>Finds the actions in input.json that the new game does not read. The menus need some that no code of the game names.</summary>
    private string[] FindLostControls()
    {
        return [.. Controls().Matches(all.Texts[Input]).Select(match => match.Value).Where(control => !IsForMenus(control) && !IsRead(files, control) && !IsRead(files, GetBeginning(control)))];
    }

    /// <summary>The engine reads some controls together, such as bag-use and bag-send with bag. They stay when the first one does.</summary>
    private static string GetBeginning(string control)
    {
        return control.Split('-')[0];
    }

    private static bool IsForMenus(string control)
    {
        return control == "pause" || control.StartsWith("menu-", StringComparison.Ordinal);
    }

    private static bool IsRead(GameFiles game, string control)
    {
        return game.Texts.Any(file =>
            (file.Key.EndsWith(".cs", StringComparison.Ordinal) && file.Value.Contains($"\"{control}\"", StringComparison.Ordinal))
            || (file.Key.StartsWith(DataFolder, StringComparison.Ordinal) && file.Value.Contains($"{{{control}}}", StringComparison.Ordinal)));
    }

    /// <summary>
    /// A data file stays when a file that stays names it. One that no file ever named is read by the engine, such as settings.json, so it
    /// stays too.
    /// </summary>
    private void RemoveUnusedFiles()
    {
        string[] dataFiles = [.. files.Texts.Keys.Concat(files.Others).Where(path => path.StartsWith(DataFolder, StringComparison.Ordinal))];
        HashSet<string> kept = [.. files.FindCode(), .. dataFiles.Where(path => !all.Texts.Any(file => Names(file, path)))];
        Queue<string> toRead = new(kept);

        while (toRead.TryDequeue(out string? path))
        {
            if (!files.Texts.TryGetValue(path, out string? text))
            {
                continue;
            }

            foreach (string used in dataFiles.Where(file => !kept.Contains(file) && Names(new(path, text), file)).ToList())
            {
                kept.Add(used);
                toRead.Enqueue(used);
            }
        }

        files.RemoveWhere(path => path.StartsWith(DataFolder, StringComparison.Ordinal) && !kept.Contains(path));
        RemoveUnusedSources("src/sounds/", DataFolder + "sounds/", ".wav");
        RemoveUnusedSources("src/figures/", DataFolder + "figures/", ".json");
        files.RemoveWhere(path => path.StartsWith(SchemasFolder, StringComparison.Ordinal)
            && !files.Texts.Any(file => file.Key.StartsWith(DataFolder, StringComparison.Ordinal)
                && file.Value.Contains($"/schemas/{Path.GetFileName(path)}\"", StringComparison.Ordinal)));
    }

    /// <summary>A command made some files from others. The description goes when what was made from it is gone.</summary>
    private void RemoveUnusedSources(string folder, string madeFolder, string madeExtension)
    {
        HashSet<string> made = [.. files.Texts.Keys, .. files.Others];
        files.RemoveWhere(path => path.StartsWith(folder, StringComparison.Ordinal)
            && !made.Contains(madeFolder + Path.ChangeExtension(path[folder.Length..], madeExtension)));
    }

    /// <summary>Says whether a file names a data file, with its path from the data folder, or with its name alone from the same folder.</summary>
    private static bool Names(KeyValuePair<string, string> file, string dataFile)
    {
        return file.Key != dataFile
            && (file.Value.Contains($"\"{dataFile[DataFolder.Length..]}\"", StringComparison.Ordinal)
                || (Path.GetDirectoryName(file.Key) == Path.GetDirectoryName(dataFile)
                    && file.Value.Contains($"\"{Path.GetFileName(dataFile)}\"", StringComparison.Ordinal)));
    }

    private static string RemoveLines(string json, IEnumerable<string> parts)
    {
        string[] unneeded = [.. parts];
        string kept = string.Join('\n', json.Split('\n').Where(line => !unneeded.Any(part => line.Contains(part, StringComparison.Ordinal))));

        // The last one of a list must not have a comma after it.
        return CommaBeforeEnd().Replace(kept, "");
    }

    private static string ChangeSchema(string schema, string[] lostParts, string[] lostActions)
    {
        JsonNode root = JsonNode.Parse(schema)!;

        foreach (string part in lostParts)
        {
            root["properties"]!.AsObject().Remove(part);
        }

        RemoveValues(root["required"]!.AsArray(), lostParts);
        RemoveActions(root, lostActions);
        return root.ToJsonString(SchemaStyle) + (schema.EndsWith('\n') ? "\n" : "");
    }

    /// <summary>Removes actions from every list that has all of them, which are the lists of what a line of a menu does.</summary>
    private static void RemoveActions(JsonNode? node, string[] lostActions)
    {
        if (node is JsonArray array && lostActions.All(action => array.Any(value => IsText(value, action))))
        {
            RemoveValues(array, lostActions);
            return;
        }

        foreach (JsonNode? child in node switch
        {
            JsonObject values => values.Select(value => value.Value).ToList(),
            JsonArray values => [.. values],
            _ => [],
        })
        {
            RemoveActions(child, lostActions);
        }
    }

    private static void RemoveValues(JsonArray array, string[] values)
    {
        foreach (JsonNode? node in array.Where(node => values.Any(value => IsText(node, value))).ToList())
        {
            array.Remove(node);
        }
    }

    private static bool IsText(JsonNode? node, string text)
    {
        return node is JsonValue value && value.TryGetValue(out string? found) && found == text;
    }

    /// <summary>The properties of the type for menus.json.</summary>
    [GeneratedRegex(@"(?<=public required \S+ )\w+(?= \{ get; init; \})")]
    private static partial Regex MenuParts();

    /// <summary>The names in the enum for the lines of the menus, which are the only ones alone on a line.</summary>
    [GeneratedRegex(@"(?m)(?<=^    )[A-Z]\w+(?=,$)")]
    private static partial Regex MenuActions();

    [GeneratedRegex(@"(?m)(?<=^    "")[a-z-]+(?="": \[)")]
    private static partial Regex Controls();

    [GeneratedRegex(@"(?m)^    ""note"": "".*\n")]
    private static partial Regex NoteOfTitle();

    [GeneratedRegex(@",(?=\s*[\]}])")]
    private static partial Regex CommaBeforeEnd();
}
