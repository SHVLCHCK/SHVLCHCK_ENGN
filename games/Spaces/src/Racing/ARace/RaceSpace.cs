// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Cars;
using Shvlchck.ChaseCameras;
using Shvlchck.Core;
using Shvlchck.Courses;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Physics;
using Shvlchck.Placeholders;
using Shvlchck.Races;
using Shvlchck.RaceViews;
using Shvlchck.Records;
using Shvlchck.Roads;
using Shvlchck.Roadsides;
using Shvlchck.SavedGames;

namespace Shvlchck.Games.Spaces.Racing.ARace;

/// <summary>The blue block car of the player races against red ones. Whoever wins gets better opponents in the next race.</summary>
internal sealed class RaceSpace : ISpace, IDisposable
{
    /// <summary>The names of the lists in <c>placeholder_records.json</c>.</summary>
    private const string RacesList = "races";
    private const string LapsList = "laps";

    private readonly SpaceTools tools;
    private readonly RaceFile file;
    private readonly RaceSettings settings;
    private readonly CarSettings carSettings;
    private readonly RoadWorld roads;
    private readonly RaceTrack track;
    private readonly IReadOnlyList<StandingThing> things;
    private readonly Surface[] surfaces;
    private readonly Mesh landShape;
    private readonly Mesh startLine;
    private readonly GameRecords records;
    private readonly MenuStyle style;
    private readonly Font font;
    private readonly MenuPainter painter;
    private readonly TrackMap map;
    private readonly SpeedDial dial;
    private readonly RaceSigns signs;
    private readonly Sound countSound;
    private readonly Sound lapSound;
    private readonly Sound hitSound;
    private PhysicsWorld world;
    private ChaseCamera camera;
    private ResultsMenu? results;
    private int level;

    public RaceSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = RaceFile.Load(tools.Data);
        settings = RaceSettings.Load(tools.Data, RaceFile.RaceFileName);
        carSettings = CarSettings.Load(tools.Data, RaceFile.CarFileName);
        records = GameRecords.Load(tools.Data, RaceFile.RecordsFileName, new SafePlayerFiles(tools.PlayerFiles), [RacesList, LapsList]);
        countSound = Sound.Load(tools.Data, file.CountSound);
        lapSound = Sound.Load(tools.Data, file.LapSound);
        hitSound = Sound.Load(tools.Data, file.HitSound);

        roads = new RoadWorld(tools.Worlds, file.Surfaces, file.DarkPieces, carSettings, file.Wheels, tools.Blocks.Look.Mark);
        Land land = RoadBuilder.Build(file.Road, file.Building);
        track = new RaceTrack(land, file.Track, surface => file.Surfaces[surface].Feel.Friction);
        things = RoadsidePlanner.Place(file.Roadside, file.Road, land);
        surfaces = [roads.CreateSurface(land.Ground), roads.CreateSurface(land.Walls.Concat(RoadsidePlanner.CreateSolidParts(file.Roadside, things)))];
        landShape = roads.CreatePicture(land);
        startLine = tools.Graphics.CreateMesh(StartLine.CreateMesh(track, tools.Blocks.Look.Mark, file.Wheels));

