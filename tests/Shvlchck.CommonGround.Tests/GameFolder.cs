// 261230_code
// 261230_documentation
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The files of the game for its tests, and a way through its menus.</summary>
internal static class GameFolder
{
    /// <summary>The folder with the code and the data.</summary>
    public static readonly string Source = Path.Combine(SavedSchema.FindRepository(), "games/CommonGround/src");

    /// <summary>Copies the data of the game, and changes the files of one corner.</summary>
    /// <param name="folder">Where to copy it.</param>
    /// <param name="corner">The name of the corner.</param>
    /// <param name="change">Gets the name of each file of the corner with what is in it, and changes that.</param>
    public static GameData CopyData(TemporaryFolder folder, string corner, Action<string, JsonNode> change)
    {
        string source = Path.Combine(Source, "data");
        string dataFolder = folder.PathTo("src/data");

        // The game shows its manual, which lies beside its source code.
        Directory.CreateDirectory(folder.PathTo("docs/man"));
        File.WriteAllText(folder.PathTo("docs/man/README.md"), "# Common Ground\n\nA manual.\n");

        foreach (string path in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            string name = Path.GetRelativePath(source, path).Replace('\\', '/');
            string copy = Path.Combine(dataFolder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);

            if (name.StartsWith(corner + "/", StringComparison.Ordinal))
            {
                JsonNode root = JsonNode.Parse(File.ReadAllText(path))!;
                change(name, root);
                File.WriteAllText(copy, root.ToJsonString());
            }
            else
            {
                File.Copy(path, copy, overwrite: true);
            }
        }

        return GameData.OpenFolder(dataFolder);
    }

    /// <summary>Goes down in a menu until a line is selected.</summary>
    /// <param name="flow">The screens of the game.</param>
    /// <param name="action">What the line does.</param>
    /// <param name="goDown">Presses the button that goes down.</param>
    public static void SelectLine(GameFlow flow, MenuAction action, Action goDown)
    {
        for (int line = 0; line < 30 && flow.Menu!.Screen.Items[flow.Menu.SelectedIndex].Action != action; line++)
        {
            goDown();
        }

        Assert.Equal(action, flow.Menu!.Screen.Items[flow.Menu.SelectedIndex].Action);
    }
}
