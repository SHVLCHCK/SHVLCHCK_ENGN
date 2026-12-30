// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Games.CommonGround.Shared.Drawing;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.CommonGround.Lane;

/// <summary>Draws the lane. It only watches the rules and never changes them.</summary>
internal sealed class LanePicture : IDisposable
{
    private const string Stand = "stand";
    private const string Walk = "walk";

    private readonly LaneField field;
    private readonly GroundPicture ground;
    private readonly DrawOrder order = new();
    private readonly FigurePicture heroine;
    private readonly FigureMotion heroineMotion;
    private readonly PeoplePictures people;
    private readonly LevelCamera camera;

    public LanePicture(CornerTools tools, LaneField field, LaneLook look)
    {
        this.field = field;
        ground = new GroundPicture(tools.Data, field.Map, tools.Graphics);
        FigureAnimations animations = new(tools.Data, look.Heroine.Animations, [Stand, Walk]);
        heroine = new FigurePicture(animations, look.Heroine, tools.Graphics);
        heroineMotion = new FigureMotion(animations, Stand, tools.StepsPerSecond);
        heroineMotion.Restart(Stand, field.Walker.Facing.GetDirection());
        people = new PeoplePictures(tools, field.People, look.People, LaneLook.FileName, field.BoxHeight);

        Camera view = new() { ViewHeight = look.ViewTilesHigh, MinimumViewWidth = look.ViewTilesWide };
        camera = new LevelCamera(
            look.Camera, view, new Vector2(field.Map.Columns, field.Map.Rows), field.Walker.Feet, tools.StepsPerSecond);
    }

    /// <summary>Follows a step of the rules.</summary>
    public void Step(ScreenSize screen)
    {
        float way = Vector2.Distance(field.Walker.PreviousFeet, field.Walker.Feet);
        heroineMotion.Step(way > 0f ? Walk : Stand, field.Walker.Facing.GetDirection(), way);
        people.Step(field.Speaker, field.Walker.Feet);
        camera.Follow(field.Walker.Feet, screen);
    }

    /// <summary>The numbers of the order: first the people, then the heroine, then every tile of a chest or a gate.</summary>
    public void Draw(Frame frame, float blend)
    {
        Camera view = camera.GetCamera(blend, frame.ScreenSize);
        frame.UseCamera(view);
        Vector2 middle = new(view.Target.X, view.Target.Y);
        Vector2 half = view.GetViewSize(frame.ScreenSize) / 2f;
        order.Clear();
        ground.Draw(frame, TileRange.Find(middle - half, middle + half), order);
        people.AddTo(order);
        order.Add(StandingKind.Figure, people.Count, FindHeroine(blend).Y);
        int number = people.Count + 1;

        foreach (ChestOrDoor one in field.Places.All)
        {
            foreach (TileMark tile in one.Tiles)
            {
                order.Add(StandingKind.Figure, number++, tile.Row);
            }
        }

        order.Sort();

        for (int index = 0; index < order.Count; index++)
        {
            (StandingKind kind, int figure) = order[index];

            if (kind == StandingKind.Figure)
            {
                DrawFigure(frame, figure, blend);
            }
            else
            {
                ground.DrawStanding(frame, kind, figure);
            }
        }
    }

    public void Dispose()
    {
        ground.Dispose();
        heroine.Dispose();
        people.Dispose();
    }

    private Vector2 FindHeroine(float blend)
    {
        return Vector2.Lerp(field.Walker.PreviousFeet, field.Walker.Feet, blend);
    }

    private void DrawFigure(Frame frame, int number, float blend)
    {
        if (number < people.Count)
        {
            people.Draw(frame, number, blend);
            return;
        }

        if (number == people.Count)
        {
            // The point on the ground between the feet is in the middle of the box.
            heroine.Draw(frame, heroineMotion, FindHeroine(blend) + new Vector2(0f, field.BoxHeight / 2f), blend);
            return;
        }

        int left = number - people.Count - 1;

        foreach (ChestOrDoor one in field.Places.All)
        {
            if (left < one.Tiles.Count)
            {
                string picture = (one.IsDoor ? "gate" : "chest") + (field.Places.IsOpen(one.Name) ? "-open" : "");
                ground.DrawThing(frame, picture, one.Tiles[left].Column, one.Tiles[left].Row);
                return;
            }

            left -= one.Tiles.Count;
        }
    }
}