        style = tools.Data.Read(MenusFile.FileName, MenusFile.Format).Style;
        font = Font.Load(tools.Data, style.Font, tools.Graphics);
        painter = new MenuPainter(style, font, tools.Graphics);
        map = new TrackMap(track, file.Map, tools.Graphics);
        dial = new SpeedDial(file.Dial, font, tools.Graphics);
        signs = new RaceSigns(file.Signs, font);
        (world, Race, camera) = BeginRace();
    }

    public Race Race { get; private set; }

    public string Level => settings.Levels[level].Name;

    public bool AreResultsOpen => results is not null;

    public bool KeepsAllKeys => AreResultsOpen;

    public string TopText => AreResultsOpen ? "" : file.TopText.Fill(("level", Level));

    public string HelpText => AreResultsOpen ? "" : Race.Player.HasFinished ? file.FinishedText : file.HelpText;

    public void Step(InputState input)
    {
        if (results is null)
        {
            StepRace(input);
        }
        else if (results.Step(input).IsLeaving)
        {
            results = null;
            (world, Race, camera) = BeginRace();
        }
    }

    public void Draw(Frame frame, float blend)
    {
        float moment = AreResultsOpen ? 1f : blend;
        frame.UseCamera(camera.GetCamera(moment));
        tools.Worlds.UseDaylight(frame);
        frame.Draw(new MeshInstance(landShape, tools.Worlds.White));
        frame.Draw(new MeshInstance(startLine, tools.Worlds.White));

        foreach (StandingThing thing in things)
        {
            Vector3 size = new(thing.Width, thing.Height, thing.Depth);
            tools.Worlds.DrawBox(frame, thing.Foot + (Vector3.UnitY * thing.Height / 2f), size, file.ThingColors[thing.Kind], thing.Rotation);
        }

        foreach (Racer racer in Race.Racers)
        {
            roads.DrawCar(frame, racer.Car, GetColor(racer), moment);
        }

        if (results is null)
        {
            map.Draw(frame);
            map.DrawRacers(frame, Race, GetColor);
            dial.Draw(frame, Race.Player.Car.ForwardSpeed, Race.Player.Car.Gear);
            signs.Draw(frame, Race);
        }
        else
        {
            painter.Draw(frame, results);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("level", Level);
        state.Add("speed", Race.Player.Car.ForwardSpeed);
        state.Add("message", RaceSigns.GetMessage(file.Signs, Race));
        Race.ReportState(state.AddGroup("race"));
        Race.Player.Laps.Clock.ReportState(state.AddGroup("clock"));
        results?.ReportState(state.AddGroup("page"));
        records.ReportState(state);
    }

    public void Dispose()
    {
        map.Dispose();
        dial.Dispose();
        font.Dispose();
        landShape.Dispose();
        startLine.Dispose();
    }

    /// <summary>Each race has a world of its own, because a car stays in its world.</summary>
    private (PhysicsWorld World, Race Race, ChaseCamera Camera) BeginRace()
    {
        PhysicsWorld newWorld = RoadWorld.CreateWorld(file.Gravity, surfaces);
        Race race = new(settings, Level, track, carSettings, newWorld, tools.Random);
        return (newWorld, race, new ChaseCamera(file.Camera, race.Player.Car.Body.Position, race.Player.Car.Forward));
    }

    private void StepRace(InputState input)
    {
        float seconds = 1f / tools.StepsPerSecond;
        Racer player = Race.Player;
        int putBackBefore = player.PutBackCount;
        float countdownBefore = Race.SecondsUntilStart;
        Race.Step(CarControls.Read(input, "move-up", "move-down", "move-left", "move-right"), seconds);

        if (input.WasPressed("use") && !player.HasFinished)
        {
            Race.PutBack(player);
        }

        if (player.PutBackCount != putBackBefore)
        {
            camera.JumpTo(player.Car.Body.Position, player.Car.Forward);
        }

        camera.Follow(player.Car.Body.Position, player.Car.Forward, player.Car.Body.Velocity, world, seconds);
        PlaySounds(player, countdownBefore);

        if (Race.State == RaceState.Over || (player.HasFinished && input.WasPressed("use")))
        {
            OpenResults(player);
        }
    }

    private void PlaySounds(Racer player, float countdownBefore)
    {
        bool isNewNumber = MathF.Ceiling(Race.SecondsUntilStart) != MathF.Ceiling(countdownBefore);

        if (isNewNumber && Race.SecondsUntilStart > 0f)
        {
            tools.Mixer.PlayEffect(countSound);
        }

        if ((isNewNumber && countdownBefore > 0f && Race.SecondsUntilStart <= 0f) || player.Laps.Clock.Events.HasFlag(CourseEvents.Lap))
        {
            tools.Mixer.PlayEffect(lapSound);
        }

        if (MathF.Max(player.Hits.Get(HitKind.Wall).Strength, player.Hits.Get(HitKind.OtherBody).Strength) > file.SoftestHit)
        {
            tools.Mixer.PlayEffect(hitSound);
        }
    }

    /// <summary>Keeps the player's times, and shows them with the places. The next race is harder after a victory.</summary>
    private void OpenResults(Racer player)
    {
        int place = Race.GetPlaceOf(player);
        List<int?> newLaps = [.. player.Laps.Clock.LapTimes.Select(lap => records.Offer(LapsList, lap))];
        int? newRace = player.FinishSeconds is double time ? records.Offer(RacesList, time) : null;
        ResultsList thisRace = new(
            file.ThisRaceName,
            [.. Race.Order.Select(racer => new ResultLine(racer.FinishSeconds is double seconds ? Format(seconds) : file.NoTimeText, racer.Name))]);
        ResultsScreen page = file.ResultsPage with
        {
            Heading = file.ResultsPage.Heading.Fill(("place", place), ("cars", Race.Racers.Count)),
        };
        results = new ResultsMenu(
            page, style, [thisRace, CreateList(file.BestRacesName, RacesList, newRace), CreateList(file.BestLapsName, LapsList, newLaps.Min())]);

        if (place == 1 && player.HasFinished)
        {
            level = Math.Min(level + 1, settings.Levels.Count - 1);
        }
    }

    private ResultsList CreateList(string name, string list, int? newPlace)
    {
        return new ResultsList(
            name,
            [.. records.GetResults(list).Select((result, index) => new ResultLine(Format(result.Value), index == newPlace ? file.NewTimeText : null))]);
    }

    private string Format(double seconds)
    {
        return records.Format(RacesList, seconds);
    }

    private Color GetColor(Racer racer)
    {
        return racer.IsPlayer ? tools.Blocks.Look.Player : tools.Blocks.Look.Enemy;
    }
}
