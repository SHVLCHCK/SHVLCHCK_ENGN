// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.DeepSett.Saving;

/// <summary>What is in a slot.</summary>
internal enum SlotState
{
    Empty,
    Used,

    /// <summary>There is a file, but it is damaged or from another version of the game. It is kept when a new game is saved there.</summary>
    Unreadable,
}

/// <summary>The places for saved games. Nothing that is wrong with a file ever stops the game.</summary>
internal sealed class SaveSlots
{
    private readonly Slot[] slots;

    /// <summary>Reads all saved games.</summary>
    /// <param name="files">The player's files.</param>
    /// <param name="count">How many slots there are.</param>
    /// <param name="warnings">Gets the details when something goes wrong. Without it, the console does.</param>
    public SaveSlots(PlayerFiles files, int count, TextWriter? warnings = null)
    {
        slots = [.. Enumerable.Range(1, count).Select(number => new Slot(files, $"saves/slot-{number}.json", warnings))];
    }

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

    public SlotState GetState(int slot)
    {
        return slots[slot].State;
    }

    /// <summary>Gives the saved game of a slot, or null when it has none that can be read.</summary>
    public SavedGame? Get(int slot)
    {
        return slots[slot].Game;
    }

    /// <summary>Saves a game, in place of the one that was in the slot.</summary>
    /// <param name="slot">The slot, where 0 is the first one.</param>
    /// <param name="memory">What the game remembers.</param>
    /// <param name="place">Where the hero is.</param>
    /// <returns>The saved game. When it could not be written, it is still there until the game ends.</returns>
    public SavedGame Save(int slot, GameMemory memory, SavedPlace place)
    {
        int newestNumber = Newest is int newest ? slots[newest].Game!.Number : 0;
        SavedGame game = memory.Save(place, newestNumber + 1);
        slots[slot].Write(game);
        return game;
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
