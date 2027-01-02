// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Figures.FinishedPictures;

/// <summary>A figure that is drawn picture by picture stands, walks and waves. The pictures of walking follow the way that it goes.</summary>
internal sealed class PicturesSpace : ISpace, IDisposable
{
    private const string Stand = "stand";
    private const string Walk = "walk";
    private const string Wave = "wave";

    private readonly SpaceTools tools;
    private readonly PicturesFile file;
    private readonly TileMap map;
    private readonly LevelCamera camera;
    private readonly AnimationPicture picture;
    private readonly Sound waveSound;
    private bool looksLeft;

    public PicturesSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(PicturesFile.FileName, PicturesFile.Format);
        map = TileMap.LoadFromAbove(tools.Data, PicturesFile.FileName, file.Map);
        Player = new Walker(map, file.Player, map.FindTile("player", PicturesFile.FileName).BottomCenter, tools.StepsPerSecond);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);

        // The names say what the code needs, so a missing animation is an error at the start.
        AnimationSheet sheet = AnimationSheet.Load(tools.Data, PicturesFile.FigureFileName, Stand, Walk, Wave);
        picture = new AnimationPicture(sheet, tools.Graphics);
        Figure = new AnimationPlayer(sheet, Stand, tools.StepsPerSecond);
        waveSound = Sound.Load(tools.Data, file.WaveSound);
    }

    public Walker Player { get; }

    /// <summary>What the figure does now.</summary>
    public AnimationPlayer Figure { get; }

    public string TopText => file.TopText.Fill(("animation", Figure.Animation.Name), ("cell", Figure.Cell));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        Vector2 way = input.GetDirection("move-left", "move-right", "move-down", "move-up");
        Player.Step(way);
        camera.Follow(Player.Feet, input.ScreenSize);
        looksLeft = way.X == 0f ? looksLeft : way.X < 0f;

        // Waving ends by itself. Walking ends it earlier.
        bool isWaving = Figure.Animation.Name == Wave && !Figure.HasEnded;
        string wanted = Player.Velocity != Vector2.Zero ? Walk
            : isWaving || input.WasPressed("use") ? Wave
            : Stand;

        if (Figure.Animation.Name != wanted)
        {
            Figure.Play(wanted);
        }

        Figure.Step(Vector2.Distance(Player.PreviousFeet, Player.Feet));

        if (Figure.Moments.Contains("top"))
        {
            tools.Mixer.PlayEffect(waveSound);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        tools.Blocks.DrawMap(frame, map);
        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        frame.Draw(picture.CreateSprite(Figure.GetCellBetweenSteps(blend), feet, looksLeft) with { Layer = BlockPainter.BlockLayer });
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("animation", Figure.Animation.Name);
        state.Add("cell", Figure.Cell);
    }

    public void Dispose()
    {
        picture.Dispose();
    }
}
