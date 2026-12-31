// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Core.Portable;

namespace Shvlchck.Engine;

/// <summary>Opens the player's files of an exported game, and asks or tells the player what they have to know about it.</summary>
/// <remarks>This happens before the game has a window or knows its language, so the system shows it, in English.</remarks>
/// <param name="showNotice">Shows a title and a text. It returns false when the system cannot do that.</param>
/// <param name="ask">
/// Asks with a title, a question, and the texts of the buttons for yes and no. It gives null when there is no answer.
/// </param>
internal sealed class PlayerFilesOpener(
    Func<string, string, bool> showNotice, Func<string, string, string, string, bool?> ask)
{
    /// <param name="files">The files, which are in the player's own folder until now.</param>
    /// <param name="title">The name of the game that the player knows.</param>
    /// <returns>The same files, in the folder that the game uses from now on. Files of the game that the player changed count too.</returns>
    public PlayerFiles Open(PlayerFiles files, string title)
    {
        FindFolder(files, title);
        files.UseChangedGameFiles();
        return files;
    }

    private void FindFolder(PlayerFiles files, string title)
    {
        switch (files.LookBesideGame())
        {
            case PortableStart.CannotWrite:
                showNotice(
                    title,
                    $"There is a folder named data beside {title}, but nothing can be written into it. {title} uses the saved games and "
                        + $"settings in your own folder instead, and none of the changes in data/game.\n\nTo use that folder, move {title} and its data folder to a "
                        + "place where you can save files.");
                break;

            case PortableStart.CanCopy:
                OfferToCopy(files, title);
                break;

            case PortableStart.NotPortable:
            case PortableStart.Portable:
            default:
                break;
        }
    }

    private void OfferToCopy(PlayerFiles files, string title)
    {
        bool? wantsCopy = ask(
            title,
            $"The data folder beside {title} is still empty, and you have saved games or settings in your own folder.\n\n"
                + "Copy them into the data folder? The ones in your own folder stay there too.",
            "Copy them",
            "Start anew");

        if (wantsCopy == false)
        {
            files.UseFolderBesideGame();
        }
        else if (wantsCopy == true && files.MakePortable() == PortableChange.Failed)
        {
            showNotice(
                title,
                $"Your saved games and settings could not be copied. Nothing is lost, and {title} goes on with the ones in your own "
                    + $"folder. Close other programs that use them, then start {title} again.");
        }
    }
}
