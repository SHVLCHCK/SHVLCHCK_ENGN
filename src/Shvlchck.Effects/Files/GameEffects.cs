// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>What a game has of an effect.</summary>
internal enum EffectCopy
{
    /// <summary>It does not have the effect.</summary>
    None,

    /// <summary>Its copy is like the one of the library.</summary>
    Same,

    /// <summary>One of them was changed since the game got its copy, or another effect has the same file name.</summary>
    Different,
}

/// <summary>The effects in the data folder of a game, which are copies. The library and the effects command both use it.</summary>
internal sealed class GameEffects
{
    private const string SchemaName = "effect.schema.json";
    private const string LibraryName = "Shvlchck.Effects";

    private readonly GameFolder game;

    private GameEffects(GameFolder game)
    {
        this.game = game;
    }

    /// <summary>Gets the name of the game that players read.</summary>
    public string Title => game.Title;

    /// <summary>Gets the whole path of the data folder.</summary>
    public string DataFolder => game.DataFolder;

    /// <summary>Gets whether the project of the game uses the library that plays effects. A game outside the engine's folder has all libraries.</summary>
    public bool HasLibrary => game.Uses(LibraryName);

    /// <summary>Opens a game.</summary>
    /// <param name="folder">The folder of the game, or its src or data folder.</param>
    /// <exception cref="ShvlchckException">Thrown when there is no game, or when its engine is too old.</exception>
    public static GameEffects Open(string folder)
    {
        GameFolder game = GameFolder.Open(folder);
        game.FindSchema(SchemaName);
        return new GameEffects(game);
    }

    /// <summary>Opens a game, or gives null when the folder has none that can use effects.</summary>
    public static GameEffects? TryOpen(string folder)
    {
        try
        {
            return Open(folder);
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Compares the effect and its sounds with what the game has.</summary>
    /// <param name="effect">The effect of the library.</param>
    /// <param name="read">Reads a file of the library, such as a sound.</param>
    public EffectCopy Compare(ShelfEffect effect, Func<string, byte[]> read)
    {
        if (!File.Exists(GetPath(effect)))
        {
            return EffectCopy.None;
        }

        return GetFiles(effect, read).All(game.Has) ? EffectCopy.Same : EffectCopy.Different;
    }

    /// <summary>Copies the effect with its sounds, unless the copy would replace something else.</summary>
    /// <param name="effect">The effect of the library.</param>
    /// <param name="read">Reads a file of the library, such as a sound.</param>
    /// <param name="canReplace">Whether somebody said that other files with the same names may be replaced.</param>
    /// <returns>The files that would be replaced and stop the copy, or none when everything was copied.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file cannot be written. The game is as it was then, unless the message names files that could not be brought back.</exception>
    public IReadOnlyList<string> Copy(ShelfEffect effect, Func<string, byte[]> read, bool canReplace)
    {
        return game.Copy([.. GetFiles(effect, read)], SchemaName, canReplace);
    }

    public string GetPath(ShelfEffect effect)
    {
        return game.GetPath(GetName(effect));
    }

    /// <summary>Writes a file of an effect whole or not at all.</summary>
    /// <exception cref="ShvlchckException">Thrown when it cannot be written. An old one is still as it was.</exception>
    public static void Write(string path, byte[] contents, bool canReplace = true)
    {
        FileChanges.Make(changes => changes.Write(path, contents, canReplace));
    }

    private static string GetName(ShelfEffect effect)
    {
        return EffectShelf.Folder + effect.FileName;
    }

    /// <summary>A sound can be the file of an effect too, so each of them names its schema.</summary>
    private static IEnumerable<CopiedFile> GetFiles(ShelfEffect effect, Func<string, byte[]> read)
    {
        return effect.SoundNames.Select(name => new CopiedFile(name, read(name))).Prepend(new CopiedFile(GetName(effect), effect.Contents));
    }
}
