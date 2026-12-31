// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Grids;
using Shvlchck.MapViews;
using Shvlchck.TileMaps;

namespace Shvlchck.BattleViews;

/// <summary>Draws a battle on a map with tiles, everybody in it, and what the player's choice would do. Dispose it to free the pictures.</summary>
/// <remarks>Call <see cref="Step"/> in each step, and <see cref="Begin"/> when another battle begins on the same map.</remarks>
public sealed class BattlePicture : IDisposable
{
    private static readonly Vector2 FeetInTile = new(0.5f, 0.3f);
    private static readonly Vector2 ConditionsAboveHealth = new(0f, 0.25f);

    private readonly BattleLook look;
    private readonly string lookFile;
    private readonly int stepsPerSecond;
    private readonly MapGround ground;
    private readonly TileSigns signs;
    private readonly Dictionary<string, (MapFigureAnimations Animations, MapFigurePicture Picture)> figures = [];
    private readonly MapOrder order = new();
    private readonly Camera camera;
    private Battle battle;

    /// <summary>Loads the pictures.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="look">How the battle looks.</param>
    /// <param name="lookFile">The file with the look, for the message when something is missing in it.</param>
    /// <param name="groundFile">The file with the pictures of the ground, such as <c>ground/ground.json</c>. It has the format of <see cref="MapGroundFile"/>.</param>
    /// <param name="file">The file of the battle, whose rows are the map.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
    /// <exception cref="ShvlchckException">Thrown when a look, a picture or an animation is missing.</exception>
    public BattlePicture(
        GameData data,
        BattleLook look,
        string lookFile,
        string groundFile,
        BattleFile file,
        Battle battle,
        GraphicsDevice graphics,
        int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(graphics);

        this.look = look;
        this.lookFile = lookFile;
        this.battle = battle;
        this.stepsPerSecond = stepsPerSecond;
        ground = new MapGround(data, groundFile, CreateMap(file, battle, look), graphics);
        signs = new TileSigns(graphics);

        foreach ((string name, BattleFigureLook figure) in look.Figures)
        {
            string[] movements = [ShownFighter.Stand, ShownFighter.Walk, figure.Act, figure.Hurt, figure.Out];
            MapFigureAnimations animations = new(data, figure.Look.Animations, [.. movements.Distinct()]);
            figures.Add(name, (animations, new MapFigurePicture(animations, figure.Look, graphics)));
        }

        camera = new Camera
        {
            ViewHeight = look.ViewTilesHigh,
            MinimumViewWidth = look.ViewTilesWide,
            Target = new Vector3(battle.Columns / 2f, (battle.Rows / 2f) - look.MapTilesUp, 0f),
        };
        Show = CreateShow();
    }

    /// <summary>Gets what shows one after the other what happened.</summary>
    public BattleShow Show { get; private set; }

    /// <summary>Finds the place on the map that is below a pixel, such as for the mouse.</summary>
    /// <param name="pixel">The pixel, counted from the upper left corner.</param>
    /// <param name="screen">The size of the window.</param>
    public Vector2? FindPlace(Vector2 pixel, ScreenSize screen)
    {
        return camera.ScreenToWorld(pixel, screen) is Vector3 place ? new Vector2(place.X, place.Y) : null;
    }

