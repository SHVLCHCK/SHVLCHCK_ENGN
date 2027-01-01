// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.PictureLibrary;
using Shvlchck.TileMaps;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>Draws the map into a picture of its own, with the same code as a game.</summary>
/// <param name="graphics">The graphics card.</param>
/// <param name="people">Who stands in the yard.</param>
/// <param name="background">What is behind the map.</param>
internal sealed class MapPicture(GraphicsDevice graphics, PeopleForScale people, Color background)
{
    private readonly MapOrder order = new();
    private readonly Camera camera = new();
    private MapGround? ground;
    private MapFiles? files;
    private MapDrawing drawing = MapDrawing.Empty;
    private DrawnPicture? drawn;
    private SpriteSheet? sheet;
    private MapWindow window;
    private bool isOld;

    /// <summary>The set and the ground that show, or null before the first ones are there.</summary>
    public MapFiles? Files => files;

    /// <summary>The thing of the set at a tile, as MapViews chose it for its neighbors. It is for tests.</summary>
    public MapThing? FindThing(int column, int row)
    {
        return ground?.FindThing(column, row);
    }

    /// <summary>Goes on with another set or ground. What was drawn stays.</summary>
    /// <exception cref="ShvlchckException">Thrown when a picture has a mistake.</exception>
    public void Use(MapFiles newFiles)
    {
        TileMap map = new(new TileShape[MapDrawing.Columns, MapDrawing.Rows]);
        MapGround newGround = MapGround.Load(newFiles.Data, MapFiles.GroundFile, map, graphics, newFiles.Images);
        ground?.Dispose();
        (ground, files) = (newGround, newFiles);
        MapDrawing before = drawing;
        drawing = MapDrawing.Empty;
        Show(before);
        isOld = true;
    }

    /// <summary>Shows a drawing. Only the tiles that changed are given to the map, and it finds the pieces for them and their neighbors.</summary>
    public void Show(MapDrawing newDrawing)
    {
        if (ground is null || ReferenceEquals(newDrawing, drawing))
        {
            return;
        }

        for (int row = 0; row < MapDrawing.Rows; row++)
        {
            for (int column = 0; column < MapDrawing.Columns; column++)
            {
                if (newDrawing[column, row] != drawing[column, row])
                {
                    ground.SetMark(column, row, FindMark(newDrawing[column, row]));
                }
            }
        }

        drawing = newDrawing;
        isOld = true;
    }

    /// <summary>Paints the map into a part of the screen.</summary>
    public void Paint(Panels.ToolScreen screen, in MapWindow place)
    {
        if (ground is null || place.Area.IsEmpty)
        {
            return;
        }

        if (drawn is null || (place.Area.Width, place.Area.Height) != (window.Area.Width, window.Area.Height))
        {
            drawn?.Dispose();
            drawn = new DrawnPicture(graphics, (int)place.Area.Width, (int)place.Area.Height, TextureFilter.Pixelated);
            sheet = new SpriteSheet(drawn.Texture, pixelsPerUnit: 1f);
            isOld = true;
        }

        isOld |= place.TilePixels != window.TilePixels;
        window = place;
        screen.PaintSprite(new Sprite(sheet!)
        {
            Position = new Vector3(place.Area.Center, 0f),
            Size = new Vector2(place.Area.Width, place.Area.Height),
        });
    }

    /// <summary>Draws the map again when something changed. Call it before the picture of the window is drawn.</summary>
    public void Draw()
    {
        if (drawn is null || !isOld)
        {
            return;
        }

        drawn.Draw(DrawMap);

        // The people are read beside the program, so they can come later than the map.
        isOld = people.IsReading;
    }

    /// <summary>A set without a gate shows a piece of itself there. The gate comes back with the next set that has one.</summary>
    private string? FindMark(string? mark)
    {
        return mark is MapDrawing.GateShut or MapDrawing.GateOpen && !files!.Set.HasGate ? MapDrawing.Fence : mark;
    }

    private void DrawMap(Frame frame)
    {
        camera.Target = new Vector3(window.Target, 0f);
        camera.ViewHeight = window.ViewHeight;
        frame.Clear(background);
        frame.UseCamera(camera);
        order.Clear();
        ground!.Draw(frame, TilesInView.Find(camera, frame.ScreenSize), order);
        order.AddFigure(0, MapDrawing.PlaceOfPerson.Y);
        order.Sort();

        for (int index = 0; index < order.Count; index++)
        {
            if (!ground.DrawStanding(frame, order[index]))
            {
                DrawPerson(frame);
            }
        }
    }

    private void DrawPerson(Frame frame)
    {
        if (!files!.IsPixelArt)
        {
            people.Cartoon?.Draw(frame, MapDrawing.PlaceOfPerson);
            return;
        }

        if (people.Find(PictureView.FromAbove) is not ShownPicture person)
        {
            return;
        }

        // The left side is at a whole dot, as everything else on the map.
        float dotsPerTile = person.PixelsPerTile ?? files.PixelsPerTile;
        float left = -MathF.Floor(person.Size.X / 2f) / dotsPerTile;
        Vector2 size = person.Size / dotsPerTile;
        Vector2 middle = new(left + (size.X / 2f), (person.Ground / dotsPerTile) - (size.Y / 2f));
        frame.Draw(person.GetSprite(window.TilePixels / dotsPerTile) with
        {
            Position = new Vector3(MapDrawing.PlaceOfPerson + middle, 0f),
            Size = size,
            Layer = MapLayers.Standing,
        });
    }
}
