// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Games.CommonGround.Shared.Drawing;
using Shvlchck.Graphics;
using Shvlchck.Grids;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.CommonGround.Yard;

/// <summary>Draws the yard, everybody in it, and what the player's choice would do.</summary>
internal sealed class YardPicture : IDisposable
{
    private static readonly Vector2 FeetInTile = new(0.5f, 0.3f);
    private static readonly Vector2 ConditionsAboveHealth = new(0f, 0.25f);

    private readonly YardLook look;
    private readonly YardField field;
    private readonly CornerTools tools;
    private readonly GroundPicture ground;
    private readonly TileSigns signs;
    private readonly HeartsPicture hearts;
    private readonly Dictionary<string, (FigureAnimations Animations, FigurePicture Picture)> figures = [];
    private readonly DrawOrder order = new();
    private readonly Camera camera;
    private int shownBattle;

    public YardPicture(CornerTools tools, YardField field, YardLook look)
    {
        this.tools = tools;
        this.field = field;
        this.look = look;
        ground = new GroundPicture(tools.Data, CreateMap(field, look), tools.Graphics);
        signs = new TileSigns(tools.Graphics);
        hearts = new HeartsPicture(tools.Data, tools.Graphics);

        foreach ((string name, BattleFigure figure) in look.Figures)
        {
            string[] movements = [ShownFighter.Stand, ShownFighter.Walk, figure.Act, figure.Hurt, figure.Out];
            FigureAnimations animations = new(tools.Data, figure.Look.Animations, [.. movements.Distinct()]);
            figures.Add(name, (animations, new FigurePicture(animations, figure.Look, tools.Graphics)));
        }

        camera = new Camera
        {
            ViewHeight = look.ViewTilesHigh,
            MinimumViewWidth = look.ViewTilesWide,
            Target = new Vector3(field.Battle.Columns / 2f, (field.Battle.Rows / 2f) - look.MapTilesUp, 0f),
        };
        Show = CreateShow();
    }

    /// <summary>What shows what happened.</summary>
    public BattleShow Show { get; private set; }

    /// <summary>Finds the place on the map that is below a pixel.</summary>
    public Vector2? FindPlace(Vector2 pixel, ScreenSize screen)
    {
        return camera.ScreenToWorld(pixel, screen) is Vector3 place ? new Vector2(place.X, place.Y) : null;
    }

    public void Step()
    {
        if (shownBattle != field.BattleNumber)
        {
            Show = CreateShow();
        }

        Show.Step(field.Events, field.Way);
    }

    public void Draw(Frame frame, float blend)
    {
        frame.UseCamera(camera);
        order.Clear();
        ground.Draw(frame, new TileRange(0, field.Battle.Columns - 1, 0, field.Battle.Rows - 1), order);

        for (int index = 0; index < Show.Fighters.Count; index++)
        {
            if (Show.Fighters[index].IsHere)
            {
                order.Add(StandingKind.Figure, index, Show.Fighters[index].Place.Y);
            }
        }

        order.Sort();
        bool isChoosing = !Show.IsShowing && !field.IsChoosingLevel && field.Chooser.IsTurn;

        if (isChoosing)
        {
            DrawChoice(frame);
        }

        for (int index = 0; index < order.Count; index++)
        {
            (StandingKind kind, int number) = order[index];

            if (kind == StandingKind.Figure)
            {
                DrawFigure(frame, number, isChoosing ? field.Chooser.Forecast : null, blend);
            }
            else
            {
                ground.DrawStanding(frame, kind, number);
            }
        }

        DrawHeartsOfProtected(frame);
    }

    public void Dispose()
    {
        ground.Dispose();
        signs.Dispose();
        hearts.Dispose();

        foreach ((_, FigurePicture picture) in figures.Values)
        {
            picture.Dispose();
        }
    }

    private BattleShow CreateShow()
    {
        shownBattle = field.BattleNumber;
        return new BattleShow(field.Battle, CreateFighter, look.Seconds, tools.StepsPerSecond);
    }

    private ShownFighter CreateFighter(BattleFighter fighter)
    {
        FigureMotion motion = new(figures[fighter.Name].Animations, ShownFighter.Stand, tools.StepsPerSecond);
        return new ShownFighter(motion, look.Figures[fighter.Name]);
    }

    private void DrawChoice(Frame frame)
    {
        BattleChooser chooser = field.Chooser;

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
            signs.DrawEdge(frame, field.Battle.Fighters[target].Area.Place, look.Colors.Target);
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
        BattleFighter fighter = field.Battle.Fighters[number];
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
            signs.DrawPip(frame, signsPlace + ConditionsAboveHealth, index++, shown.Conditions.Count, look.Conditions[condition].Color);
        }
    }

    /// <summary>The player loses with whoever has to be kept safe, so those hearts are also in the corner of the screen.</summary>
    private void DrawHeartsOfProtected(Frame frame)
    {
        for (int index = 0; index < Show.Fighters.Count; index++)
        {
            BattleFighter fighter = field.Battle.Fighters[index];

            if (fighter.Side == BattleSide.Heroes && fighter.Name == field.Battle.Aim.Fighter)
            {
                hearts.Draw(frame, Show.Fighters[index].Health, fighter.Kind.Health);
            }
        }
    }

    /// <summary>Makes a map for the picture from the rows of the battle, which has the rules.</summary>
    private static TileMap CreateMap(YardField field, YardLook look)
    {
        Battle battle = field.Battle;
        TileShape[,] shapes = new TileShape[battle.Columns, battle.Rows];
        List<TileMark> marks = [];

        for (int row = 0; row < battle.Rows; row++)
        {
            for (int column = 0; column < battle.Columns; column++)
            {
                shapes[column, row] = battle.GetTile(new GridPlace(column, row)).IsClosed == true ? TileShape.Solid : TileShape.Empty;
                string character = field.File.Rows[battle.Rows - 1 - row][column].ToString();

                if (look.Things.TryGetValue(character, out string? thing))
                {
                    marks.Add(new TileMark(thing, column, row));
                }
            }
        }

        return new TileMap(shapes, marks);
    }
}
