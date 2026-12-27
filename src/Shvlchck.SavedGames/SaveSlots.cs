// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.SavedGames;

/// <summary>The places where a player can save a game. Nothing that is wrong with a file ever stops the game.</summary>
/// <remarks>
/// The first slot has the number 0. Its file is <c>saves/slot-1.json</c> in the folder with the player's files. A game is only in the slot
/// after <see cref="Save"/>, so the game decides when it saves. A slot cannot be emptied again, but another game can take its place.
/// </remarks>
public sealed class SaveSlots
{
    private readonly Slot[] slots;

    /// <summary>Reads all saved games.</summary>
    /// <param name="files">The player's files, which are <c>start.PlayerFiles</c> in the constructor of a game.</param>
    /// <param name="count">How many slots there are.</param>
    /// <param name="warnings">Gets the details when something goes wrong. Without it, the console does.</param>
    public SaveSlots(PlayerFiles files, int count, TextWriter? warnings = null)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        slots = [.. Enumerable.Range(1, count).Select(number => new Slot(files, $"saves/slot-{number}.json", warnings))];
    }

    /// <summary>Gets how many slots there are.</summary>
    public int Count => slots.Length;

    /// <summary>Gets the slot that was saved last, or null when there is no saved game. The first slot is 0.</summary>
    public int? Newest => Enumerable.Range(0, Count)
        .Where(slot => slots[slot].Game is not null)
        .OrderByDescending(slot => slots[slot].Game!.Number)
        .Select(slot => (int?)slot)
        .FirstOrDefault();

    /// <summary>Gets the first slot without any file, or null when all of them have one.</summary>
    public int? FirstEmpty => Enumerable.Range(0, Count)
        .Where(slot => GetState(slot) == SlotState.Empty)
        .Select(slot => (int?)slot)
        .FirstOrDefault();

    /// <summary>Gets what went wrong and is still so. When the last save worked, an earlier one that failed no longer matters.</summary>
    public PlayerFileProblem Problem => slots.Any(slot => slot.HasFailedToSave) ? PlayerFileProblem.NotSaved
        : slots.Any(slot => slot.State == SlotState.Unreadable) ? PlayerFileProblem.Unreadable
        : PlayerFileProblem.None;

    /// <summary>Says what is in a slot.</summary>
    /// <param name="slot">The slot, where 0 is the first one.</param>
    /// <returns>Whether it is empty, used or unreadable.</returns>
    public SlotState GetState(int slot)
    {
        return FindSlot(slot).State;
    }

    /// <summary>Gives the saved game of a slot.</summary>
    /// <param name="slot">The slot, where 0 is the first one.</param>
    /// <returns>The saved game, or null when the slot has none that can be read.</returns>
    public SavedGame? GetGame(int slot)
    {
        return FindSlot(slot).Game;
    }

    /// <summary>Saves a game, in place of the one that was in the slot.</summary>
    /// <param name="slot">The slot, where 0 is the first one.</param>
    /// <param name="memory">What the game remembers.</param>
    /// <param name="place">Where the hero is.</param>
    /// <returns>The saved game. When it could not be written, it is still there until the game ends.</returns>
    public SavedGame Save(int slot, GameMemory memory, SavedPlace place)
    {
        ArgumentNullException.ThrowIfNull(memory);
        Slot target = FindSlot(slot);
        int newestNumber = Newest is int newest ? slots[newest].Game!.Number : 0;
        SavedGame game = memory.CreateSavedGame(place, newestNumber + 1);
        target.Write(game);
        return game;
    }

    private Slot FindSlot(int slot)
    {
        return slot >= 0 && slot < Count ? slots[slot] : throw new ArgumentOutOfRangeException(
            nameof(slot), slot, $"There is no such slot. The slots are 0 to {Count - 1}, and the first one is 0.");
    }

    private sealed class Slot
    {
        private readonly PlayerFiles files;
        private readonly string fileName;
        private readonly TextWriter? warnings;

        public Slot(PlayerFiles files, string fileName, TextWriter? warnings)
        {
            this.files = files;
            this.fileName = fileName;
            this.warnings = warnings;

            // Each file gets its own, so that it is known which one is damaged.
            SafePlayerFiles safeFiles = new(files, warnings);
            Game = safeFiles.Read(fileName, SavedGame.Format);
            State = safeFiles.Problem != PlayerFileProblem.None ? SlotState.Unreadable
                : Game is null ? SlotState.Empty
                : SlotState.Used;
        }

        public SavedGame? Game { get; private set; }

        public SlotState State { get; private set; }

        public bool HasFailedToSave { get; private set; }

        public void Write(SavedGame game)
        {
            HasFailedToSave = !new SafePlayerFiles(files, warnings).Write(fileName, game, SavedGame.Format);
            Game = game;
            State = SlotState.Used;
        }
    }
}
