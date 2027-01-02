// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Grids;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.TheComputersTurn.WhatEachSideHasSeen;

/// <summary>A board game against the computer. The picture and the computer each get only the view of their side.</summary>
internal sealed class HiddenGameSpace : ISpace
{
    /// <summary>How much of each tile stays free at its edges.</summary>
    private const float Gap = 0.03f;

    /// <summary>The actions of the player, in the order of <see cref="GridDirection"/>.</summary>
    private static readonly string[] Actions = ["move-right", "move-left", "move-up", "move-down"];

    private readonly SpaceTools tools;
    private readonly HiddenGameFile file;
    private readonly TileMap map;
    private readonly Camera camera;
    private readonly Sound takeSound;
    private readonly int stepsPerMove;
    private int stepsUntilMove;

    public HiddenGameSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(HiddenGameFile.FileName, HiddenGameFile.Format);
        map = TileMap.Load(tools.Data, HiddenGameFile.FileName, file.Map);
        camera = Camera.CreateForMap(map.Columns, map.Rows, tilesAround: 2f);
        takeSound = Sound.Load(tools.Data, file.TakeSound);
        stepsPerMove = Math.Max(1, (int)(file.SecondsPerStep * tools.StepsPerSecond));
        (Game, stepsUntilMove) = (new HiddenGame(map, file), stepsPerMove);
    }

    public HiddenGame Game { get; private set; }

    /// <summary>Whether the picture shows what the computer knows, and not what the player knows.</summary>
    public bool ShowsComputer { get; private set; }

    public string TopText
    {
        get
        {
            string text = (Game.IsOver ? file.Texts.Over
                : ShowsComputer ? file.Texts.TheirView
                : Game.Side == HiddenGame.Player ? file.Texts.OwnTurn
                : file.Texts.OtherTurn).Fill(("own", Game.CountBlocks(HiddenGame.Player)), ("steps", Game.StepsLeft));

            // How many blocks the computer has is a secret until the end.
            return Game.IsOver ? text.Fill(("other", Game.CountBlocks(HiddenGame.Computer))) : text;
        }
    }

    public string HelpText => Game.IsOver ? file.Texts.Again : file.Texts.Help;

    public void Step(InputState input)
    {
        ShowsComputer ^= input.WasPressed("next-attack");

        if (Game.IsOver)
        {
            Game = input.WasPressed("use") ? new HiddenGame(map, file) : Game;
        }
        else if (Game.Side == HiddenGame.Computer)
        {
            if (--stepsUntilMove <= 0)
            {
                StepComputer();
            }
        }
        else if (input.WasPressed("end-turn"))
        {
            Game.EndTurn();
        }
        else if (ReadStep(input) is GridDirection direction)
        {
            _ = Go(direction);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        SideView<BoardTile, BoardPiece> view = Game.Views[ShowsComputer ? HiddenGame.Computer : HiddenGame.Player];
        frame.UseCamera(camera);
        frame.Clear(blocks.Look.Outside);

        for (int number = 0; number < view.Columns * view.Rows; number++)
        {
            GridPlace place = new(number % view.Columns, number / view.Columns);
            DrawTile(frame, new TileMark("", place.Column, place.Row), view.GetTile(place));
        }

        foreach (SeenPiece<BoardPiece> piece in view.Pieces)
        {
            TileMark tile = new("", piece.Area.Place.Column, piece.Area.Place.Row);
            blocks.DrawThing(frame, tile, piece.Side == HiddenGame.Player ? blocks.Look.Player : blocks.Look.Enemy, 0.7f);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("stepsLeft", Game.StepsLeft);
        state.Add("blocks", Game.CountBlocks(HiddenGame.Player));
        state.Add("isOver", Game.IsOver);
    }

    /// <summary>A key leads to the next tile, and a click one step toward the tile below the mouse, by the way that the player knows.</summary>
    private GridDirection? ReadStep(InputState input)
    {
        if (input.WasPressed("press") && GridPlace.FindBelowMouse(camera, input) is GridPlace goal)
        {
            return new StepFinder(Game.Views[HiddenGame.Player]).Find(tile => tile == goal);
        }

        int wanted = Array.FindIndex(Actions, input.WasPressed);
        return wanted >= 0 ? (GridDirection)wanted : null;
    }

    /// <summary>Each step takes the same time, also one in which nothing happens, so that the time tells nobody anything.</summary>
    private void StepComputer()
    {
        stepsUntilMove = stepsPerMove;

        if (new StepFinder(Game.Views[HiddenGame.Computer]).Choose() is not GridDirection direction || !Go(direction))
        {
            Game.EndTurn();
        }
    }

    private bool Go(GridDirection direction)
    {
        (int side, int blocksBefore) = (Game.Side, Game.CountBlocks(Game.Side));
        bool isDone = Game.TryStep(direction);

        // A sound from a place that the player does not see would give a secret away.
        if (Game.CountBlocks(side) > blocksBefore && Game.Views[HiddenGame.Player].FindPiece(side) is not null)
        {
            tools.Mixer.PlayEffect(takeSound);
        }

        return isDone;
    }

    private void DrawTile(Frame frame, TileMark tile, SeenTile<BoardTile> seen)
    {
        BlocksLook look = tools.Blocks.Look;

        // A hidden tile gets the color of what is around the board.
        float brightness = seen.Sight == TileKnowledge.Seen ? 1f : seen.Sight == TileKnowledge.Remembered ? file.BrightnessOfRemembered : 0f;
        Color Darken(Color color) => Color.Blend(look.Outside, color, brightness);

        // A little space between the tiles, because every step counts.
        Color ground = Darken(seen.Tile.Ground == BoardGround.Wall ? look.Wall : look.Floor);
        tools.Blocks.DrawGround(frame, new Vector2(tile.Column + Gap, tile.Row + Gap), new Vector2(1f - (2f * Gap)), ground);

        if (seen.Tile.Ground is not (BoardGround.Floor or BoardGround.Wall))
        {
            float size = seen.Tile.Ground == BoardGround.ClosedDoor ? 1f : seen.Tile.Ground == BoardGround.OpenDoor ? 0.25f : 0.4f;
            tools.Blocks.DrawThing(frame, tile, Darken(seen.Tile.Ground == BoardGround.Block ? look.Thing : look.Door), size);
        }
    }
}
