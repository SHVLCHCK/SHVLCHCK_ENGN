// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Numbers;
using Shvlchck.Games.ActionRoguelite.Plans;
using Shvlchck.Games.ActionRoguelite.Story;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.SavedGames;
using Shvlchck.TileMaps;
using Shvlchck.Travel;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>How she came into the room in which she is.</summary>
internal enum Arrival
{
    /// <summary>A night has just begun.</summary>
    NewNight,

    /// <summary>She came from the room before.</summary>
    WentOn,

    /// <summary>The saved night goes on.</summary>
    GoesOn,
}

/// <summary>
/// A night in the tunnels: she goes from room to room along the plan, until she is beaten or climbs a rope. It saves at the beginning of each room, and
/// never draws.
/// </summary>
internal sealed class NightRun : IBagHolder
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

    /// <summary>Whether the night is over, because she climbed the rope or was beaten.</summary>
    public bool IsOver { get; private set; }

    /// <summary>Whether it ended because she was beaten.</summary>
    public bool WasBeaten { get; private set; }

    /// <summary>The lost thing that she found last in this room, or null.</summary>
    public string? FoundLost { get; private set; }

    /// <summary>What the game says about it. It is made once, so that writing it makes no new text in each frame.</summary>
    public string? FoundWords { get; private set; }

    /// <summary>What is saved. The village shares it, so that neither writes over what the other one saved.</summary>
    public NightSave Save => save;

    /// <summary>What the village gives and costs.</summary>
    public VillageRules VillageRules => fight.Village;

    public FightFiles Files => Visit.Files;

    public bool CanPutDown => true;

    /// <summary>How many bricks she brought home when she climbed the rope.</summary>
    public int BroughtHome { get; private set; }

    /// <summary>What she can choose from now, or null. Nothing goes on until <see cref="Choose"/>.</summary>
    public UpgradeChoice? Choice { get; private set; }

    /// <summary>What is in her bag and what she wears.</summary>
    public Belongings Belongings => Visit.Belongings;

    /// <summary>Whether she can open the bag now. It never stops a fight.</summary>
    public bool CanOpenBag => Choice is null && !IsOver && journey is null && Visit.IsWon && Visit.End == VisitEnd.None;

    /// <summary>The storage chest stands in the village, so it is never here.</summary>
    public bool IsChestHere => false;

    /// <summary>How often she has each upgrade.</summary>
    public IReadOnlyDictionary<string, int> Upgrades { get; private set; } = new Dictionary<string, int>();

    /// <summary>How many hearts she has room for.</summary>
    public int MostHealth => Visit.Heroine.MostHealth;

    /// <summary>How many hearts she has.</summary>
    public int Health => Visit.Heroine.IsBeaten ? 0 : Visit.Heroine.Health;

    /// <summary>How many bricks are in her bag.</summary>
    public int Bricks => Belongings.Bricks;

    /// <summary>How many bricks are at home, from all nights before.</summary>
    public int KeptBricks => save.KeptBricks;

    /// <summary>How much of the picture is covered on the way to another room, from 0 to 1.</summary>
    public float Cover => journey?.Cover ?? 0f;

    /// <summary>Finds the night that waits to go on, or null.</summary>
    public SavedNight? FindSaved()
    {
        return save.Read(fight) is SavedNight saved && saved.Number <= tunnels.File.Nights && saved.Place < tunnels.MakePlan(saved.Number).Places.Count
            ? saved with
            {
                // The files can have changed since then.
                Health = saved.Health is int health ? Math.Clamp(health, 1, FindMostHealth(saved)) : null,
                Upgrades = LimitUpgrades(saved.Upgrades),
            }
            : null;
    }

    /// <summary>Takes one of the upgrades that she can choose from. It counts at once, and new hearts come full.</summary>
    /// <param name="number">Which one, counted from 0.</param>
    /// <exception cref="InvalidOperationException">Thrown when there is nothing to choose.</exception>
    public void Choose(int number)
    {
        UpgradeChoice choice = Choice ?? throw new InvalidOperationException("There is nothing to choose now.");
        Upgrades = UpgradeOffers.AddOne(Upgrades, choice.Names[number]);
        Choice = null;
        int before = Visit.Heroine.MostHealth;
        CountWorn();
        Visit.Heroine.Heal(Math.Max(Visit.Heroine.MostHealth - before, 0));
    }

    public MoveAnswer PutDown(SquarePlace square)
    {
        return Visit.PutDown(square);
    }

    public (bool Ate, CarryingNews News) TryEat()
    {
        bool ate = Visit.Eat();
        return (ate, Visit.News);
    }

    /// <summary>Whether she can have three other upgrades now.</summary>
    public bool CanSwap => Choice is not null && Night.Swapped < fight.Village.CountSwaps(save.ReadVillage());

    /// <summary>Offers three others in place of the ones that she can choose from, once for each swap of the night.</summary>
    public void Swap()
    {
        if (!CanSwap)
        {
            return;
        }

        UpgradeChoice choice = Choice!;
        Night = Night with { Swapped = Night.Swapped + 1 };
        const int FirstSwapSeed = 3;
        int seed = Plan.GetSeedOfChoice(Place.Number, FirstSwapSeed + (choice.IsFromChest ? 1 : 0));
        IReadOnlyList<string> names = offers.Choose(
            Upgrades, Visit.Tool.Name, Visit.JarName, seed, Belongings.ListSources(), leftOut: choice.Names);

        if (names.Count > 0)
        {
            Choice = choice with { Names = names };
        }
    }

    /// <summary>
    /// Lets what she wears count. Call it after she put something on or took it off. New hearts come empty, or she could heal by changing her hat.
    /// </summary>
    public void CountWorn()
    {
        Visit.Change(UpgradeMath.Apply(fight, Upgrades, Belongings.ListSources()));
    }

    /// <summary>Finds what one more of an upgrade would change now.</summary>
    public IReadOnlyList<UpgradeStep> FindChanges(string upgrade)
    {
        return offers.FindChanges(upgrade, Upgrades, Belongings.ListSources());
    }

    /// <summary>Works out all her numbers as they would be if she wore another thing.</summary>
    /// <param name="instead">The other thing, or null for what she wears now.</param>
    public IReadOnlyDictionary<string, NumberResult> CountNumbers(string? instead = null)
    {
        return UpgradeMath.CountNumbers(fight.Upgrades, Upgrades, Belongings.ListSources(with: instead));
    }

    /// <summary>Works out all her numbers as they would be if she did not wear one of her things.</summary>
    public IReadOnlyDictionary<string, NumberResult> CountNumbersWithout(string thing)
    {
        return UpgradeMath.CountNumbers(fight.Upgrades, Upgrades, Belongings.ListSources(without: thing));
    }

    /// <summary>How many hearts she always has, without upgrades and things.</summary>
    public int BaseHearts => fight.Fight.Heroine.Health;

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
        GiveUp();
        VillageState village = save.ReadVillage();
        Belongings belongings = new(fight.Carrying, save.ReadThings(fight.Carrying), fight.Village.CountBagSquares(village));

        for (int cake = 0; cake < fight.Village.CountCakes(village); cake++)
        {
            ThingStack stack = new(CarryingRules.Cake);

            if (belongings.Grids.Add(Belongings.Bag, stack) != MoveAnswer.Done)
            {
                belongings.Grids.Add(Belongings.Chest, stack);
            }
        }

        GoTo(SavedNight.Begin(number, belongings.Grids.List()), Arrival.NewNight);
    }

    /// <summary>Gives up the saved night, which costs as much as being beaten in it.</summary>
    public void GiveUp()
    {
        if (FindSaved() is SavedNight givenUp)
        {
            save.CountNight(NightOutcome.Beaten, givenUp.Tally.Lost > 0);
            LoseHalf(new Belongings(fight.Carrying, givenUp.Things, CountBagSquares()));
        }
    }

    private int CountBagSquares()
    {
        return fight.Village.CountBagSquares(save.ReadVillage());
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

    /// <summary>Says whether there is such a room.</summary>
    public bool HasRoom(string roomName)
    {
        return tunnels.PlanRooms.ContainsKey(roomName);
    }

    /// <summary>Goes into any room, for tests and pictures of it. Nothing is saved.</summary>
    /// <param name="roomName">The name of the room.</param>
    /// <param name="isMirrored">Whether left and right change sides.</param>
    /// <param name="level">The level, counted from 0.</param>
    /// <param name="like">What she has with her, or null for every tool and jar.</param>
    public void TryRoom(string roomName, bool isMirrored = false, int level = 0, SavedNight? like = null)
    {
        string kind = tunnels.PlanRooms[roomName].Kind;
        Plan plan = tunnels.MakePlan(1);
        PlanPlace place = plan.Places.FirstOrDefault(place => place.Level >= level && place.Kind == kind) ?? plan.Places.First(place => place.Level == level);
        PlanPlace[] places = [.. plan.Places];
        places[place.Number] = place with { Kind = kind, Room = roomName, IsMirrored = isMirrored };
        journey = null;
        IsOver = false;
        WasBeaten = false;
        Arrival = Arrival.WentOn;
        SavedNight night = like ?? SavedNight.Begin(1);
        (Night, Plan, Visit) = Enter(night with { Place = place.Number, Things = night.Things ?? fight.Carrying.ListEverything() }, plan with { Places = places });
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

        (int tool, int jar, bool hadJar) = (Visit.ToolNumber, Visit.JarNumber, Belongings.HasJar);
        Visit.Step(wish);

        if ((tool, jar, hadJar) != (Visit.ToolNumber, Visit.JarNumber, Belongings.HasJar))
        {
            CountWorn();
        }

        if (Visit.HasJustFoundThing && Place.Kind == RoomKinds.Treasure)
        {
            GiveFromChest();
        }
        else if (Visit.HasJustFoundThing && Place.Kind == RoomKinds.Lost)
        {
            BringLostHome();
        }

        Choice = FindChoice();

        switch (Visit.End)
        {
            case VisitEnd.ClimbedRope:
                IsOver = true;
                BroughtHome = Bricks + Belongings.Grids.Count(Belongings.Chest, CarryingRules.Brick);
                Belongings.Grids.Remove(Belongings.Chest, CarryingRules.Brick, Belongings.Grids.Count(Belongings.Chest, CarryingRules.Brick));
                save.CountNight(Visit.Hall?.IsOver == true ? NightOutcome.Won : NightOutcome.ClimbedUp, Tally.Lost > 0);
                TakeHome(Belongings, BroughtHome);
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
                BroughtHome = (Belongings.Bricks + 1) / 2;
                save.CountNight(NightOutcome.Beaten, Tally.Lost > 0);
                LoseHalf(Belongings);
                IsOver = true;
                WasBeaten = true;
                journey = null;
                return;
            }

            GoTo(Night.GoOn(Plan.Places[Place.LeadsTo[Visit.ChosenWay]].Number, Visit, Health, Upgrades), Arrival.WentOn);

            // Going to a room ends every journey, but this one still has to show it.
            journey = current;
        }

        if (current.IsOver)
        {
            journey = null;
        }
    }

    /// <summary>Ends a night that did not go well. The larger half of the bricks in the bag stays hers, and everything else.</summary>
    private void LoseHalf(Belongings belongings)
    {
        TakeHome(belongings, (belongings.Bricks + 1) / 2);
    }

    /// <summary>Takes all bricks out of the bag, and brings some of them home.</summary>
    private void TakeHome(Belongings belongings, int bricks)
    {
        belongings.Grids.Remove(Belongings.Bag, CarryingRules.Brick, belongings.Bricks);
        save.Forget(bricks, belongings.Grids.List());
    }

    /// <summary>What she finds below is hers at once, so being beaten cannot take it away.</summary>
    private void BringLostHome()
    {
        VillageState village = save.ReadVillage();

        if (fight.Village.FindNextLost(village) is VillageBuilding lost)
        {
            village.BringHome(lost.Name);
            save.WriteVillage(village);
            FoundLost = lost.Name;
            FoundWords = fight.Village.File.Texts.Found.Replace("{name}", lost.Lost, StringComparison.Ordinal);
            return;
        }

        FoundLost = "";
        FoundWords = fight.Village.File.Texts.AllHome;
        Visit.Ground.Lay(new ThingStack(CarryingRules.Brick, fight.Village.File.BricksWhenAllAreHome), Visit.Feet);
    }

    /// <summary>A treasure chest holds something to wear that she does not have. Once she has everything, there are honey cakes in it.</summary>
    private void GiveFromChest()
    {
        const int NumberOfThing = 2;
        VillageState village = save.ReadVillage();
        string[] missing =
        [
            .. fight.Carrying.Wearables.Where(thing =>
                !Belongings.Has(thing) && !fight.Village.IsStillToBuild(village, thing) && Visit.Ground.All.All(lying => lying.Stack.Thing != thing)),
        ];
        ThingStack gift = missing.Length > 0
            ? new ThingStack(missing[new RandomNumbers(Plan.GetSeedOfChoice(Place.Number, NumberOfThing)).NextInteger(0, missing.Length - 1)])
            : new ThingStack(CarryingRules.Cake, fight.Carrying.Inventory.CakesInChest);
        Visit.Ground.Lay(gift, Visit.Feet);
    }

    /// <summary>Lays a honey cake beside her where she comes into a resting place.</summary>
    private void LayCakes(RoomVisit visit)
    {
        const float FromTiles = 1.4f;
        const int Directions = 8;

        for (int direction = 0; direction < Directions; direction++)
        {
            Vector2 place = visit.Feet + Vector2.Transform(Vector2.UnitX * FromTiles, Matrix3x2.CreateRotation(MathF.Tau * direction / Directions));

            if (visit.Map.IsLineFree(visit.Feet, place) && visit.Map.GetShape((int)place.X, (int)place.Y) == TileShape.Empty)
            {
                visit.Ground.Lay(new ThingStack(CarryingRules.Cake, fight.Carrying.Inventory.CakesAtRest), place);
                return;
            }
        }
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
        IReadOnlyList<string> names = offers.Choose(Upgrades, Visit.Tool.Name, Visit.JarName, seed, Belongings.ListSources());
        return names.Count > 0 ? new UpgradeChoice(names, isFromChest) : null;
    }

    private IReadOnlyDictionary<string, int> LimitUpgrades(IReadOnlyDictionary<string, int> upgrades)
    {
        return upgrades.ToDictionary(upgrade => upgrade.Key, upgrade => Math.Min(upgrade.Value, fight.Upgrades.Upgrades[upgrade.Key].Most));
    }

    private int FindMostHealth(SavedNight night)
    {
        IReadOnlyList<NumberSource> worn = new Belongings(fight.Carrying, night.Things, CountBagSquares()).ListSources();
        return UpgradeMath.Apply(fight, LimitUpgrades(night.Upgrades), worn).Fight.Heroine.Health;
    }

    private void GoTo(SavedNight night, Arrival arrival)
    {
        journey = null;
        IsOver = false;
        WasBeaten = false;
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
        FoundLost = null;
        hasOfferedAfterFight = false;
        hasOfferedInChest = false;
        Upgrades = night.Upgrades;
        Belongings belongings = new(fight.Carrying, night.Things, CountBagSquares());
        RoomVisit visit = new(
            room,
            tunnels.GetWaves(room, place.Level),
            UpgradeMath.Apply(fight, Upgrades, belongings.ListSources()),
            new RandomNumbers(plan.GetSeed(place.Number)),
            stepsPerSecond,
            new VisitBeginning(place.LeadsTo.Count, night.Health, belongings));

        if (place.Kind == RoomKinds.Rest && fight.Carrying.Inventory.CakesAtRest > 0)
        {
            LayCakes(visit);
        }

        return (night with { Things = belongings.Grids.List() }, plan, visit);
    }

    /// <summary>A new night is never the one that has just ended.</summary>
    private int PickNumber()
    {
        int nights = tunnels.File.Nights;
        int number = random.NextInteger(1, nights);
        return number == Plan?.Number ? (number % nights) + 1 : number;
    }
}
