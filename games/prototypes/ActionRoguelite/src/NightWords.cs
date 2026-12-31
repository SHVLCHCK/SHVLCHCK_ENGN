// 261231_code
// 261231_documentation
using System.Globalization;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.Games.ActionRoguelite.Plans;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>Chooses what the game says while playing, and puts the numbers of a night into its texts.</summary>
/// <param name="look">The texts.</param>
/// <param name="bagLook">The texts about things.</param>
internal sealed class NightWords(NightLookFile look, BagLookFile bagLook)
{
    /// <summary>Puts the numbers of a night into a text.</summary>
    /// <param name="text">The text, with names in braces.</param>
    /// <param name="place">Where she is.</param>
    /// <param name="number">The number of the night.</param>
    /// <param name="tally">What happened in it.</param>
    public string Fill(string text, PlanPlace place, int number, in NightTally tally)
    {
        return text
            .Replace("{place}", FindPlace(place), StringComparison.Ordinal)
            .Replace("{night}", Write(number), StringComparison.Ordinal)
            .Replace("{level}", Write(place.Level + 1), StringComparison.Ordinal)
            .Replace("{room}", Write(place.Row + 1), StringComparison.Ordinal)
            .Replace("{beaten}", Write(tally.Beaten), StringComparison.Ordinal)
            .Replace("{treasures}", Write(tally.Treasures), StringComparison.Ordinal)
            .Replace("{lost}", Write(tally.Lost), StringComparison.Ordinal)
            .Replace("{visitors}", Write(tally.Visitors), StringComparison.Ordinal)
            .Replace("{walls}", Write(tally.Walls), StringComparison.Ordinal);
    }

    /// <summary>Finds the text for the line at the top. The hall is below all levels, so its numbers would mean nothing.</summary>
    public string FindPlace(PlanPlace place)
    {
        return place.Kind == RoomKinds.Hall ? look.Texts.PlaceInHall : look.Texts.Place;
    }

    /// <summary>Finds what the game says now. The most urgent comes first, such as a button that can be pressed.</summary>
    /// <returns>A text with names in braces, or null when there is nothing to say.</returns>
    public string? Find(NightRun run)
    {
        RoomVisit visit = run.Visit;
        NightTexts texts = look.Texts;

        if (visit.IsAtRope)
        {
            return texts.AtRope;
        }

        if (visit.News.Kind != CarryingNewsKind.None && visit.SecondsSinceNews < bagLook.NewsSeconds)
        {
            return bagLook.GetText(visit.News.Kind);
        }

        if (visit.Ways.AreOpen && visit.IsWon && visit.Ways.FindNear(visit.Feet, look.Ways.NameWithinTiles) is int way)
        {
            return look.Signs[run.Plan.Places[run.Place.LeadsTo[way]].Kind].Name;
        }

        if (visit.HasFoundThing && visit.SecondsSinceFound < texts.Seconds)
        {
            return FindTextOfThing(run);
        }

        if (run.Place.Kind == RoomKinds.Rest)
        {
            return texts.Resting;
        }

        if (run.Place.Kind == RoomKinds.Hall)
        {
            return FindTextOfHall(visit);
        }

        if (visit.Waves is not null && visit.Ways.AreOpen && visit.IsWon && visit.SecondsSinceWon < texts.Seconds)
        {
            return texts.WaysOpen;
        }

        return visit.Seconds < texts.Seconds ? FindGreeting(run.Arrival) : null;
    }

    /// <summary>The bell is named until it has dazed him for the first time in each visit. After that she knows.</summary>
    private string? FindTextOfHall(RoomVisit visit)
    {
        LandlordFight hall = visit.Hall!;
        return hall.IsOver ? look.Texts.HallWon
            : hall.IsDazed && hall.DazedCount == 1 ? look.Texts.Dazed
            : visit.Seconds < look.Texts.Seconds ? look.Texts.InHall
            : hall.CanBeDazed && hall.DazedCount == 0 ? look.Texts.AtBell
            : null;
    }

    private string? FindGreeting(Arrival arrival)
    {
        return arrival switch
        {
            Arrival.NewNight => look.Texts.NewNight,
            Arrival.GoesOn => look.Texts.GoesOn,
            _ => null,
        };
    }

    /// <summary>The same visitor of the same night always says the same.</summary>
    private string? FindTextOfThing(NightRun run)
    {
        return run.Place.Kind switch
        {
            RoomKinds.Treasure => look.Texts.Treasure,
            RoomKinds.Lost => run.FoundWords ?? look.Texts.Lost,
            RoomKinds.Visitor => look.Texts.Visitor[(int)((uint)run.Plan.GetSeed(run.Place.Number) % look.Texts.Visitor.Count)],
            _ => null,
        };
    }

    private static string Write(int number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }
}
