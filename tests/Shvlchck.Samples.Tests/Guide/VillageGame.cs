// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.SavedGames;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;
using Shvlchck.Travel;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Two areas seen from above, with a baker who talks, a dog that follows, and one saved game.</summary>
internal sealed class VillageGame : Game
{
    private const string BakerFile = "conversations/baker.json";
    private const float TalkingDistance = 1.5f;

    private readonly GameData data;
    private readonly int stepsPerSecond;
    private readonly VillageFile village;
    private readonly IReadOnlyDictionary<string, VillageArea> areas;
    private readonly IReadOnlyDictionary<string, ConversationFile> conversations;
    private readonly Font measuringFont;
    private readonly SaveSlots slots;
    private readonly GameMemory memory;

    private VillageVisit visit;

    // Null while nobody talks, and while she is not on her way to another area.
    private ConversationBox? talk;
    private AreaJourney? journey;

    private SpriteSheet? square;
    private ConversationPainter? talkPainter;

    public VillageGame(GameStart start)
    {
        data = start.Data;
        stepsPerSecond = data.ReadGameFile().StepsPerSecond;
        village = data.Read("village.json", VillageFile.Format);

        string[] areaFiles = ["areas/village.json", "areas/meadow.json"];
        areas = areaFiles.ToDictionary(fileName => fileName, fileName => new VillageArea(data, fileName));
        ExitCheck.ThrowIfWrong(data, areas.Values.Select(area => area.Links));
        conversations = ConversationFile.LoadAll(data, [BakerFile], village.Talk);

        // Without the graphics card a font can only measure, which is enough to split texts into lines.
        measuringFont = Font.Load(data, village.Talk.Font, graphics: null);

        slots = new SaveSlots(start.PlayerFiles, count: 1);
        SavedGame? saved = slots.GetGame(0);
        memory = saved is null ? new GameMemory() : new GameMemory(saved);
        visit = saved is null ? Arrive("areas/village.json", "start") : GoOn(saved);
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(width: 1, height: 1);
        pixel.SetPixel(0, 0, Color.White);
        square = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
        talkPainter = new ConversationPainter(
            village.Talk, Font.Load(data, village.Talk.Font, devices.Graphics), devices.Graphics);
    }

    protected override void Update(StepTime time, InputState input)
    {
        // Only one of these goes on in a step, so nothing happens to her while she talks or is between two areas.
        if (journey is not null)
        {
            StepJourney(journey);
        }
        else if (talk is not null)
        {
            StepTalk(talk, input);
        }
        else
        {
            StepWalk(input);
        }
    }

    private void StepWalk(InputState input)
    {
        Vector2 steering = new(
            input.GetStrength("move-right") - input.GetStrength("move-left"),
            input.GetStrength("move-up") - input.GetStrength("move-down"));

        if (visit.Step(steering, input.IsDown("walk-slowly")) is AreaExit exit)
        {
            journey = new AreaJourney(exit, village.Fade, stepsPerSecond);
        }
        else if (input.WasPressed("use") && IsBakerNear())
        {
            Conversation conversation = new(conversations[BakerFile], memory.HasFact, memory.AddFact);
            talk = new ConversationBox(conversation, village.Talk, measuringFont, stepsPerSecond);
        }
        else if (input.WasPressed("save"))
        {
            Save();
        }
    }

    private void StepTalk(ConversationBox box, InputState input)
    {
        box.Step(new ConversationInput(input.WasPressed("use"), input.WasPressed("move-up"), input.WasPressed("move-down")));

        if (box.IsOver)
        {
            talk = null;
        }
    }

    private void StepJourney(AreaJourney current)
    {
        current.Step();

        if (current.IsTimeToChangeArea)
        {
            visit = Arrive(current.Exit.LeadsTo, current.Exit.Place);
        }

        if (current.IsOver)
        {
            journey = null;
        }
    }

    private VillageVisit Arrive(string areaFile, string place)
    {
        VillageArea area = areas[areaFile];
        return new VillageVisit(area, area.FindPlace(place), village.Walk, stepsPerSecond);
    }

