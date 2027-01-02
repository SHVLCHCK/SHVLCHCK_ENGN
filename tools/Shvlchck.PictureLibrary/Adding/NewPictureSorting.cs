// 270101_code
// 270101_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.PictureLibrary.Adding;

/// <summary>A new picture that was removed, with all its files, so that it can be put back.</summary>
/// <param name="Name">The name of its folder.</param>
/// <param name="Title">The name that people read.</param>
/// <param name="Files">The contents of its files, by their paths from its folder.</param>
internal sealed record RemovedPicture(string Name, string Title, IReadOnlyDictionary<string, byte[]> Files);

/// <summary>What somebody says about a picture that is marked as new: it stays, it has to be drawn again, or it leaves.</summary>
internal static class NewPictureSorting
{
    /// <summary>The words for the next drawing fit onto a few lines.</summary>
    public const int LongestWish = 120;

    /// <summary>Takes the mark away, and the words for the next drawing.</summary>
    /// <exception cref="ShvlchckException">Thrown when the card cannot be written.</exception>
    public static void Keep(GameData library, string name)
    {
        ChangeCard(library, name, card => JsonTextPatch.Remove(JsonTextPatch.Remove(card, "isNew"), "redo"));
    }

    /// <summary>Writes on the card what should be different when it is drawn again. Without words, that is taken away. It stays new.</summary>
    /// <param name="library">The data with the library.</param>
    /// <param name="name">The name of its folder.</param>
    /// <param name="wish">A few words, such as "roof too bright".</param>
    /// <exception cref="ShvlchckException">Thrown when the card cannot be written.</exception>
    public static void AskToRedo(GameData library, string name, string wish)
    {
        string words = string.Join(' ', wish.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        words = words.Length > LongestWish ? words[..LongestWish] : words;
        ChangeCard(
            library,
            name,
            card => words.Length == 0 ? JsonTextPatch.Remove(card, "redo") : JsonTextPatch.Set(card, ["redo"], JsonTextPatch.Quote(words)));
    }

    /// <summary>Removes the folder of a picture that is marked as new. A picture that is not new is never removed, and no file outside its folder.</summary>
    /// <param name="library">The data with the library.</param>
    /// <param name="name">The name of its folder.</param>
    /// <returns>Everything that was removed.</returns>
    /// <exception cref="ShvlchckException">Thrown when it is not new, or a file cannot be removed. Then all files are still there, unless the message names some that could not be brought back.</exception>
    public static RemovedPicture Remove(GameData library, string name)
    {
        PictureCard card = library.Read(LibraryPictures.GetPath(name, PictureCard.FileName), PictureCard.Format);

        if (card.IsNew != true)
        {
            throw CreateMistake($"{card.Name} is not marked as new, so it stays. Only new pictures can be removed here.");
        }

        string folder = FindFolder(library, name);
        Dictionary<string, byte[]> files = ReadAll(folder, out List<string> folders);
        FileChanges.Make(changes =>
        {
            // The card goes first, because without it the folder is no picture.
            changes.Delete(Path.Combine(folder, PictureCard.FileName));

            foreach (string path in files.Keys)
            {
                changes.Delete(Path.Combine(folder, path));
            }
        });
        DeleteEmptyFolders(folders);
        return new RemovedPicture(name, card.Name, files);
    }

    /// <summary>Puts a removed picture back as it was.</summary>
    /// <exception cref="ShvlchckException">Thrown when something with its name is there by now, or a file cannot be written.</exception>
    public static void Restore(GameData library, RemovedPicture removed)
    {
        string folder = Path.Combine(GetFolderOfLibrary(library), LibraryPictures.Folder, removed.Name);

        if (Path.Exists(folder))
        {
            throw CreateMistake($"There is a folder {removed.Name} again, so {removed.Title} cannot be put back. Move that folder away first.");
        }

        FileChanges.Make(changes =>
        {
            // The card comes last, as when a picture is made.
            foreach ((string path, byte[] contents) in removed.Files.OrderBy(file => file.Key == PictureCard.FileName))
            {
                changes.Write(Path.Combine(folder, path), contents, canReplace: false);
            }
        });
    }

    private static void ChangeCard(GameData library, string name, Func<string, string> change)
    {
        string path = LibraryPictures.GetPath(name, PictureCard.FileName);
        string card = Encoding.UTF8.GetString(library.ReadBytes(path));
        string cardPath = Path.Combine(FindFolder(library, name), PictureCard.FileName);
        FileChanges.Make(changes => changes.Write(cardPath, Encoding.UTF8.GetBytes(change(card))));
    }

    private static string GetFolderOfLibrary(GameData library)
    {
        return library.Folder ?? throw new InvalidOperationException("The library is packed into a program, so nothing can be changed in it.");
    }

    /// <summary>Gives the folder of a picture, and refuses a name that leads anywhere else.</summary>
    private static string FindFolder(GameData library, string name)
    {
        if (name.Contains('/') || DataNames.FindMistake(name) is not null)
        {
            throw CreateMistake($"'{name}' is not the name of a picture.");
        }

        return Path.Combine(GetFolderOfLibrary(library), LibraryPictures.Folder, name);
    }

    /// <summary>Reads every file of a folder. A link would lead out of it, so a folder with one is left alone.</summary>
    /// <param name="folder">The folder of a picture.</param>
    /// <param name="folders">The folder and all folders in it, with the deepest ones first.</param>
    private static Dictionary<string, byte[]> ReadAll(string folder, out List<string> folders)
    {
        Dictionary<string, byte[]> files = [];
        folders = [folder];

        try
        {
            for (int index = 0; index < folders.Count; index++)
            {
                ThrowIfLink(folders[index]);
                folders.AddRange(Directory.GetDirectories(folders[index]));

                foreach (string path in Directory.GetFiles(folders[index]))
                {
                    ThrowIfLink(path);
                    files.Add(Path.GetRelativePath(folder, path), File.ReadAllBytes(path));
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ShvlchckException(
                LibraryPictures.ErrorCode, $"Could not read '{folder}'. {exception.Message} Nothing was removed.", exception);
        }

        folders.Reverse();
        return files;
    }

    private static void ThrowIfLink(string path)
    {
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
        {
            throw CreateMistake($"'{path}' is a link to another place, so nothing was removed. Remove this picture by hand.");
        }
    }

    private static void DeleteEmptyFolders(List<string> folders)
    {
        foreach (string folder in folders)
        {
            try
            {
                Directory.Delete(folder);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Another program looks at it. An empty folder is no picture.
            }
        }
    }

    private static ShvlchckException CreateMistake(string message)
    {
        return new ShvlchckException(LibraryPictures.ErrorCode, message);
    }
}
