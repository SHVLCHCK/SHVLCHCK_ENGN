// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.SavedGames;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>What the frame of the game gives to a corner with a story.</summary>
/// <param name="Saved">The saved game of the story.</param>
/// <param name="FindQuestSentenceMistake">Says what is wrong with a sentence on the page with the quests, or null.</param>
internal sealed record StoryTools(Story Saved, Func<string, string?> FindQuestSentenceMistake);

/// <summary>
/// The one saved game of the lane: the facts, what the heroine carries, and where she stands. The frame tells it which places were won,
/// and the lane does the rest. The corners know nothing about it.
/// </summary>
internal sealed class Story
{
    private const int Slot = 0;

    private readonly SaveSlots slots;

    public Story(PlayerFiles files)
    {
        slots = new SaveSlots(files, count: 1);
        SavedGame? saved = slots.GetGame(Slot);
        Memory = saved is null ? new GameMemory() : new GameMemory(saved);
        Place = saved is { AreaPath.Length: > 0 }
            ? new SavedPlace(saved.Title, saved.AreaPath, saved.X, saved.Y, saved.Direction)
            : null;
    }

    public GameMemory Memory { get; private set; }

    /// <summary>Where the heroine was last, or null when she has not been anywhere yet.</summary>
    public SavedPlace? Place { get; private set; }

    public PlayerFileProblem Problem => slots.Problem;

    /// <summary>Gives the fact that says that a corner was won.</summary>
    public static string GetWonFact(string corner)
    {
        return "won-" + corner;
    }

    /// <summary>Remembers where she is, with everything else.</summary>
    public void Keep(SavedPlace place)
    {
        Place = place;
        Save();
    }

    /// <summary>Remembers that a corner was won, once.</summary>
    public void Win(string corner)
    {
        if (!Memory.HasFact(GetWonFact(corner)))
        {
            Memory.AddFact(GetWonFact(corner));
            Save();
        }
    }

    public void StartAgain()
    {
        Memory = new GameMemory();
        Place = null;
        Save();
    }

    private void Save()
    {
        // Before she has been in the lane, there is no place to remember, which an empty area says.
        slots.Save(Slot, Memory, Place ?? new SavedPlace("The lane", "", 0f, 0f, ""));
    }
}
