// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth;

/// <summary>
/// A battle with everything that the player needs to lead it: a tile to point at, a view of the map, and somebody who takes the
/// commands. This is where the actions of <c>input.json</c> get their meaning.
/// </summary>
internal sealed class BattleDesk
{
    private readonly HudLayout layout;
    private readonly float figureTilesPerSecond;
    private readonly float secondsToShowSide;

    /// <summary>While this is above 0, the view goes to somebody of the side whose turn has begun, and shows them in the middle.</summary>
    private float secondsLeftToShowSide;
    private GridPlace shownTile;

    /// <summary>Begins a new battle. The view shows the first of the villagers.</summary>
    public BattleDesk(GameFiles files)
        : this(files, new Battle(files.Battle), files.Battle.Pieces[0].Start, GetMiddle(files.Battle.Pieces[0].Start))
    {
    }

    private BattleDesk(GameFiles files, Battle battle, GridPlace pointedTile, Vector2 viewCenter)
    {
        BattleMap map = files.Battle.Map;
        layout = new HudLayout(files.Hud);
        figureTilesPerSecond = files.Look.Figure.TilesPerSecond;
        secondsToShowSide = files.Camera.SecondsToShowSide;
        Commander = new Commander(battle, files.Pointing.Confirm);
        Pointer = new GridPointer(files.Pointing.Keys, map.Columns, map.Rows, pointedTile);
        View = new MapView(files.Camera.View, map.Columns, map.Rows, viewCenter);
        Figures = new FigurePlaces(battle);
    }

    public Commander Commander { get; }

    public GridPointer Pointer { get; }

    public MapView View { get; }

    /// <summary>Where everybody is in the picture.</summary>
    public FigurePlaces Figures { get; }

    /// <summary>The button below the mouse, or null.</summary>
    public HudAction? PointedButton { get; private set; }

    /// <summary>Goes on with the same battle after the data files were read again, or begins it anew.</summary>
    /// <param name="files">The new numbers.</param>
    /// <returns>The new desk, which shows the same part of the map.</returns>
    public BattleDesk ContinueWith(GameFiles files)
    {
        if (!files.Battle.CanTakeOver(Commander.Battle.Setup))
        {
            return new BattleDesk(files);
        }

        // A mouse beside the map points at nothing. Then the keys begin in the middle of the picture.
        GridPlace pointedTile = Pointer.Tile ?? new GridPlace((int)View.Center.X, (int)View.Center.Y);
        return new BattleDesk(files, Commander.Battle.ContinueWith(files.Battle), pointedTile, View.Center);
    }

    /// <summary>Plays one step.</summary>
    public void Step(InputState input, float seconds)
    {
        ScreenSize screen = input.ScreenSize;
        PointedButton = input.MousePosition is Vector2 mouse ? layout.FindButton(mouse, screen) : null;
        bool isClicked = input.WasPressed("click");

        Pointer.Step(
            new GridPointerInput
            {
                StepsRight = CountDirection(input, "point-right", "point-left"),
                StepsUp = CountDirection(input, "point-up", "point-down"),
                MousePlace = input.MousePosition is Vector2 place && PointedButton is null ? View.FindPlace(place, screen) : null,
                IsMouseUsed = input.HasMouseMoved || isClicked,
            },
            seconds);

        CommanderInput command = ReadCommand(input, isClicked ? PointedButton : null, isClicked && PointedButton is null);
        Side turn = Commander.Battle.Turn;
        Commander.Step(command);
        secondsLeftToShowSide -= seconds;

        if (Commander.Battle.Turn != turn)
        {
            ShowSide();
        }

        if (command.StepsToNext != 0 && Commander.Chosen != Battle.Nobody)
        {
            Pointer.JumpTo(Commander.Battle.GetPiece(Commander.Chosen).Place);
        }

        Figures.Step(Commander.Battle, Commander.Done, figureTilesPerSecond * seconds);
        View.Step(ReadViewInput(input), seconds);
    }

    /// <summary>Points at the first one who can do something. The other side was somewhere else, and may see nothing where it was.</summary>
    private void ShowSide()
    {
        foreach (SeenPiece piece in Commander.View.Pieces)
        {
            if (BattleRules.CheckPiece(Commander.Battle, piece.Number) == Refusal.None)
            {
                Pointer.JumpTo(piece.State.Place);
                shownTile = piece.State.Place;
                secondsLeftToShowSide = secondsToShowSide;
                return;
            }
        }
    }

    private static Vector2 GetMiddle(GridPlace tile)
    {
        return new Vector2(tile.Column + 0.5f, tile.Row + 0.5f);
    }

    private static int CountDirection(InputState input, string forward, string backward)
    {
        return (input.IsDown(forward) ? 1 : 0) - (input.IsDown(backward) ? 1 : 0);
    }

    private CommanderInput ReadCommand(InputState input, HudAction? clickedButton, bool isMapClicked)
    {
        return new CommanderInput
        {
            Tile = Pointer.Tile,
            IsChoosePressed = input.WasPressed("choose") || isMapClicked,
            IsBackPressed = input.WasPressed("back") || (clickedButton == HudAction.TakeBack && Commander.CanTakeBack),
            IsFinishPressed = input.WasPressed("finish") || clickedButton == HudAction.Finish,
            IsEndTurnPressed = input.WasPressed("end-turn") || clickedButton == HudAction.EndTurn,
            IsSpecialPressed = input.WasPressed("special") || clickedButton == HudAction.Special,
            IsDangerPressed = input.WasPressed("danger") || clickedButton == HudAction.Danger,
            StepsToNext = (input.WasPressed("next") ? 1 : 0) - (input.WasPressed("previous") ? 1 : 0),
        };
    }

    private MapViewInput ReadViewInput(InputState input)
    {
        bool isShowingSide = secondsLeftToShowSide > 0f;

        return new MapViewInput
        {
            Steering = new Vector2(
                input.GetStrength("view-right") - input.GetStrength("view-left"),
                input.GetStrength("view-up") - input.GetStrength("view-down")),

            // While the keys lead, the mouse may lie anywhere, also at the edge of the window.
            Mouse = Pointer.IsLedByMouse && PointedButton is null && !isShowingSide ? input.MousePosition : null,
            TileToShow = !Pointer.IsLedByMouse ? Pointer.Tile : isShowingSide ? shownTile : null,
            IsTileInMiddle = isShowingSide,
            ScreenSize = input.ScreenSize,
        };
    }
}
