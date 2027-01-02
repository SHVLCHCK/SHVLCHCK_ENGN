// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A farm from pictures of the library: a house, a villager, and a fence with gates that joins by itself.</summary>
internal sealed class FarmGame(GameStart start) : Game
{
    private readonly FarmFile farm = start.Data.Read("farm.json", FarmFile.Format);
    private readonly MapOrder order = new();
    private TileMap? map;
    private MapGround? ground;
    private MapPeople? people;

    protected override void Load(GameDevices devices)
    {
        int stepsPerSecond = start.Data.ReadGameFile().StepsPerSecond;
        map = TileMap.Load(start.Data, "farm.json", farm.Map);
        ground = MapGround.Load(start.Data, "ground.json", map, devices.Graphics);

        MapPerson[] who = [.. map.Marks.Where(mark => farm.People.ContainsKey(mark.Name)).Select(mark => new MapPerson(mark.Name, mark))];
        people = new MapPeople(start.Data, who, farm.People, "farm.json", devices.Graphics, stepsPerSecond, feetAboveTile: 0.25f);
    }

    protected override void Update(StepTime time, InputState input)
    {
        people!.Step(speaker: null, listener: Vector2.Zero);
    }

    protected override void Draw(Frame frame)
    {
        Camera view = new() { ViewHeight = map!.Rows, Target = new Vector3(map.Columns / 2f, map.Rows / 2f, 0f) };
        frame.Clear(Color.Black);
        frame.UseCamera(view);

        order.Clear();
        ground!.Draw(frame, TilesInView.Find(view, frame.ScreenSize), order);
        people!.AddTo(order);
        order.Sort();

        for (int index = 0; index < order.Count; index++)
        {
            if (!ground.DrawStanding(frame, order[index]))
            {
                people.Draw(frame, order[index].Number, frame.Blend);
            }
        }
    }
}
