// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Draws what is behind the effects. All views share it, so its pictures are on the graphics card only once.</summary>
internal sealed class Backdrops
{
    private const int WallLayer = -10;
    private const int GroundLayer = -10;
    private const int PathLayer = -9;
    private const int ThingsLayer = -1;

    /// <summary>A wall is larger than any view, so that shaking never shows its end.</summary>
    private const float WallSize = 400f;

    /// <summary>How many pieces of ground lie side by side, so that they fill a view of any width.</summary>
    private const int GroundsPerSide = 9;

    private readonly SpriteSheet plain;
    private readonly SpriteSheet grounds;
    private readonly SpriteSheet things;
    private readonly AnimationPicture figurePicture;
    private readonly AnimationPlayer figure;
    private readonly Mesh box;
    private readonly Texture white;
    private readonly Texture tiles;

    public Backdrops(BackdropsFile file, GameData data, GraphicsDevice graphics, int stepsPerSecond)
    {
        File = file;
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = graphics.CreateTexture(whitePixel);
        plain = new SpriteSheet(white, pixelsPerUnit: 1f);
        grounds = LoadSheet("art/grounds.png");
        things = LoadSheet("art/things.png");
        AnimationSheet animations = AnimationSheet.Load(data, "animations/heroine.json", "stand-down");
        figurePicture = new AnimationPicture(animations, graphics);
        figure = new AnimationPlayer(animations, "stand-down", stepsPerSecond);
        box = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        tiles = graphics.CreateTexture(PaintTiles(file.Floor), TextureFilter.Pixelated);

        SpriteSheet LoadSheet(string name)
        {
            return new SpriteSheet(graphics.CreateTexture(Image.Load(data, name), TextureFilter.Pixelated), file.Place.PixelsPerUnit);
        }
    }

    public BackdropsFile File { get; }

    /// <summary>Lets the figure breathe. Call it once in every step.</summary>
    public void Step()
    {
        figure.Step();
    }

    /// <summary>Draws a plain wall.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="wall">The wall.</param>
    /// <param name="isLit">
    /// Whether the light of the wall is used for the whole picture. Without lamps it is not, because dust would be black in the dark. Then
    /// only the wall is as dark as that light makes it.
    /// </param>
    public void DrawWall(Frame frame, WallEntry wall, bool isLit)
    {
        Color light = isLit ? Color.White : wall.Light;
        Color color = new(wall.Wall.Red * light.Red, wall.Wall.Green * light.Green, wall.Wall.Blue * light.Blue);
        frame.Draw(new Sprite(plain) { Size = new Vector2(WallSize), Tint = color, Layer = WallLayer });
    }

    public void DrawPlace(Frame frame)
    {
        PlaceEntry place = File.Place;
        DrawGround(frame, ToRegion(place.Ground), GroundLayer, GroundsPerSide);
        DrawGround(frame, ToRegion(place.Path), PathLayer, lines: 1);

        foreach (ThingEntry thing in place.Things)
        {
            PixelRegion region = ToRegion(thing.Area);
            float height = region.Height / place.PixelsPerUnit;
            frame.Draw(new Sprite(things)
            {
                Region = region,
                Position = new Vector3(thing.X, thing.Y + (height / 2f), 0f),
                Layer = ThingsLayer,
            });
        }

        frame.Draw(figurePicture.CreateSprite(figure.Cell, new Vector2(place.Figure.X, place.Figure.Y)) with { Layer = ThingsLayer });
    }

    public void DrawFloor(Frame frame)
    {
        FloorEntry floor = File.Floor;
        const float Thickness = 0.2f;
        frame.Draw(new MeshInstance(box, tiles)
        {
            Position = new Vector3(0f, -Thickness / 2f, 0f),
            Scale = new Vector3(floor.Size, Thickness, floor.Size),
        });

        foreach (BoxEntry entry in floor.Boxes)
        {
            frame.Draw(new MeshInstance(box, white)
            {
                Position = new Vector3(entry.X, entry.Height / 2f, entry.Z),
                Scale = new Vector3(entry.Width, entry.Height, entry.Width),
                Tint = entry.Color,
            });
        }
    }

    private void DrawGround(Frame frame, PixelRegion region, int layer, int lines)
    {
        Vector2 size = new Vector2(region.Width, region.Height) / File.Place.PixelsPerUnit;
        int piecesInLine = lines == 1 ? GroundsPerSide * 2 : GroundsPerSide;

        for (int line = 0; line < lines; line++)
        {
            for (int piece = 0; piece < piecesInLine; piece++)
            {
                Vector2 middle = new((piece - ((piecesInLine - 1) / 2f)) * size.X, (line - ((lines - 1) / 2f)) * size.Y);
                frame.Draw(new Sprite(grounds) { Region = region, Position = new Vector3(middle, 0f), Layer = layer });
            }
        }
    }

    private static PixelRegion ToRegion(IReadOnlyList<int> area)
    {
        return area.Count == 4
            ? new PixelRegion(area[0], area[1], area[2], area[3])
            : throw new ShvlchckException("SHV3001", $"{BackdropsFile.FileName}: An area needs four numbers: left, top, width and height.");
    }

    private static Image PaintTiles(FloorEntry floor)
    {
        Image image = new(floor.TilesPerSide, floor.TilesPerSide);

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                image.SetPixel(x, y, (x + y) % 2 == 0 ? floor.LightTile : floor.DarkTile);
            }
        }

        return image;
    }
}
