// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Physics;
using Shvlchck.Roads;

namespace Shvlchck.Races;

/// <summary>A race of a player against computer drivers: the countdown, the places and the finish.</summary>
/// <remarks>
/// Put the ground and the walls into a physics world, create the race, and call <see cref="Step"/> once in each step of the game. It moves
/// all cars and the world.<br/>
/// The same settings, seed and controls give the same race. It draws nothing and plays no sound.
/// </remarks>
public sealed class Race
{
    private readonly RaceSettings settings;
    private readonly PhysicsWorld world;
    private readonly Racer[] racers;

    /// <summary>The racers from the first place to the last.</summary>
    private readonly Racer[] order;

    /// <summary>Filled again for each driver, so that a step makes no garbage.</summary>
    private readonly SeenCar[] seenCars;

    private float secondsSinceWinner;
    private bool isOver;

    /// <summary>Creates a race, and puts its cars at the start.</summary>
    /// <param name="settings">The rules and the drivers, such as from <see cref="RaceSettings.Load"/>.</param>
    /// <param name="level">The name of one of the <see cref="RaceSettings.Levels"/>.</param>
    /// <param name="track">The track.</param>
    /// <param name="car">How the cars drive. All have the same one.</param>
    /// <param name="world">The world with the ground, the walls and the gravity. The race moves it.</param>
    /// <param name="random">Where the small differences between the laps of a driver come from.</param>
    /// <exception cref="ArgumentException">Thrown when there is no such level, or a value makes no sense.</exception>
    public Race(RaceSettings settings, string level, RaceTrack track, CarSettings car, PhysicsWorld world, RandomNumbers random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(random);
        settings.ThrowIfWrong();
        this.settings = settings;
        this.world = world;
        Track = track;
        RaceRules rules = settings.Rules;
        DriverLevel chosen = settings.GetLevel(level);
        SpeedPlan plan = new(track, chosen);

        // When a computer drives the player's car, it is as good as the level and does not wait.
        RaceDriver forPlayer = new() { Name = rules.PlayerName, Side = 0f, Pace = 1f };
        Player = CreateRacer(forPlayer, chosen with { StartDelay = 0f }, isPlayer: true);
        racers = [Player, .. settings.Drivers.Select(driver => CreateRacer(driver, chosen, isPlayer: false))];
        List<Racer> atStart = [.. racers.Skip(1)];
        atStart.Insert(rules.PlayerStartPlace - 1, Player);
        order = [.. atStart];
        seenCars = new SeenCar[racers.Length];
        SecondsUntilStart = rules.CountdownSeconds;

        for (int index = 0; index < order.Length; index++)
        {
            order[index].PutAt(GetStartPlace(index));
        }

        Racer CreateRacer(RaceDriver driver, DriverLevel abilities, bool isPlayer)
        {
            ComputerDriver computer = new(track, driver, abilities, plan, settings.Habits, random);
            return new Racer(driver.Name, isPlayer, new Car(car, world), computer, track, rules.Laps);
        }
    }

    /// <summary>Gets the track.</summary>
    public RaceTrack Track { get; }

    /// <summary>Gets all racers: the player, and then the drivers in the order of the data file.</summary>
    public IReadOnlyList<Racer> Racers => racers;

    /// <summary>Gets the player's car.</summary>
    public Racer Player { get; }

    /// <summary>Gets the racers from the first place to the last.</summary>
    public IReadOnlyList<Racer> Order => order;

    /// <summary>Gets how many laps the race has.</summary>
    public int LapCount => settings.Rules.Laps;

    /// <summary>Gets how long the countdown still takes. Below 0, it says how long ago the start was.</summary>
    public float SecondsUntilStart { get; private set; }

    /// <summary>Gets where the race is between its countdown and its end.</summary>
    public RaceState State => isOver ? RaceState.Over : SecondsUntilStart > 0f ? RaceState.Countdown : RaceState.Running;

    /// <summary>
    /// Gets or sets whether a computer drives the player's car too, such as for a demonstration or a test. After the finish it always does.
    /// </summary>
    public bool IsPlayerDrivenByComputer { get; set; }

