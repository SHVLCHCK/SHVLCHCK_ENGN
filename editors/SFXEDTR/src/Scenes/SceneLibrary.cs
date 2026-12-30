// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A scene with the name of its file.</summary>
internal sealed record SceneInFile(string Name, EffectSceneFile Scene);

/// <summary>The scenes in the data folder of the editor, and what is wrong with them.</summary>
internal static class SceneLibrary
{
    /// <summary>Reads all scenes, in the order in which they are listed.</summary>
    public static IReadOnlyList<SceneInFile> Read(GameData data)
    {
        return
        [
            .. data.FileNames.Where(name => name.StartsWith(EffectSceneFile.Folder, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
                .Select(name => new SceneInFile(name, data.Read(name, EffectSceneFile.Format)))
                .OrderBy(scene => scene.Scene.Order),
        ];
    }

    /// <summary>Finds what a schema cannot say about a scene.</summary>
    /// <returns>One sentence for each mistake.</returns>
    public static IReadOnlyList<string> FindProblems(EffectSceneFile scene, EffectLibrary library)
    {
        List<string> problems = [];
        bool isFlat = scene.Backdrop is BackdropKind.Dark or BackdropKind.Bright or BackdropKind.Shop or BackdropKind.Pond
            or BackdropKind.Place;

        if (scene.Effects.Count == 0)
        {
            problems.Add("A scene needs at least one effect.");
        }

        if (isFlat && scene.Things is { Count: > 0 })
        {
            problems.Add("Solid things need a place with depth.");
        }

        if (scene.Crowd is not null && scene.Backdrop is not (BackdropKind.Dark or BackdropKind.Bright))
        {
            problems.Add("Only a dark or a bright wall can have a crowd in front of it.");
        }

        for (int index = 0; index < scene.Effects.Count; index++)
        {
            string name = scene.Effects[index].Effect;

            if (library.Find(name) is not ShelfEffect effect)
            {
                problems.Add($"There is no effect \"{name}\".");
                continue;
            }

            EffectFile file = effect.File;
            bool isHeardOnly = file.IsOnlyHeard;
            EffectWorld world = isFlat ? EffectWorld.Flat : EffectWorld.Space;

            if (!isHeardOnly && !file.Views.Contains(world))
            {
                problems.Add($"\"{name}\" is not made for a {(isFlat ? "flat place" : "place with depth")}.");
            }

            bool setsUpThePlace = file.Weather is not null || file.Water is not null || file.Sky is not null || file.Slime is not null;

            if (index > 0 && setsUpThePlace)
            {
                problems.Add($"\"{name}\" sets up a whole place, so it has to be the first effect of the scene.");
            }
        }

        return problems;
    }
}
