// 261230_code
// 261230_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Music;
using Shvlchck.Records;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A walk past a bear, as fast as possible. The music changes near the bear, and the best times are kept.</summary>
internal sealed class BearGame : Game
{
    private const float Start = -6f;
    private const float Goal = 6f;
    private const float BearPlace = 0f;

    private readonly GameData data;
    private readonly MenuStyle style;
    private readonly ResultsScreen screen;
    private readonly GameRecords records;
    private MenuPainter? painter;
    private SpriteSheet? white;
    private GameMusic? music;
    private ResultsMenu? page;
    private float walker = Start;
    private int steps;

    public BearGame(GameStart start)
    {
        data = start.Data;
        style = data.Read("keys.json", KeysFile.Format).Style;
        screen = data.Read(ResultsPageFile.FileName, ResultsPageFile.Format).Page;
        records = GameRecords.Load(data, "records.json", new SafePlayerFiles(start.PlayerFiles), ["walks"]);
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
        painter = new MenuPainter(style, Font.Load(data, style.Font, devices.Graphics), devices.Graphics);

        GameMusicNames names = new() { Moods = ["bearNear"], Tunes = ["arrived"] };
        music = GameMusic.Load(data, "music.json", devices.Mixer, stepsPerSecond: 60, names);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (page is null)
        {
            Walk(time, input);
        }
        else if (page.Step(input).IsLeaving)
        {
            (page, walker, steps) = (null, Start, 0);
        }

        music!.SetMood("bearNear", MathF.Abs(walker - BearPlace) < 2f);
        music.Step(screen: page is null ? MusicScreen.Playing : MusicScreen.Menu);
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.18f, 0.49f, 0.36f));
        frame.Draw(new Sprite(white!) { Position = new Vector3(BearPlace, 1.5f, 0f), Size = new Vector2(2f), Tint = new Color(0.4f, 0.25f, 0.15f) });
        frame.Draw(new Sprite(white!) { Position = new Vector3(walker, -1f, 0f), Size = new Vector2(0.8f) });

        if (page is not null)
        {
            painter!.Draw(frame, page);
        }
    }

    protected override void ReportState(GameState state)
    {
        music?.ReportState(state.AddGroup("music"));
        page?.ReportState(state);
        records.ReportState(state.AddGroup("records"));
    }

    private void Walk(StepTime time, InputState input)
    {
        steps++;
        walker += input.GetStrength("menu-right") * 4f * time.StepSeconds;

        if (walker >= Goal)
        {
            music!.Play("arrived");
            page = KeepResult((double)steps / time.StepsPerSecond);
        }
    }

    private ResultsMenu KeepResult(double seconds)
    {
        int? place = records.Offer("walks", seconds);
        ResultLine[] lines = [.. records.GetResults("walks").Select(result => new ResultLine(records.Format("walks", result.Value)))];
        ResultsList list = new("Past the bear", lines);
        return ResultsMenu.AfterGame(screen, style, list, records.Format("walks", seconds), place);
    }
}

/// <summary>The contents of <c>results-page.json</c>. A game with menus has the page in its <c>menus.json</c>.</summary>
internal sealed record ResultsPageFile
{
    public const string FileName = "results-page.json";

    public static DataFormat<ResultsPageFile> Format { get; } = new(
        "results-page", version: 1, "The page with the best results.", ResultsPageJson.Default.ResultsPageFile);

    [DataValue("The page.")]
    public required ResultsScreen Page { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ResultsPageFile))]
internal sealed partial class ResultsPageJson : JsonSerializerContext;