    /// <summary>Gives the place of a racer, from 1 for the first.</summary>
    /// <param name="racer">One of the <see cref="Racers"/>.</param>
    public int GetPlaceOf(Racer racer)
    {
        return Array.IndexOf(order, racer) + 1;
    }

    /// <summary>Goes on by one step of the game: the drivers decide, the cars and the world move, and the places change.</summary>
    /// <param name="playerControls">What the player does. In the countdown, only the steering wheel moves.</param>
    /// <param name="stepSeconds">How long the step is.</param>
    public void Step(in CarControls playerControls, float stepSeconds)
    {
        NumberCheck.ThrowIfNotAboveZero(stepSeconds, nameof(stepSeconds));
        RaceState stateBefore = State;

        // All decide before the first one moves, so nobody has an advantage.
        foreach (Racer racer in racers)
        {
            racer.Controls = stateBefore == RaceState.Countdown
                ? new CarControls(0f, 0f, racer.IsPlayer ? playerControls.Steering : 0f)
                : IsDrivenByComputer(racer) ? Decide(racer, stepSeconds) : playerControls;
        }

        Move(stepSeconds);

        if (stateBefore != RaceState.Countdown)
        {
            foreach (Racer racer in racers)
            {
                racer.Look(stepSeconds);
            }
        }

        if (stateBefore == RaceState.Running)
        {
            SortByPlace();
            LookForTheEnd(stepSeconds);
        }

        HelpRacers();
        SecondsUntilStart -= stepSeconds;
    }

    /// <summary>
    /// Puts a car back on the road where it left it, such as when the player asks for it. When another car is there, it goes farther back. The
    /// clock goes on. In the countdown, nothing happens.
    /// </summary>
    /// <param name="racer">One of the <see cref="Racers"/>.</param>
    public void PutBack(Racer racer)
    {
        ArgumentNullException.ThrowIfNull(racer);

        if (State == RaceState.Countdown)
        {
            return;
        }

        float distance = racer.Run.ReturnDistance ?? Track.LineDistance - settings.Rules.StartDistance;

        for (int tries = 0; tries < racers.Length * 2 && !IsFree(distance, racer); tries++)
        {
            distance -= settings.Rules.PutBackGap;
        }

        racer.PutAt(Track.GetStandingPlace(distance));
        racer.Run.Clock.Return();
    }

    /// <summary>Goes on where another race is now. Use it to try out changed settings while the game runs.</summary>
    /// <param name="other">The race to go on from.</param>
    /// <returns>Whether it could. It needs the same road, checkpoints and names of racers, and otherwise this race begins at its start.</returns>
    public bool TryContinueFrom(Race other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (!Track.Checkpoints.SequenceEqual(other.Track.Checkpoints)
            || !Track.Line.Places.SequenceEqual(other.Track.Line.Places)
            || !racers.Select(racer => racer.Name).SequenceEqual(other.racers.Select(racer => racer.Name)))
        {
            return false;
        }

        (SecondsUntilStart, secondsSinceWinner, isOver) = (other.SecondsUntilStart, other.secondsSinceWinner, other.isOver);
        IsPlayerDrivenByComputer = other.IsPlayerDrivenByComputer;

        for (int index = 0; index < racers.Length; index++)
        {
            racers[index].ContinueFrom(other.racers[index]);
            order[index] = racers[Array.IndexOf(other.racers, other.order[index])];
        }

        return true;
    }

