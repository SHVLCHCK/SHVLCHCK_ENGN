// 261226_code
// 261226_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A bag with more things in it than fit on the screen. Choosing one takes it out.</summary>
internal sealed class BagGame : Game
{
    private readonly GameData data;
    private readonly ScrollingListStyle style;
    private readonly List<string> things = ["Lamp", "Rope", "Map", "Apple", "Whistle", "Old key"];
    private readonly ScrollingList list;
    private ScrollingListPainter? painter;

    public BagGame(GameStart start)
    {
        data = start.Data;
        style = data.Read("bag.json", BagFile.Format).List;
        list = new ScrollingList(style.VisibleLines, things.Count);
    }

    protected override void Load(GameDevices devices)
    {
        painter = new ScrollingListPainter(style, Font.Load(data, "fonts/plain.json", devices.Graphics), devices.Graphics);
    }

    protected override void Update(StepTime time, InputState input)
    {
        MenuInput menuInput = MenuInput.Read(input);

        if (menuInput.IsUpPressed || menuInput.IsDownPressed)
        {
            list.MoveBy(menuInput.IsDownPressed ? 1 : -1);
        }
        else if (menuInput.IsSelectPressed && list.Count > 0)
        {
            things.RemoveAt(list.Selected);
            list.SetCount(things.Count);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.12f, 0.14f, 0.2f));

        // All sizes are for a picture of 1280 by 720, which fits itself into every window.
        DesignFit fit = DesignFit.Create(designWidth: 1280f, designHeight: 720f, frame.ScreenSize);
        painter!.Draw(frame, list, fit, place: new Vector2(340f, 200f), width: 600f, getName: line => things[line]);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("things", things.Count);
        state.Add("selected", list.Count > 0 ? things[list.Selected] : null);
        state.Add("firstVisible", list.FirstVisible);
    }
}

/// <summary>The contents of <c>bag.json</c>.</summary>
internal sealed record BagFile
{
    public static DataFormat<BagFile> Format { get; } = new("bag", version: 1, "How the bag looks.", BagJson.Default.BagFile);

    [DataValue("The list of things.")]
    public required ScrollingListStyle List { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BagFile))]
internal sealed partial class BagJson : JsonSerializerContext;
