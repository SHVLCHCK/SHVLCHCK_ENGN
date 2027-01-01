// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.PaintedPlaces;
using Shvlchck.Tips;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A painted hill with a house. Whoever opens the door makes it night, and two tips say how.</summary>
internal sealed class HillGame : Game
{
    private const float WalkPixelsPerSecond = 120f;
    private const float MostAside = 200f;
    private readonly PaintedPlaceSet places;
    private readonly PlaceShow show;
    private readonly FirstTimeTips tips;
    private PlacePainter? painter;
    private SpriteSheet? white;
    private float placeBefore;
    private float place;

    public HillGame(GameStart start)
    {
        int stepsPerSecond = start.Data.ReadGameFile().StepsPerSecond;
        places = PaintedPlaceSet.Load(start.Data, "places.json");
        show = new PlaceShow(places, stepsPerSecond);
        show.GoTo("hill-by-day");

        tips = FirstTimeTips.Load(start.Data, "tips.json", new SafePlayerFiles(start.PlayerFiles), stepsPerSecond, ["door", "walk"]);
    }

    protected override void Load(GameDevices devices)
    {
        painter = new PlacePainter(places, devices.Graphics);
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
    }

    protected override void Update(StepTime time, InputState input)
    {
        float way = input.GetStrength("move-right") - input.GetStrength("move-left");
        placeBefore = place;
        place = Math.Clamp(place + (way * WalkPixelsPerSecond * time.StepSeconds), -MostAside, MostAside);

        string? near = show.FindThingNear(place, reach: 20f);
        string? used = input.WasPressed("menu-click") ? show.FindThing(input.MousePosition, input.ScreenSize)
            : input.WasPressed("menu-select") ? near
            : null;

        if (used == "door")
        {
            tips.Close();
            show.GoTo(show.Goal == "hill-by-day" ? "hill-at-night" : "hill-by-day");
        }

        show.Step(aside: place / MostAside);

        if (near == "door")
        {
            tips.Need("door");
        }

        tips.Need("walk");
        tips.Step();
    }

    protected override void Draw(Frame frame)
    {
        painter!.Draw(frame, show, frame.Blend);

        // The same light falls on whoever is drawn now.
        Vector2 feet = show.FindFeet(float.Lerp(placeBefore, place, frame.Blend), frame.Blend);
        frame.Draw(new Sprite(white!)
        {
            Position = new Vector3(feet + new Vector2(0f, 45f), 0f),
            Size = new Vector2(45f, 90f),
            Tint = new Color(0.85f, 0.3f, 0.2f),
            Layer = PlacePainter.PeopleLayer,
        });
    }

    protected override void ReportState(GameState state)
    {
        state.Add("place", show.Name);
        state.Add("things", string.Join(", ", show.Things));
        state.Add("player", place);
        tips.ReportState(state.AddGroup("tips"));
    }
}
