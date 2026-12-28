// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Figures;
using Shvlchck.Graphics;
using Shvlchck.Scenes;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A girl walks over a market, seen from above. Beside the smith a scene begins, and both of them are there as large figures.</summary>
internal sealed class MarketGame : Game
{
    private const float UnitsPerSecond = 5f;
    private const float TalkingDistance = 1.5f;
    private const float FigureScale = 6f;
    private static readonly Vector2 SmithPlace = new(3f, 1f);

    private static readonly Dictionary<string, SceneCastMember> Cast = new()
    {
        ["girl"] = new("Girl", StageSpot.Left),
        ["smith"] = new("Smith", StageSpot.Right),
    };

    private readonly int stepsPerSecond;
    private readonly MarketFile market;
    private readonly Font measuringFont;
    private readonly Story story;
    private readonly FigureGroup people;

    /// <summary>What the game remembers. In a larger game it is in the saved game.</summary>
    private readonly HashSet<string> facts = [];
    private readonly GameData data;

    private Vector2 girlPlace;
    private Vector2 previousGirlPlace;

    // Null while nobody talks.
    private SceneReader? reader;

    private SpriteSheet? square;
    private ConversationPainter? boxPainter;
    private Dictionary<string, FigurePicture>? pictures;

    public MarketGame(GameStart start)
    {
        data = start.Data;
        stepsPerSecond = data.ReadGameFile().StepsPerSecond;
        market = data.Read("market.json", MarketFile.Format);
        measuringFont = Font.Load(data, market.Box.Font, graphics: null);

        FacesFile faces = data.Read("faces.json", FacesFile.Format);
        FigureMovementFile movement = data.Read("movement.json", FigureMovementFile.Format);
        FigureMember person = new() { Figure = MarketPerson.Figure, Room = 200f };
        Dictionary<string, FigureMember> members = new() { ["girl"] = person, ["smith"] = person };
        FigureStage stage = new() { Width = 1280f, UnitsPerPixel = FigureScale };
        people = new FigureGroup(members, faces, movement, stage, stepsPerSecond);

        StorySettings settings = new()
        {
            Cast = Cast,
            Looks = [new SceneLook(market.Box)],
            Faces = [.. faces.Feelings.Keys],
        };
        story = Story.Load(data, "story.json", settings, SceneFormat.Create(MarketJson.Default.SceneFile));
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        square = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
        boxPainter = new ConversationPainter(market.Box, Font.Load(data, market.Box.Font, devices.Graphics), devices.Graphics);

        Image girl = MarketPerson.Draw(clothes: new Color(0.8f, 0.35f, 0.3f), hair: new Color(0.45f, 0.25f, 0.15f));
        Image smith = MarketPerson.Draw(clothes: new Color(0.3f, 0.35f, 0.45f), hair: new Color(0.75f, 0.75f, 0.75f));
        pictures = new Dictionary<string, FigurePicture>
        {
            ["girl"] = new(MarketPerson.Figure, girl, devices.Graphics),
            ["smith"] = new(MarketPerson.Figure, smith, devices.Graphics),
        };
    }

    protected override void Update(StepTime time, InputState input)
    {
        previousGirlPlace = girlPlace;

        // Nobody walks while people talk.
        if (reader is not null)
        {
            StepScene(reader, input);
        }
        else
        {
            girlPlace += FindSteering(input) * UnitsPerSecond * time.StepSeconds;

            if (input.WasPressed("use") && Vector2.Distance(girlPlace, SmithPlace) < TalkingDistance)
            {
                BeginScene();
            }
        }
    }

    private static Vector2 FindSteering(InputState input)
    {
        return new Vector2(
            input.GetStrength("move-right") - input.GetStrength("move-left"), input.GetStrength("move-up") - input.GetStrength("move-down"));
    }

