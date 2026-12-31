// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Plans;
using Shvlchck.SavedGames;
using Shvlchck.Travel;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>How she came into the room in which she is.</summary>
internal enum Arrival
{
    /// <summary>A night has just begun.</summary>
    NewNight,

    /// <summary>A night has just begun because she was beaten in the one before.</summary>
    AfterBeaten,

    /// <summary>She came from the room before.</summary>
    WentOn,

    /// <summary>The saved night goes on.</summary>
    GoesOn,
}

/// <summary>
/// A night in the tunnels: she goes from room to room along the plan, until she is beaten or climbs a rope. It saves at the beginning of each room, and
/// never draws.
/// </summary>
internal sealed class NightRun
{
    private readonly Tunnels tunnels;
    private readonly FightFiles fight;
    private readonly NightSave save;
    private readonly RandomNumbers random;
    private readonly int stepsPerSecond;
    private AreaJourney? journey;

    /// <param name="tunnels">The rooms, and what makes the plans.</param>
    /// <param name="fight">What the files say about fights.</param>
    /// <param name="save">Where a night is saved.</param>
    /// <param name="random">Picks the number of a new night. What happens in it only comes from that number.</param>
    /// <param name="stepsPerSecond">How many steps the game plays in one second.</param>
    public NightRun(Tunnels tunnels, FightFiles fight, NightSave save, RandomNumbers random, int stepsPerSecond)
    {
        this.tunnels = tunnels;
        this.fight = fight;
        this.save = save;
        this.random = random;
        this.stepsPerSecond = stepsPerSecond;

        // This room is behind the title screen. Nothing is saved before she plays.
        SavedNight shown = FindSaved() ?? SavedNight.Begin(PickNumber());
        (Night, Plan, Visit) = Enter(shown, tunnels.MakePlan(shown.Number));
    }

    /// <summary>What is saved of the night, as it was when she came into this room.</summary>
    public SavedNight Night { get; private set; }

    /// <summary>The rooms of the night and the ways between them.</summary>
    public Plan Plan { get; private set; }

    /// <summary>Where she is in the plan.</summary>
    public PlanPlace Place => Plan.Places[Night.Place];

    /// <summary>What happens in the room.</summary>
    public RoomVisit Visit { get; private set; }

    public Arrival Arrival { get; private set; }

    /// <summary>What happened in the night up to now, with this room.</summary>
    public NightTally Tally => Night.Tally.Add(Visit);

    /// <summary>Whether she climbed the rope, so that the night is over.</summary>
    public bool IsOver { get; private set; }

    /// <summary>How much of the picture is covered on the way to another room, from 0 to 1.</summary>
    public float Cover => journey?.Cover ?? 0f;

    /// <summary>Finds the night that waits to go on, or null.</summary>
    public SavedNight? FindSaved()
    {
        return save.Read() is SavedNight saved && saved.Number <= tunnels.File.Nights && saved.Place < tunnels.MakePlan(saved.Number).Places.Count
            ? saved with
            {
                // The files can have changed since then.
                Health = Math.Clamp(saved.Health ?? fight.Fight.Heroine.Health, 1, fight.Fight.Heroine.Health),
                ToolNumber = Math.Clamp(saved.ToolNumber, 0, fight.Heroine.Tools.Count - 1),
            }
            : null;
    }

    /// <summary>Finds the place of a night in its plan.</summary>
    public PlanPlace FindPlace(SavedNight night)
    {
        return (night.Number == Plan.Number ? Plan : tunnels.MakePlan(night.Number)).Places[night.Place];
    }

    /// <summary>Begins a night that nobody has chosen.</summary>
    public void BeginNew()
    {
        Begin(PickNumber());
    }

    /// <summary>Begins a certain night in its first room.</summary>
    public void Begin(int number)
    {
        GoTo(SavedNight.Begin(number), Arrival.NewNight);
    }

