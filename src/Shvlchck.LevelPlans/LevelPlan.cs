// 261231_code
// 261231_documentation
using System.Globalization;
using System.Text;

namespace Shvlchck.LevelPlans;

/// <summary>A room that a plan can use.</summary>
/// <param name="Name">Its name, such as the one of its file.</param>
/// <param name="Kind">Its kind, which is one of <see cref="LevelPlanRules.Kinds"/>.</param>
/// <param name="Levels">On which levels it can be, counted from 1, or null for all.</param>
/// <param name="ExitCount">How many ways can lead out of it.</param>
public sealed record LevelPlanRoom(string Name, string Kind, IReadOnlyList<int>? Levels, int ExitCount)
{
    /// <summary>Finds out whether it can be on a level.</summary>
    /// <param name="level">The level, counted from 0.</param>
    /// <returns>Whether it can.</returns>
    public bool FitsLevel(int level)
    {
        return Levels?.Contains(level + 1) ?? true;
    }
}

/// <summary>One place of a plan, which is a room with a certain way there and certain ways on.</summary>
/// <param name="Number">Its number in the plan. It is also its place in <see cref="LevelPlan.Places"/>.</param>
/// <param name="Level">Its level, counted from 0.</param>
/// <param name="Row">Its row in the level, counted from 0.</param>
/// <param name="Column">Its place in the row from left to right, counted from 0.</param>
/// <param name="Kind">Its kind.</param>
/// <param name="Room">The name of its room.</param>
/// <param name="IsMirrored">Whether left and right of the room change sides.</param>
/// <param name="LeadsTo">The numbers of the places to which its ways lead, from left to right.</param>
public sealed record LevelPlanPlace(
    int Number, int Level, int Row, int Column, string Kind, string Room, bool IsMirrored, IReadOnlyList<int> LeadsTo);

/// <summary>Rooms and the ways between them. With the same rules and rooms, the same number always gives the same plan, on every computer.</summary>
/// <param name="Number">The number from which it was made.</param>
/// <param name="Places">All places. The first one is where it begins, and every way leads to a place farther back in this list.</param>
public sealed record LevelPlan(int Number, IReadOnlyList<LevelPlanPlace> Places)
{
    /// <summary>
    /// Each number has so many seeds: one for the plan, and one for what happens at each place. A seed has 32 bits, so the seeds repeat after 4,194,304
    /// numbers. That stays, because another way to count would change every saved plan.
    /// </summary>
    private const int SeedsOfEachNumber = 1024;

    private const int MostChoicesAtOnePlace = 2;

    /// <summary>Gives a seed for the chance at one place, so that whatever happens there changes no other place and not the plan.</summary>
    /// <param name="place">The number of the place.</param>
    /// <returns>The seed.</returns>
    public int GetSeed(int place)
    {
        return FindSeed(Number) + place + 1;
    }

    /// <summary>Gives a seed for what the player can choose at one place, so that neither a fight nor the way there changes the offer.</summary>
    /// <remarks>Each place has two of its own. The third one is the first of the next place, which nobody notices when it is used for something else.</remarks>
    /// <param name="place">The number of the place.</param>
    /// <param name="choice">Which choice it is at that place, counted from 0.</param>
    /// <returns>The seed.</returns>
    public int GetSeedOfChoice(int place, int choice)
    {
        return FindSeed(Number) + (SeedsOfEachNumber / 2) + (place * MostChoicesAtOnePlace) + choice;
    }

    /// <summary>Gives the seed with which the plan itself is made.</summary>
    internal static int FindSeed(int number)
    {
        return unchecked(number * SeedsOfEachNumber);
    }

    /// <summary>Writes the plan as text, with one line for each place, for tests and for looking at it.</summary>
    /// <returns>The text.</returns>
    public string Describe()
    {
        StringBuilder text = new();

        foreach (LevelPlanPlace place in Places)
        {
            text.Append(CultureInfo.InvariantCulture, $"{place.Number}: level {place.Level + 1}, row {place.Row + 1}, {place.Kind}, {place.Room}");
            text.Append(place.IsMirrored ? " mirrored" : "");
            text.Append(place.LeadsTo.Count == 0 ? ", the end" : $", leads to {string.Join(" ", place.LeadsTo)}");
            text.Append('\n');
        }

        return text.ToString();
    }
}