    /// <summary>Writes down where everybody is, for the state report of the game.</summary>
    /// <param name="state">The group to write into, such as <c>state.AddGroup("race")</c>.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("state", State.ToString());
        state.Add("secondsUntilStart", MathF.Max(SecondsUntilStart, 0f));
        state.Add("laps", LapCount);
        state.Add("place", GetPlaceOf(Player));
        state.AddList("order", order, static (group, racer) =>
        {
            group.Add("name", racer.Name);
            group.Add("lap", racer.Laps.Clock.LapNumber);
            group.Add("progress", racer.Laps.Progress);
            group.Add("speed", racer.Car.ForwardSpeed);
            group.Add("isOnRoad", racer.PlaceOnRoad.IsOnRoad);
            group.Add("putBackCount", racer.PutBackCount);

            if (racer.FinishSeconds is double seconds)
            {
                group.Add("finishSeconds", seconds);
            }
        });
    }

    private bool IsDrivenByComputer(Racer racer)
    {
        return !racer.IsPlayer || IsPlayerDrivenByComputer || racer.HasFinished || isOver;
    }

    private CarControls Decide(Racer racer, float seconds)
    {
        float hurry = racer.HasFinished || isOver ? settings.Habits.SpeedAfterFinish
            : racer.IsPlayer ? 1f
            : settings.CatchUp?.GetFactor(racer.Laps.Progress - Player.Laps.Progress) ?? 1f;
        return racer.Driver.Decide(racer.Car, racer.Run, LookAround(racer), hurry, seconds);
    }

    /// <summary>Finds where the others are, compared with a racer. On a road that goes around, each is at most half a round away.</summary>
    private ReadOnlySpan<SeenCar> LookAround(Racer racer)
    {
        RoadLine line = Track.Line;
        int count = 0;

        foreach (Racer other in racers)
        {
            if (other != racer)
            {
                RoadPosition place = other.PlaceOnRoad;
                float ahead = line.GetWayAhead(racer.PlaceOnRoad.Place.Distance, place.Place.Distance);
                float speed = FlatWays.GetShare(other.Car.Body.Velocity, place.Place.Forward);
                seenCars[count] = new SeenCar(ahead > line.Length / 2f ? ahead - line.Length : ahead, place.ToRight, speed);
                count++;
            }
        }

        return seenCars.AsSpan(0, count);
    }

    private void Move(float seconds)
    {
        float smallStep = seconds / settings.Rules.SmallSteps;

        foreach (Racer racer in racers)
        {
            racer.Car.BeginStep();
            racer.Hits.Clear();
        }

        for (int step = 0; step < settings.Rules.SmallSteps; step++)
        {
            foreach (Racer racer in racers)
            {
                racer.Car.Drive(racer.Controls, smallStep);
            }

            world.Step(smallStep);

            foreach (Racer racer in racers)
            {
                racer.Hits.Add(racer.Car.Body.Contacts);
            }
        }
    }

    /// <summary>
    /// Moves each racer forward past those that it has overtaken. Two that are exactly beside each other keep their places.
    /// </summary>
    private void SortByPlace()
    {
        for (int index = 1; index < order.Length; index++)
        {
            for (int place = index; place > 0 && IsAhead(order[place], order[place - 1]); place--)
            {
                (order[place], order[place - 1]) = (order[place - 1], order[place]);
            }
        }
    }

    private static bool IsAhead(Racer racer, Racer other)
    {
        return racer.HasFinished || other.HasFinished
            ? (racer.FinishSeconds ?? double.PositiveInfinity) < (other.FinishSeconds ?? double.PositiveInfinity)
            : racer.Laps.Progress > other.Laps.Progress;
    }

    private void LookForTheEnd(float seconds)
    {
        if (order[0].HasFinished)
        {
            secondsSinceWinner += seconds;
            isOver = order[^1].HasFinished || secondsSinceWinner > (settings.Rules.SecondsAfterWinner ?? float.PositiveInfinity);
        }
    }

    /// <summary>Puts back every car that fell out of the world, and each whose computer driver cannot get on.</summary>
    private void HelpRacers()
    {
        float lowest = Track.Land.LowestHeight - settings.Rules.FallDepth;

        foreach (Racer racer in racers)
        {
            if (racer.Car.Body.Position.Y < lowest || (IsDrivenByComputer(racer) && racer.Driver.HasGivenUp))
            {
                PutBack(racer);
            }
        }
    }

    /// <summary>The cars stand in two rows, on the left and on the right.</summary>
    private StandingPlace GetStartPlace(int index)
    {
        RaceRules rules = settings.Rules;
        float side = index % 2 == 0 ? -rules.StartSide : rules.StartSide;
        return Track.GetStandingPlace(Track.LineDistance - rules.StartDistance - (index * rules.StartGap), side);
    }

    private bool IsFree(float distance, Racer racer)
    {
        Vector3 place = Track.Line.GetPlace(distance).Center;

        foreach (Racer other in racers)
        {
            if (other != racer && FlatWays.GetLength(other.Car.Body.Position - place) < settings.Rules.PutBackGap)
            {
                return false;
            }
        }

        return true;
    }
}
