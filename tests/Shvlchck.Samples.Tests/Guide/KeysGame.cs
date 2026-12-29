// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A game with one action, whose key the player can choose.</summary>
internal sealed class KeysGame : Game
{
    private readonly GameData data;
    private readonly KeysFile keys;
    private readonly ChosenControls controls;
    private readonly ControlsKeeper keeper;
    private MenuPainter? painter;
    private Font? font;

    // Null while the game is played.
    private ControlsMenu? page;

    public KeysGame(GameStart start)
    {
        data = start.Data;
        keys = data.Read("keys.json", KeysFile.Format);
        controls = start.Controls;
        keeper = new ControlsKeeper(new SafePlayerFiles(start.PlayerFiles), controls, keys.Page);
    }

    public int Jumps { get; private set; }

    protected override void Load(GameDevices devices)
    {
        font = Font.Load(data, keys.Style.Font, devices.Graphics);
        painter = new MenuPainter(keys.Style, font, devices.Graphics);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (page is not null)
        {
            page = page.Step(time, input).IsLeaving ? null : page;
        }
        else if (input.WasPressed("pause"))
        {
            page = new ControlsMenu(keeper, keys.Style);
        }
        else if (input.WasPressed("jump"))
        {
            Jumps++;
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.18f, 0.49f, 0.36f));

        if (page is not null)
        {
            painter!.Draw(frame, page);
            return;
        }

        string help = keys.Help.Replace("{jump}", controls.GetName("jump", font!.CanDraw), StringComparison.Ordinal);
        painter!.Write(frame, help, keys.Style.Note, keys.Style.DesignWidth / 2f, 60f);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("jumps", Jumps);
        page?.ReportState(state);
    }
}

/// <summary>The contents of <c>keys.json</c>.</summary>
internal sealed record KeysFile
{
    public static DataFormat<KeysFile> Format { get; } = new(
        "keys", version: 1, "The page for keys and buttons.", KeysFileJson.Default.KeysFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue("The page for keys and buttons.")]
    public required ControlsScreen Page { get; init; }

    [DataValue("The help line. {jump} becomes the name of the key or button.")]
    public required string Help { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(KeysFile))]
internal sealed partial class KeysFileJson : JsonSerializerContext;
