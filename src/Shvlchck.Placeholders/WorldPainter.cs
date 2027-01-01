// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Placeholders;

/// <summary>Draws blocks and balls in open worlds in 3D, and their daylight. Rooms with walls have a <see cref="RoomPainter"/>.</summary>
public sealed class WorldPainter
{
    /// <summary>How many bright and dark pieces go around a ball.</summary>
    private const int BallPieces = 4;

    private readonly Texture ballPattern;
    private readonly Sky sky;
    private readonly Haze haze;
    private readonly Light sun;

    /// <summary>Reads how the worlds look, and puts what they need on the graphics card.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake.</exception>
    public WorldPainter(GameData data, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(graphics);
        Graphics = graphics;
        WorldsLook look = data.Read(WorldsLook.FileName, WorldsLook.Format);
        Cube = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        Ball = graphics.CreateMesh(MeshData.CreateBall(0.5f, sides: 48));
        ballPattern = graphics.CreateTexture(CreateBallPattern(look.BallPattern), TextureFilter.Pixelated);
        White = graphics.White;
        sky = new Sky { TopColor = look.SkyTop, HorizonColor = look.Horizon, GroundColor = look.BelowHorizon };
        haze = new Haze { StartDistance = look.HazeStart, HalfDistance = look.HazeHalf };
        sun = new Light
        {
            Direction = look.SunDirection.ToVector(),
            Strength = look.SunStrength,
            AmbientStrength = look.ShadeStrength,
            ShadowDistance = look.ShadowDistance,
        };
    }

    internal GraphicsDevice Graphics { get; }

    /// <summary>A box whose sides are one unit long. Every block is this box with another size and color.</summary>
    public Mesh Cube { get; }

    /// <summary>A ball that is one unit wide.</summary>
    public Mesh Ball { get; }

    /// <summary>A picture without a picture, for shapes that have only a color.</summary>
    public Texture White { get; }

    /// <summary>Gives a picture its sky, its haze and its sun. A game with a sky of its own leaves this out.</summary>
    public void UseDaylight(Frame frame)
    {
        frame.UseSky(sky);
        frame.UseHaze(haze);
        frame.UseLight(sun);
    }

    /// <summary>Draws a block that stands still.</summary>
    public void DrawBlock(Frame frame, WorldBlock block)
    {
        DrawBox(frame, block.Middle.ToVector(), block.Size.ToVector(), block.Color);
    }

    /// <summary>Draws a box.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="middle">Its middle.</param>
    /// <param name="size">How wide, high and deep it is.</param>
    /// <param name="color">The color.</param>
    /// <param name="turn">How it is turned, or null for not at all.</param>
    /// <param name="glows">Whether it has its full color in the dark too.</param>
    public void DrawBox(Frame frame, Vector3 middle, Vector3 size, Color color, Quaternion? turn = null, bool glows = false)
    {
        frame.Draw(new MeshInstance(Cube, White)
        {
            Position = middle,
            Rotation = turn ?? Quaternion.Identity,
            Scale = size,
            Tint = color,
            IsLit = !glows,
        });
    }

    /// <summary>Draws a box that is a fixed part of something that turns, such as the cabin of a car.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="whole">The middle of the whole thing, and how it is turned.</param>
    /// <param name="place">Where the part is in it.</param>
    /// <param name="size">How wide, high and deep the part is.</param>
    /// <param name="color">The color.</param>
    public void DrawPart(Frame frame, (Vector3 Middle, Quaternion Turn) whole, Vector3 place, Vector3 size, Color color)
    {
        DrawBox(frame, whole.Middle + Vector3.Transform(place, whole.Turn), size, color, whole.Turn);
    }

    /// <summary>Draws a ball with bright and dark pieces, so that one sees how it rolls.</summary>
    public void DrawBall(Frame frame, Vector3 middle, float radius, Color color, Quaternion turn)
    {
        frame.Draw(new MeshInstance(Ball, ballPattern) { Position = middle, Rotation = turn, Scale = new Vector3(2f * radius), Tint = color });
    }

    /// <summary>Draws somebody as a box with a mark on the side to which they face.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="ground">The middle of the ground below them.</param>
    /// <param name="size">How wide, high and deep they are.</param>
    /// <param name="color">The color.</param>
    /// <param name="mark">The color of the mark.</param>
    /// <param name="direction">Where they face.</param>
    public void DrawSomebody(Frame frame, Vector3 ground, Vector3 size, Color color, Color mark, Vector3 direction)
    {
        const float MarkSize = 0.15f;
        Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-direction.X, -direction.Z));
        (Vector3, Quaternion) whole = (ground + new Vector3(0f, size.Y / 2f, 0f), turn);
        DrawPart(frame, whole, Vector3.Zero, size, color);
        DrawPart(frame, whole, new Vector3(0f, size.Y * 0.25f, -size.Z / 2f), new Vector3(size.X * 0.5f, MarkSize, MarkSize), mark);
    }

    /// <summary>Makes a shape of triangles that each have a color, such as the land around a road.</summary>
    public Mesh CreateMesh(IEnumerable<(Vector3 First, Vector3 Second, Vector3 Third, Color Color)> triangles)
    {
        MeshVertex[] corners =
        [
            .. triangles.SelectMany(triangle => new[] { triangle.First, triangle.Second, triangle.Third }
                .Select(corner => new MeshVertex(corner, Vector2.Zero, triangle.Color))),
        ];
        return Graphics.CreateMesh(new MeshData(corners, [.. Enumerable.Range(0, corners.Length)]));
    }

    /// <summary>Makes a flat rectangle, such as the surface of a lake. Its middle is at zero.</summary>
    /// <param name="size">How far it goes along X and along Z.</param>
    public Mesh CreateArea(Vector2 size)
    {
        Vector3 farLeft = new(-size.X / 2f, 0f, -size.Y / 2f);
        Vector3 nearRight = -farLeft;
        Vector3 farRight = farLeft with { X = nearRight.X };
        Vector3 nearLeft = nearRight with { X = farLeft.X };
        return CreateMesh([(farLeft, nearLeft, nearRight, Color.White), (farLeft, nearRight, farRight, Color.White)]);
    }

    private static Image CreateBallPattern(float strength)
    {
        Image pattern = new(BallPieces, 2);

        for (int place = 0; place < BallPieces * 2; place++)
        {
            (int row, int column) = Math.DivRem(place, BallPieces);
            pattern.SetPixel(column, row, (row + column) % 2 == 0 ? Color.White : Color.Blend(Color.White, Color.Black, strength));
        }

        return pattern;
    }
}