    /// <summary>Goes on with the saved night at the beginning of the room, or begins a new one when there is none.</summary>
    public void GoOn()
    {
        if (FindSaved() is SavedNight saved)
        {
            GoTo(saved, Arrival.GoesOn);
        }
        else
        {
            BeginNew();
        }
    }

    /// <summary>Goes into any room, for tests and pictures of it. Nothing is saved.</summary>
    /// <param name="roomName">The name of the room.</param>
    /// <param name="isMirrored">Whether left and right change sides.</param>
    /// <param name="level">The level, counted from 0.</param>
    public void TryRoom(string roomName, bool isMirrored = false, int level = 0)
    {
        string kind = tunnels.PlanRooms[roomName].Kind;
        Plan plan = tunnels.MakePlan(1);
        PlanPlace place = plan.Places.FirstOrDefault(place => place.Level >= level && place.Kind == kind) ?? plan.Places.First(place => place.Level == level);
        PlanPlace[] places = [.. plan.Places];
        places[place.Number] = place with { Kind = kind, Room = roomName, IsMirrored = isMirrored };
        journey = null;
        IsOver = false;
        Arrival = Arrival.WentOn;
        (Night, Plan, Visit) = Enter(SavedNight.Begin(1) with { Place = place.Number }, plan with { Places = places });
    }

    /// <summary>Plays one step.</summary>
    /// <param name="wish">What the player wants.</param>
    public void Step(in RoomWish wish)
    {
        if (journey is not null)
        {
            StepJourney(journey);
            return;
        }

        if (IsOver)
        {
            return;
        }

        Visit.Step(wish);

        switch (Visit.End)
        {
            case VisitEnd.ClimbedRope:
                IsOver = true;
                save.Forget();
                break;

            case VisitEnd.Beaten or VisitEnd.WentOn:
                journey = new AreaJourney(new AreaExit { LeadsTo = Visit.Room.FileName, Place = Visit.End.ToString() }, tunnels.File.Fade, stepsPerSecond);
                break;
        }
    }

    /// <summary>The next room is made while nobody can see it.</summary>
    private void StepJourney(AreaJourney current)
    {
        current.Step();

        if (current.IsTimeToChangeArea)
        {
            if (Visit.End == VisitEnd.Beaten)
            {
                GoTo(SavedNight.Begin(PickNumber()), Arrival.AfterBeaten);
            }
            else
            {
                GoTo(Night.GoOn(Plan.Places[Place.LeadsTo[Visit.ChosenWay]].Number, Visit), Arrival.WentOn);
            }

            // Going to a room ends every journey, but this one still has to show it.
            journey = current;
        }

        if (current.IsOver)
        {
            journey = null;
        }
    }

    private void GoTo(SavedNight night, Arrival arrival)
    {
        journey = null;
        IsOver = false;
        Arrival = arrival;
        (Night, Plan, Visit) = Enter(night, night.Number == Plan.Number ? Plan : tunnels.MakePlan(night.Number));
        save.Write(Night, Place, Visit.Room);
    }

    /// <summary>What happens in a room comes from a seed of its own, so a long fight changes no other room, and a saved night goes on with the same one.</summary>
    private (SavedNight Night, Plan Plan, RoomVisit Visit) Enter(SavedNight night, Plan plan)
    {
        PlanPlace place = plan.Places[night.Place];
        Room room = tunnels.GetRoom(place);
        RoomVisit visit = new(
            room,
            tunnels.GetWaves(room, place.Level),
            fight,
            new RandomNumbers(plan.GetSeed(place.Number)),
            stepsPerSecond,
            new VisitBeginning(place.LeadsTo.Count, night.Health, night.ToolNumber));
        return (night, plan, visit);
    }

    /// <summary>A new night is never the one that has just ended.</summary>
    private int PickNumber()
    {
        int nights = tunnels.File.Nights;
        int number = random.NextInteger(1, nights);
        return number == Plan?.Number ? (number % nights) + 1 : number;
    }
}