    private void Save()
    {
        Vector2 feet = visit.Walker.Feet;
        SavedPlace place = new(
            visit.Area.File.Name, visit.Area.FileName, feet.X, feet.Y, Direction: visit.Walker.Facing.ToString());
        slots.Save(0, memory, place);
    }

    /// <summary>Goes on where she saved. The game may have changed since then, so the area or the place may be gone.</summary>
    private VillageVisit GoOn(SavedGame saved)
    {
        if (!areas.TryGetValue(saved.AreaPath, out VillageArea? area))
        {
            return Arrive("areas/village.json", "start");
        }

        VillageVisit savedVisit = new(area, new Vector2(saved.X, saved.Y), village.Walk, stepsPerSecond);

        if (!savedVisit.Walker.IsFree)
        {
            return Arrive("areas/village.json", "start");
        }

        savedVisit.Walker.TurnTo(Enum.TryParse(saved.Direction, out Facing facing) ? facing.GetDirection() : Vector2.Zero);
        return savedVisit;
    }

    private bool IsBakerNear()
    {
        return FindBaker() is TileMark baker && Vector2.Distance(baker.BottomCenter, visit.Walker.Feet) < TalkingDistance;
    }

    private TileMark? FindBaker()
    {
        return visit.Area.Map.Marks.FirstOrDefault(mark => mark.Name == "baker");
    }

    protected override void Draw(Frame frame)
    {
        TileMap map = visit.Area.Map;
        frame.UseCamera(new Camera
        {
            ViewHeight = map.Rows,
            MinimumViewWidth = map.Columns,
            Target = new Vector3(map.Columns / 2f, map.Rows / 2f, 0f),
        });
        frame.Clear(new Color(0.35f, 0.55f, 0.3f));
        DrawWalls(frame, map);

        if (FindBaker() is TileMark baker)
        {
            DrawPerson(frame, baker.BottomCenter, new Color(0.95f, 0.9f, 0.8f), height: 1f);
        }

        DrawPerson(frame, FindPlaceBetweenSteps(visit.Dog, frame.Blend), new Color(0.45f, 0.3f, 0.2f), height: 0.5f);
        DrawPerson(frame, FindPlaceBetweenSteps(visit.Walker, frame.Blend), new Color(0.9f, 0.4f, 0.3f), height: 1f);

        if (journey is not null)
        {
            ScreenSize screen = frame.ScreenSize;
            Vector2 size = new(screen.Width, screen.Height);
            frame.DrawOnScreen(new Sprite(square!)
            {
                Position = new Vector3(size / 2f, 0f),
                Size = size,
                Tint = village.Fade.Color with { Alpha = journey.Cover },
            });
        }

        if (talk is not null)
        {
            talkPainter!.Draw(frame, talk);
        }
    }

    private void DrawWalls(Frame frame, TileMap map)
    {
        for (int column = 0; column < map.Columns; column++)
        {
            for (int row = 0; row < map.Rows; row++)
            {
                if (map.GetShape(column, row) == TileShape.Solid)
                {
                    Vector3 middle = new(column + 0.5f, row + 0.5f, 0f);
                    frame.Draw(new Sprite(square!) { Position = middle, Tint = new Color(0.25f, 0.3f, 0.35f) });
                }
            }
        }
    }

    private static Vector2 FindPlaceBetweenSteps(Walker walker, float blend)
    {
        return Vector2.Lerp(walker.PreviousFeet, walker.Feet, blend);
    }

    private void DrawPerson(Frame frame, Vector2 feet, Color color, float height)
    {
        frame.Draw(new Sprite(square!)
        {
            Position = new Vector3(feet.X, feet.Y + (height / 2f), 0f),
            Size = new Vector2(0.6f, height),
            Tint = color,
        });
    }

    protected override void ReportState(GameState state)
    {
        state.Add("area", visit.Area.File.Name);
        state.Add("x", visit.Walker.Feet.X);
        state.Add("y", visit.Walker.Feet.Y);
        state.Add("dogX", visit.Dog.Feet.X);
        state.Add("dogY", visit.Dog.Feet.Y);
        state.Add("isTraveling", journey is not null);
        talk?.ReportState(state.AddGroup("talk"));
    }
}
