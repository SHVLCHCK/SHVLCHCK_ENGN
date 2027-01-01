// 270101_code
// 270101_documentation
namespace Shvlchck.Tests.Shared;

/// <summary>A folder that is built like the repository, with small games into which effects and pictures can be copied.</summary>
internal sealed class TemporaryGames : IDisposable
{
    public TemporaryGames()
    {
        Folder = Directory.CreateTempSubdirectory("shvlchck-games-").FullName;
        Directory.CreateDirectory(Path.Combine(Folder, "editors"));
        Directory.CreateDirectory(Path.Combine(Folder, "games"));
        AddSchemas(Folder, "schemas");
    }

    public string Folder { get; }

    /// <summary>Makes a game in the engine's folder.</summary>
    /// <returns>Its folder.</returns>
    public string AddGame(string name, bool hasLibrary = true)
    {
        return AddGame(Path.Combine(Folder, "games", name), name, hasLibrary);
    }

    /// <summary>Makes a game among the engine's own, which are in games/prototypes.</summary>
    /// <returns>Its folder.</returns>
    public string AddPrototype(string name)
    {
        return AddGame(Path.Combine(Folder, "games", "prototypes", name), name, hasLibrary: true);
    }

    /// <summary>Makes a game outside the engine's folder, with the schemas that its engine brings along.</summary>
    /// <returns>Its folder.</returns>
    public string AddGameOutside(string name)
    {
        string folder = AddGame(Path.Combine(Folder, "outside", name), name, hasLibrary: false);
        AddSchemas(folder, "engine/schemas");
        return folder;
    }

    /// <summary>Copies a folder with everything in it.</summary>
    /// <returns>Where it is now.</returns>
    public string AddCopy(string source, string name)
    {
        string target = Path.Combine(Folder, name);

        foreach (string path in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string copy = Path.Combine(target, Path.GetRelativePath(source, path));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(path, copy);
        }

        return target;
    }

    /// <summary>Lets game.json name its schema, as the check command wants it.</summary>
    /// <param name="game">The folder of the game, in games/.</param>
    public static void NameSchema(string game)
    {
        string path = Path.Combine(game, "src/data/game.json");
        File.WriteAllText(path, File.ReadAllText(path).Replace("{ \"formatVersion\"", "{ \"$schema\": \"../../../../schemas/game.schema.json\", \"formatVersion\""));
    }

    public void Dispose()
    {
        Directory.Delete(Folder, recursive: true);
    }

    private static string AddGame(string folder, string name, bool hasLibrary)
    {
        Directory.CreateDirectory(Path.Combine(folder, "src/data"));
        File.WriteAllText(
            Path.Combine(folder, "src/data/game.json"),
            $$"""{ "formatVersion": 1, "title": "{{name}}", "id": "{{name.ToLowerInvariant()}}", "publisher": "Test", "version": "0.1.0", "stepsPerSecond": 60, "window": { "width": 640, "height": 360 } }""");
        File.WriteAllText(
            Path.Combine(folder, "src", $"{name}.csproj"),
            hasLibrary ? """<Project><ProjectReference Include="Shvlchck.Effects.csproj" /></Project>""" : "<Project></Project>");
        return folder;
    }

    private static void AddSchemas(string folder, string schemas)
    {
        string target = Path.Combine(folder, schemas);
        Directory.CreateDirectory(target);

        foreach (string schema in Directory.EnumerateFiles(Path.Combine(SavedSchema.FindRepository(), "schemas")))
        {
            File.Copy(schema, Path.Combine(target, Path.GetFileName(schema)));
        }
    }
}
