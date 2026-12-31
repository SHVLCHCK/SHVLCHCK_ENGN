// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.SavedGames;

/// <summary>
/// The only saved game of a game that saves by itself. It goes on where the player was last, and nobody has to choose a slot. For several
/// saved games there is <see cref="SaveSlots"/>.
/// </summary>
public sealed class SingleSave
{
    private const int Slot = 0;

    private readonly SaveSlots slots;
    private readonly string titleBefore;

    /// <summary>Reads the saved game, or begins a new one when there is none that can be read.</summary>
    /// <param name="files">The player's files, which are <c>start.PlayerFiles</c> in the constructor of a game.</param>
    /// <param name="titleBefore">The title of the saved game for as long as the hero has no place yet.</param>
    /// <param name="warnings">Gets the details when something goes wrong. Without it, the console does.</param>
    public SingleSave(PlayerFiles files, string titleBefore, TextWriter? warnings = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(titleBefore);

        this.titleBefore = titleBefore;
        slots = new SaveSlots(files, count: 1, warnings);
        SavedGame? saved = slots.GetGame(Slot);
        Memory = saved is null ? new GameMemory() : new GameMemory(saved);
        Place = saved is { AreaPath.Length: > 0 }
            ? new SavedPlace(saved.Title, saved.AreaPath, saved.X, saved.Y, saved.Direction)
            : null;
    }

    /// <summary>Gets what the game remembers. After <see cref="StartAgain()"/> it is another one.</summary>
    public GameMemory Memory { get; private set; }

    /// <summary>Gets where the hero was last, or null when the hero has not been anywhere yet.</summary>
    public SavedPlace? Place { get; private set; }

    /// <summary>Gets what went wrong and is still so.</summary>
    public PlayerFileProblem Problem => slots.Problem;

    /// <summary>Saves where the hero is, with everything that the game remembers.</summary>
    /// <param name="place">The place.</param>
    public void Save(SavedPlace place)
    {
        Place = place;
        Save();
    }

    /// <summary>Saves everything that the game remembers. The place stays as it was.</summary>
    public void Save()
    {
        // An empty area says that there is no place yet.
        slots.Save(Slot, Memory, Place ?? new SavedPlace(titleBefore, "", 0f, 0f, ""));
    }

    /// <summary>Forgets everything, and saves that too. When something has to stay, give a memory with it.</summary>
    public void StartAgain()
    {
        StartAgain(new GameMemory());
    }

    /// <summary>
    /// Goes on with another memory in place of this one, and saves it. The file is written once, so whatever happens to the computer, it holds either the
    /// old game or the new one. Put everything that stays into the memory first, such as what a player keeps from one try to the next.
    /// </summary>
    /// <param name="memory">What the game remembers from now on.</param>
    /// <param name="place">Where the hero is, or null when the hero has no place yet.</param>
    public void StartAgain(GameMemory memory, SavedPlace? place = null)
    {
        ArgumentNullException.ThrowIfNull(memory);
        Memory = memory;
        Place = place;
        Save();
    }
}