    private void BeginScene()
    {
        SceneReaderSettings settings = new()
        {
            Box = market.Box,
            Font = measuringFont,
            SelfReading = market.SelfReading,
            StepsPerSecond = stepsPerSecond,
        };
        reader = new SceneReader(StoryProgress.Begin(story, [.. facts]), settings, isNew: true);
    }

    private void StepScene(SceneReader scene, InputState input)
    {
        ConversationInput words = new(input.WasPressed("use"), input.WasPressed("move-up"), input.WasPressed("move-down"));
        scene.Step(new SceneInput(words, input.WasPressed("go-back") ? SceneCommand.GoBack : null));

        if (scene.Progress.Ending is not null)
        {
            facts.UnionWith(scene.Progress.Facts);
            reader = null;
            people.Jump([]);
            return;
        }

        ShowPeople(scene);
    }

    /// <summary>Gives the figures everything that the stage of the scene says. They walk, look and feel by themselves.</summary>
    private void ShowPeople(SceneReader scene)
    {
        Stage stage = scene.Stage;
        FigurePlace[] places =
        [
            .. stage.People.Select(person => new FigurePlace(
                person.Name, person.Spot == StageSpot.Left ? 250f : 1030f, stage.FindLook(person.Name), stage.FindFeeling(person.Name))),
        ];

        // Without a voice, the mouth moves with the letters. With one, take the MouthOpenness of its SpeechPlayer.
        float mouth = scene.Box.Text.IsComplete ? 0f : scene.Box.Text.LettersShown / 4 % 2;
        FigureSpeech speech = new(scene.Speaker, scene.Progress.Line?.Feeling, mouth);

        if (scene.HasJumped)
        {
            people.Jump(places, speech);
        }
        else
        {
            people.Step(places, speech);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.55f, 0.5f, 0.38f));
        DrawSquare(frame, SmithPlace, new Color(0.3f, 0.35f, 0.45f));
        DrawSquare(frame, Vector2.Lerp(previousGirlPlace, girlPlace, frame.Blend), new Color(0.8f, 0.35f, 0.3f));

        if (reader is null)
        {
            return;
        }

        DrawPeople(frame, reader.Stage);

        if (reader.IsBoxVisible)
        {
            boxPainter!.Draw(frame, reader.Box);
        }
    }

    private void DrawPeople(Frame frame, Stage stage)
    {
        // The figures keep their size in relation to the window.
        float scale = FigureScale * frame.ScreenSize.Height / 720f;

        foreach (ShownFigure figure in people.Figures)
        {
            float middle = people.FindPixel(figure, frame.ScreenSize.Width / scale, frame.Blend);
            Vector2 foot = new((frame.ScreenSize.Width / 2f) + (middle * scale), frame.ScreenSize.Height);
            float light = figure.Brightness.Get(frame.Blend);
            pictures![figure.Name].DrawOnScreen(frame, figure.Movement!, foot, scale, frame.Blend, new Color(light, light, light));

            if (MarketDirection.HasBucket(stage, figure.Name))
            {
                Vector2 bucket = foot + (new Vector2(18f, -40f) * scale);
                frame.DrawOnScreen(new Sprite(square!)
                {
                    Position = new Vector3(bucket, 0f), Size = new Vector2(10f * scale), Tint = new Color(0.4f, 0.3f, 0.2f),
                });
            }
        }
    }

    private void DrawSquare(Frame frame, Vector2 place, Color color)
    {
        frame.Draw(new Sprite(square!) { Position = new Vector3(place, 0f), Tint = color });
    }

    protected override void ReportState(GameState state)
    {
        state.Add("x", girlPlace.X);
        state.Add("hasBucket", facts.Contains("has-bucket"));

        if (reader is null)
        {
            return;
        }

        GameState scene = state.AddGroup("scene");
        scene.Add("stage", reader.Stage.Describe());
        scene.Add("smithFeels", people.Find("smith")?.Feeling);
        reader.Box.ReportState(scene);
    }
}
