// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Village;

namespace Shvlchck.Games.ActionRoguelite.Story;

/// <summary>Chooses the pages that are due in the village. Every set of pages comes only once.</summary>
/// <param name="story">The pages.</param>
/// <param name="rules">What the village is.</param>
/// <param name="save">Where it is kept what was read.</param>
internal sealed class Storyteller(StoryFile story, VillageRules rules, NightSave save)
{
    private const string BeginningRead = "said-beginning";
    private const string EndingRead = "said-ending";
    private const string NightLetters = "story-night-letters";
    private const string NightOfLetter = "story-letter-night";
    private const string BuildingLetters = "story-building-letters";

    /// <summary>Gives the pages that are due when she comes into the village or something has risen, or null when there are none.</summary>
    /// <param name="village">What stands.</param>
    public StoryReading? FindDue(VillageState village)
    {
        if (!save.HasStory(BeginningRead))
        {
            bool isNew = save.Nights == 0 && save.KeptBricks == 0 && village.Home.Count == 0;
            save.AddStory(BeginningRead);

            // A village that was played before this story came has no use for a beginning.
            if (isNew)
            {
                return new StoryReading(story.Beginning);
            }
        }

        if (village.IsTheEnd(rules) && !save.HasStory(EndingRead))
        {
            save.AddStory(EndingRead);
            return new StoryReading(story.Ending);
        }

        return FindLetter(village);
    }

    private StoryReading? FindLetter(VillageState village)
    {
        int built = village.Levels.Values.Sum();
        int read = save.GetStoryNumber(BuildingLetters);

        if (built > read && read < story.LettersWhileBuilding.Count)
        {
            save.SetStoryNumber(BuildingLetters, read + 1);
            return new StoryReading([story.LettersWhileBuilding[read]]);
        }

        read = save.GetStoryNumber(NightLetters);

        // One letter for each night, however long she stays up.
        if (save.Nights > save.GetStoryNumber(NightOfLetter) && read < story.LettersAfterNights.Count)
        {
            save.SetStoryNumber(NightOfLetter, save.Nights);
            save.SetStoryNumber(NightLetters, read + 1);
            return new StoryReading([story.LettersAfterNights[read]]);
        }

        return null;
    }
}
