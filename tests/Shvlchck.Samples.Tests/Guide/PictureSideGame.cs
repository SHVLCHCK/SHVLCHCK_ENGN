// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Pictures of the library in a level from the side: the ground, things that stand and hang, hills far away, and a beetle that moves.</summary>
internal sealed class PictureSideGame(GameStart start, TileMap map) : Game
{
    private const string HillsPicture = "pictures/far-hills/far-hills.png";
    private const int PixelsPerTile = 32;

    private readonly AnimationSheet beetle = AnimationSheet.Load(start.Data, "pictures/side-beetle/side-beetle.json");
    private AnimationPlayer? player;
    private AnimationPicture? beetlePicture;
    private SideGround? ground;
    private ScrollingBackground? hills;

    protected override void Load(GameDevices devices)
    {
        player = new AnimationPlayer(beetle, "walk", start.Data.ReadGameFile().StepsPerSecond);
        beetlePicture = new AnimationPicture(beetle, devices.Graphics);
        ground = SideGround.Load(start.Data, "side.json", map, devices.Graphics);
        hills = FarPicture.LoadAll(start.Data, [new FarPicture { Picture = HillsPicture, Speed = 0.2f }], PixelsPerTile, devices.Graphics);
    }

    protected override void Update(StepTime time, InputState input)
    {
        player!.Step();
    }

    protected override void Draw(Frame frame)
    {
        Camera view = new() { ViewHeight = map.Rows, Target = new Vector3(map.Columns / 2f, map.Rows / 2f, 0f) };
        frame.Clear(new Color(0.6f, 0.8f, 0.95f));
        frame.UseCamera(view);
        hills!.Draw(frame, view, MapLayers.FarPictures);
        ground!.Draw(frame, TilesInView.Find(view, frame.ScreenSize));

        foreach (TileMark mark in map.FindMarks("beetle"))
        {
            frame.Draw(beetlePicture!.CreateSprite(player!.Cell, mark.BottomCenter));
        }
    }
}
