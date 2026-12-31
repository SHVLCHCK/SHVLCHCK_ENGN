// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Upgrades;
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
    private readonly UpgradeOffers offers;
    private AreaJourney? journey;
    private bool hasOfferedAfterFight;
    private bool hasOfferedInChest;
    private FightFiles withUpgrades;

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
        offers = new UpgradeOffers(fight.Upgrades);
        withUpgrades = fight;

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

    /// <summary>What she can choose from now, or null. Nothing goes on until <see cref="Choose"/>.</summary>
    public UpgradeChoice? Choice { get; private set; }

    /// <summary>How often she has each upgrade. One that she has just chosen shows in her moves from the next room on.</summary>
    public IReadOnlyDictionary<string, int> Upgrades { get; private set; } = new Dictionary<string, int>();

    /// <summary>How many hearts she has room for, with those of an upgrade that she has just chosen.</summary>
    public int MostHealth => withUpgrades.Fight.Heroine.Health;

    /// <summary>How many hearts she has. New ones come full.</summary>
    public int Health => Visit.Heroine.IsBeaten ? 0 : Math.Clamp(Visit.Heroine.Health + MostHealth - Visit.Heroine.MostHealth, 1, MostHealth);

    /// <summary>How many bricks she carries.</summary>
    public int Bricks => Night.Bricks + Visit.BrickCount;

    /// <summary>How many bricks are at home, from all nights before.</summary>
    public int KeptBricks => save.KeptBricks;

    /// <summary>How much of the picture is covered on the way to another room, from 0 to 1.</summary>
    public float Cover => journey?.Cover ?? 0f;

    /// <summary>Finds the night that waits to go on, or null.</summary>
    public SavedNight? FindSaved()
    {
        return save.Read(fight.Upgrades.Upgrades.Keys) is SavedNight saved && saved.Number <= tunnels.File.Nights && saved.Place < tunnels.MakePlan(saved.Number).Places.Count
            ? saved with
            {
                // The files can have changed since then.
                Health = saved.Health is int health ? Math.Clamp(health, 1, FindMostHealth(saved)) : null,
                ToolNumber = Math.Clamp(saved.ToolNumber, 0, fight.Heroine.Tools.Count - 1),
                JarNumber = Math.Clamp(saved.JarNumber, 0, fight.Heroine.Jars.Count - 1),
                Upgrades = LimitUpgrades(saved.Upgrades),
            }
            : null;
    }

    /// <summary>Takes one of the upgrades that she can choose from.</summary>
    /// <param name="number">Which one, counted from 0.</param>
    /// <exception cref="InvalidOperationException">Thrown when there is nothing to choose.</exception>
    public void Choose(int number)
    {
        UpgradeChoice choice = Choice ?? throw new InvalidOperationException("There is nothing to choose now.");
        Upgrades = UpgradeOffers.AddOne(Upgrades, choice.Names[number]);
        withUpgrades = UpgradeMath.Apply(fight, Upgrades);
        Choice = null;
    }

    /// <summary>Finds what one more of an upgrade would change now.</summary>
    public IReadOnlyList<UpgradeStep> FindChanges(string upgrade)
    {
        return offers.FindChanges(upgrade, Upgrades);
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

    /// <summary>Begins a certain night in its first room. A saved night that she gives up costs as much as being beaten in it.</summary>
    public void Begin(int number)
    {
        if (FindSaved() is SavedNight givenUp)
        {
            save.Forget(FindHalf(givenUp.Bricks));
        }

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
    /// <param name="like">What she has with her, or null for nothing.</param>
    public void TryRoom(string roomName, bool isMirrored = false, int level = 0, SavedNight? like = null)
    {
        string kind = tunnels.PlanRooms[roomName].Kind;
        Plan plan = tunnels.MakePlan(1);
        PlanPlace place = plan.Places.FirstOrDefault(place => place.Level >= level && place.Kind == kind) ?? plan.Places.First(place => place.Level == level);
        PlanPlace[] places = [.. plan.Places];
        places[place.Number] = place with { Kind = kind, Room = roomName, IsMirrored = isMirrored };
        journey = null;
        IsOver = false;
        Arrival = Arrival.WentOn;
        (Night, Plan, Visit) = Enter((like ?? SavedNight.Begin(1)) with { Place = place.Number }, plan with { Places = places });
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

        if (IsOver || Choice is not null)
        {
            return;
        }

        Visit.Step(wish);
        Choice = FindChoice();

        switch (Visit.End)
        {
            case VisitEnd.ClimbedRope:
                IsOver = true;
                save.Forget(Bricks);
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
                save.Forget(FindHalf(Bricks));
                GoTo(SavedNight.Begin(PickNumber()), Arrival.AfterBeaten);
            }
            else
            {
                GoTo(Night.GoOn(Plan.Places[Place.LeadsTo[Visit.ChosenWay]].Number, Visit, Health, Upgrades), Arrival.WentOn);
            }

            // Going to a room ends every journey, but this one still has to show it.
            journey = current;
        }

        if (current.IsOver)
        {
            journey = null;
        }
    }

    /// <summary>The larger half stays hers.</summary>
    private static int FindHalf(int bricks)
    {
        return (bricks + 1) / 2;
    }

    /// <summary>After a won fight she chooses, and once more at a chest. An empty offer is left out.</summary>
    private UpgradeChoice? FindChoice()
    {
        if (!Visit.IsWon || Visit.End != VisitEnd.None)
        {
            return null;
        }

        if (Visit.Waves is not null && !hasOfferedAfterFight)
        {
            hasOfferedAfterFight = Visit.SecondsSinceWon >= fight.Upgrades.SecondsUntilChoice;
            return hasOfferedAfterFight ? Offer(isFromChest: false) : null;
        }

        if (Visit.HasFoundThing && Place.Kind == RoomKinds.Treasure && !hasOfferedInChest)
        {
            hasOfferedInChest = true;
            return Offer(isFromChest: true);
        }

        return null;
    }

    private UpgradeChoice? Offer(bool isFromChest)
    {
        int seed = Plan.GetSeedOfChoice(Place.Number, isFromChest ? 1 : 0);
        IReadOnlyList<string> names = offers.Choose(Upgrades, Visit.Tool.Name, Visit.Jar.Name, seed);
        return names.Count > 0 ? new UpgradeChoice(names, isFromChest) : null;
    }

    private IReadOnlyDictionary<string, int> LimitUpgrades(IReadOnlyDictionary<string, int> upgrades)
    {
        return upgrades.ToDictionary(upgrade => upgrade.Key, upgrade => Math.Min(upgrade.Value, fight.Upgrades.Upgrades[upgrade.Key].Most));
    }

    private int FindMostHealth(SavedNight night)
    {
        return UpgradeMath.Apply(fight, LimitUpgrades(night.Upgrades)).Fight.Heroine.Health;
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
        Choice = null;
        hasOfferedAfterFight = false;
        hasOfferedInChest = false;
        Upgrades = night.Upgrades;
        withUpgrades = UpgradeMath.Apply(fight, Upgrades);
        RoomVisit visit = new(
            room,
            tunnels.GetWaves(room, place.Level),
            withUpgrades,
            new RandomNumbers(plan.GetSeed(place.Number)),
            stepsPerSecond,
            new VisitBeginning(place.LeadsTo.Count, night.Health, night.ToolNumber, night.JarNumber));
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
