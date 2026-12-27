// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.TurnedEarth.Tests.Drawing;

/// <summary>Shows the ground of a battle in its light and nothing else, so that a test can put single pictures on it.</summary>
internal sealed class LightStage(GameStart start, GameFiles files) : Game
{
    /// <summary>How many pixels of the picture a tile has. It is as many as its art has.</summary>
    public const int PixelsPerTile = 32;

    private readonly SideView view = new(new Battle(files.Battle with { HasHiddenAreas = false }), Side.Villagers);
    private GroundPainter? ground;
    private ThingPainter? things;
    private FigurePainter? figures;
    private LightPainter? light;

    /// <summary>The place of the map that is in the middle of the picture, in tiles.</summary>
    public Vector2 Middle { get; set; }

    public LightClock Clock { get; } = new();

    /// <summary>Whether the ground is drawn as an area that was seen before.</summary>
    public bool IsGray { get; set; }

    /// <summary>What is drawn on the ground.</summary>
    public Action<Tools>? Show { get; set; }

    protected override void Load(GameDevices devices)
    {
        float grayShines = files.Lighting.SeenBeforeShines;
        PlaceLook place = files.Look.GetPlace(files.BattleName);
        ground = new GroundPainter(
            start.Data, start.Data.Read(GroundPicturesFile.FileName, GroundPicturesFile.Format), files.Look, place, grayShines, devices.Graphics);
        things = new ThingPainter(start.Data, start.Data.Read(ThingPicturesFile.FileName, ThingPicturesFile.Format), grayShines, devices.Graphics);
        light = new LightPainter(files.Lighting, files.Look.GetPlaceName(files.BattleName));
        figures = new FigurePainter(files.Figures, files.Look.Figure, things, light, devices.Graphics);
    }

    protected override void Update(StepTime time, InputState input)
    {
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(files.Look.Background);
        float tilesHigh = frame.ScreenSize.Height / (float)PixelsPerTile;
        frame.UseCamera(new Camera { View = CameraView.Flat, ViewHeight = tilesHigh, Target = new Vector3(Middle, 0f) });
        light!.Use(frame, Clock);
        ground!.Use(view);

        for (int row = 0; row < view.Rows; row++)
        {
            for (int column = 0; column < view.Columns; column++)
            {
                ground.DrawGround(frame, column, row, waterPicture: 0, IsGray);
            }
        }

        Show?.Invoke(new Tools(frame, things!, figures!, light));
    }

    /// <summary>What a test draws with.</summary>
    internal readonly record struct Tools(Frame Frame, ThingPainter Things, FigurePainter Figures, LightPainter Light);
}