    /// <summary>Shows another battle on the same map from its beginning.</summary>
    /// <param name="newBattle">The battle.</param>
    public void Begin(Battle newBattle)
    {
        ArgumentNullException.ThrowIfNull(newBattle);

        battle = newBattle;
        Show = CreateShow();
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="happened">What happened in the battle in this step, which is what <see cref="Battle.Do"/> gave.</param>
    /// <param name="wayOfWalker">The way of whoever went in this step, from <see cref="Battle.CopyWay"/>.</param>
    public void Step(IReadOnlyList<BattleEvent> happened, IReadOnlyList<GridPlace> wayOfWalker)
    {
        ArgumentNullException.ThrowIfNull(happened);
        ArgumentNullException.ThrowIfNull(wayOfWalker);

        Show.Step(happened, wayOfWalker);
    }

    /// <summary>Draws the battle.</summary>
    /// <param name="frame">The frame. It uses the camera of the battle afterward.</param>
    /// <param name="chooser">What the player chooses, or null when the player cannot choose now. It shows only when nothing else does.</param>
    /// <param name="blend">How far the picture is between the last two steps, which is <see cref="Frame.Blend"/>.</param>
    public void Draw(Frame frame, BattleChooser? chooser, float blend)
    {
        ArgumentNullException.ThrowIfNull(frame);

        frame.UseCamera(camera);
        order.Clear();
        ground.Draw(frame, new TileRange(0, battle.Columns - 1, 0, battle.Rows - 1), order);

        for (int index = 0; index < Show.Fighters.Count; index++)
        {
            if (Show.Fighters[index].IsHere)
            {
                order.AddFigure(index, Show.Fighters[index].Place.Y);
            }
        }

        order.Sort();
        BattleChooser? choice = !Show.IsShowing && chooser is { IsTurn: true } ? chooser : null;

        if (choice is not null)
        {
            DrawChoice(frame, choice);
        }

        for (int index = 0; index < order.Count; index++)
        {
            if (!ground.DrawStanding(frame, order[index]))
            {
                DrawFigure(frame, order[index].Number, choice?.Forecast, blend);
            }
        }
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        ground.Dispose();
        signs.Dispose();

        foreach ((_, MapFigurePicture picture) in figures.Values)
        {
            picture.Dispose();
        }
    }

    private BattleShow CreateShow()
    {
        return new BattleShow(battle, CreateFighter, look.Seconds, stepsPerSecond);
    }

    private ShownFighter CreateFighter(BattleFighter fighter)
    {
        BattleFigureLook figure = BattleViewErrorCodes.Find(look.Figures, fighter.Name, lookFile, "figures");
        return new ShownFighter(new MapFigureMotion(figures[fighter.Name].Animations, ShownFighter.Stand, stepsPerSecond), figure);
    }

    private void DrawChoice(Frame frame, BattleChooser chooser)
    {
        foreach (BattlePlace place in chooser.Places)
        {
            signs.Fill(frame, place.Place, look.Colors.Place);
        }

        foreach (GridPlace tile in chooser.Way)
        {
            signs.Fill(frame, tile, look.Colors.Way);
        }

        foreach (int target in chooser.Targets)
        {
            signs.DrawEdge(frame, battle.Fighters[target].Area.Place, look.Colors.Target);
        }

        if (chooser.Fighter is BattleFighter fighter)
        {
            signs.DrawEdge(frame, fighter.Area.Place, look.Colors.Chosen);
        }

        foreach (BattleEffect effect in chooser.Forecast?.Effects ?? [])
        {
            if (effect.From != effect.To && effect.Fighter != chooser.Fighter?.Number)
            {
                signs.DrawEdge(frame, effect.To, look.Colors.Foreseen);
            }
        }

        if (chooser.Tile is GridPlace pointedAt)
        {
            signs.DrawEdge(frame, pointedAt, look.Colors.Pointer);
        }
    }

    private void DrawFigure(Frame frame, int number, BattleForecast? forecast, float blend)
    {
        ShownFighter shown = Show.Fighters[number];
        BattleFighter fighter = battle.Fighters[number];
        Vector2 feet = Vector2.Lerp(shown.PreviousPlace, shown.Place, blend) + FeetInTile;
        figures[fighter.Name].Picture.Draw(frame, shown.Motion, feet, blend);
        Vector2 signsPlace = feet + new Vector2(0f, shown.Figure.SignsTilesUp);
        int healthAfter = forecast?.Effects.FirstOrDefault(effect => effect.Fighter == number)?.HealthAfter ?? shown.Health;
        Color full = fighter.Side == BattleSide.Heroes ? look.Colors.HeroHealth : look.Colors.EnemyHealth;

        for (int pip = 0; pip < fighter.Kind.Health; pip++)
        {
            // Health that the choice would take, or give back, has a color of its own.
            bool isChanged = pip >= Math.Min(healthAfter, shown.Health) && pip < Math.Max(healthAfter, shown.Health);
            Color color = isChanged ? look.Colors.Foreseen : pip < shown.Health ? full : look.Colors.LostHealth;
            signs.DrawPip(frame, signsPlace, pip, fighter.Kind.Health, color);
        }

        int index = 0;

        foreach (string condition in shown.Conditions)
        {
            signs.DrawPip(frame, signsPlace + ConditionsAboveHealth, index++, shown.Conditions.Count, BattleViewErrorCodes.Find(look.Conditions, condition, lookFile, "conditions").Color);
        }
    }

    /// <summary>Makes a map for the picture from the rows of the battle, which has the rules.</summary>
    private static TileMap CreateMap(BattleFile file, Battle battle, BattleLook look)
    {
        TileShape[,] shapes = new TileShape[battle.Columns, battle.Rows];
        List<TileMark> marks = [];

        for (int row = 0; row < battle.Rows; row++)
        {
            for (int column = 0; column < battle.Columns; column++)
            {
                shapes[column, row] = battle.GetTile(new GridPlace(column, row)).IsClosed == true ? TileShape.Solid : TileShape.Empty;
                string character = file.Rows[battle.Rows - 1 - row][column].ToString();

                if (look.Things.TryGetValue(character, out string? thing))
                {
                    marks.Add(new TileMark(thing, column, row));
                }
            }
        }

        return new TileMap(shapes, marks);
    }
}
