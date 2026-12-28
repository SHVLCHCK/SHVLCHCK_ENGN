// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Draws the solid things of a place with depth from a few simple shapes, which the program makes itself.</summary>
internal sealed class SolidThings
{
    private static readonly Color DoorColor = new(0.23f, 0.16f, 0.12f);
    private static readonly Color TrunkColor = new(0.36f, 0.25f, 0.17f);
    private static readonly Color DarkWindowColor = new(0.13f, 0.16f, 0.22f);
    private static readonly Color TireColor = new(0.07f, 0.07f, 0.08f);
    private static readonly Color TailLightColor = new(1f, 0.12f, 0.08f);

    private readonly Mesh box;
    private readonly Mesh ball;
    private readonly Mesh cone;
    private readonly Mesh roof;
    private readonly Texture white;

    public SolidThings(GraphicsDevice graphics, Texture white)
    {
        this.white = white;
        box = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        ball = graphics.CreateMesh(MeshData.CreateBall(0.5f));
        cone = graphics.CreateMesh(CreateCone(sides: 14));
        roof = graphics.CreateMesh(CreateRoof());
    }

    /// <summary>Draws a road whose upper side is at height 0. What is mirrored in it shines through its puddles.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="puddles">A picture for one square piece of the road, which is see-through where it mirrors.</param>
    /// <param name="road">The road.</param>
    /// <param name="length">How long it is.</param>
    /// <param name="layer">The layer.</param>
    public void DrawRoad(Frame frame, Texture puddles, RoadEntry road, float length, int layer)
    {
        const float Thickness = 0.01f;
        int pieces = (int)MathF.Ceiling(length / road.Width);

        for (int piece = 0; piece < pieces; piece++)
        {
            frame.Draw(new MeshInstance(box, puddles)
            {
                Position = new Vector3(0f, -Thickness / 2f, (piece - ((pieces - 1) / 2f)) * road.Width),
                Scale = new Vector3(road.Width, Thickness, road.Width),
                Layer = layer,
            });
        }
    }

    /// <summary>Draws a floor whose upper side is at height 0.</summary>
    public void DrawFloor(Frame frame, Texture tiles, float size)
    {
        const float Thickness = 0.2f;
        frame.Draw(new MeshInstance(box, tiles)
        {
            Position = new Vector3(0f, -Thickness / 2f, 0f),
            Scale = new Vector3(size, Thickness, size),
        });
    }

    /// <summary>Draws a thing.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="thing">The thing.</param>
    /// <param name="mirrorLayer">
    /// The layer for what a wet road mirrors: only what shines by itself, upside down below the ground. Null draws the thing itself.
    /// </param>
    public void Draw(Frame frame, SolidEntry thing, int? mirrorLayer = null)
    {
        Placement place = new(thing, mirrorLayer);

        switch (thing.Shape ?? SolidShape.Box)
        {
            case SolidShape.Ball:
                DrawPart(frame, ball, place, Vector3.Zero, Vector3.One, thing.Color, thing.OwnLight ?? 0f);
                break;

            case SolidShape.Cone:
                DrawPart(frame, cone, place, Vector3.Zero, Vector3.One, thing.Color, thing.OwnLight ?? 0f);
                break;

            case SolidShape.House:
                DrawHouse(frame, thing, place);
                break;

            case SolidShape.Tree:
                DrawTree(frame, thing, place);
                break;

            case SolidShape.TownHouse:
                DrawTownHouse(frame, thing, place);
                break;

            case SolidShape.StreetLamp:
                DrawStreetLamp(frame, thing, place);
                break;

            case SolidShape.Car:
                DrawCar(frame, thing, place);
                break;

            default:
                DrawPart(frame, box, place, Vector3.Zero, Vector3.One, thing.Color, thing.OwnLight ?? 0f);
                break;
        }
    }

    private void DrawHouse(Frame frame, SolidEntry house, in Placement place)
    {
        const float WallPart = 0.58f;
        DrawPart(frame, box, place, new Vector3(0f, (WallPart - 1f) / 2f, 0f), new Vector3(1f, WallPart, 1f), house.Color);
        DrawPart(frame, roof, place, new Vector3(0f, WallPart / 2f, 0f), new Vector3(1.18f, 1f - WallPart, 1.14f), house.RoofColor ?? house.Color);
        DrawPart(frame, box, place, new Vector3(-0.2f, -0.34f, 0.5f), new Vector3(0.2f, 0.32f, 0.03f), DoorColor);
        DrawPart(frame, box, place, new Vector3(0.2f, -0.24f, 0.5f), new Vector3(0.2f, 0.16f, 0.03f), DoorColor);
    }

    private void DrawTree(Frame frame, SolidEntry tree, in Placement place)
    {
        DrawPart(frame, box, place, new Vector3(0f, -0.35f, 0f), new Vector3(0.16f, 0.3f, 0.16f), TrunkColor);
        DrawPart(frame, cone, place, new Vector3(0f, 0.02f, 0f), new Vector3(1f, 0.56f, 1f), tree.Color);
        DrawPart(frame, cone, place, new Vector3(0f, 0.27f, 0f), new Vector3(0.72f, 0.46f, 0.72f), tree.Color);
    }

    /// <summary>Draws a house with a flat roof and rows of windows, of which some are lit. Its front looks along Z.</summary>
    private void DrawTownHouse(Frame frame, SolidEntry house, in Placement place)
    {
        const float WindowDistance = 1.7f;
        const float FloorHeight = 2.7f;
        int columns = Math.Max((int)MathF.Round(house.Width / WindowDistance), 1);
        int floors = Math.Max((int)MathF.Round(house.Height / FloorHeight), 1);
        int doorColumn = columns / 2;

        DrawPart(frame, box, place, Vector3.Zero, Vector3.One, house.Color);
        DrawPart(frame, box, place, new Vector3(0f, 0.5f, 0f), new Vector3(1.04f, 0.035f, 1.08f), house.RoofColor ?? house.Color);

        for (int index = 0; index < columns * floors; index++)
        {
            int column = index % columns;
            int floor = index / columns;
            bool isDoor = floor == 0 && column == doorColumn;
            bool isLit = !isDoor && house.LightColor is not null && IsWindowLit(house, index);
            float x = ((column + 0.5f) / columns) - 0.5f;
            float y = ((floor + (isDoor ? 0.4f : 0.52f)) / floors) - 0.5f;
            Vector3 size = new(0.5f / columns, (isDoor ? 0.78f : 0.52f) / floors, 0.02f);
            Color color = isDoor ? DoorColor : isLit ? house.LightColor!.Value : DarkWindowColor;
            DrawPart(frame, box, place, new Vector3(x, y, 0.5f), size, color, isLit ? house.OwnLight ?? 0f : 0f);
        }
    }

    /// <summary>Chooses about every third window, always the same ones.</summary>
    private static bool IsWindowLit(SolidEntry house, int index)
    {
        int number = unchecked(((int)(house.Z * 10f) * 7919) + ((int)(house.X * 10f) * 104729) + (index * 15485863));
        return (((uint)number >> 5) % 10) < 3;
    }

    /// <summary>Draws a post with an arm along Z, at whose end the bulb hangs.</summary>
    private void DrawStreetLamp(Frame frame, SolidEntry lamp, in Placement place)
    {
        DrawPart(frame, box, place, new Vector3(0f, 0f, -0.5f), new Vector3(0.5f, 1f, 0.09f), lamp.Color);
        DrawPart(frame, box, place, new Vector3(0f, 0.49f, 0f), new Vector3(0.45f, 0.02f, 1f), lamp.Color);
        DrawPart(frame, box, place, new Vector3(0f, 0.475f, 0.4f), new Vector3(1.5f, 0.03f, 0.42f), lamp.Color);
        DrawPart(
            frame, box, place, new Vector3(0f, 0.456f, 0.4f), new Vector3(1.2f, 0.012f, 0.34f), lamp.LightColor ?? lamp.Color, lamp.OwnLight ?? 0f);
    }

    /// <summary>Draws a car that drives along Z. Its tail lights are on.</summary>
    private void DrawCar(Frame frame, SolidEntry car, in Placement place)
    {
        DrawPart(frame, box, place, new Vector3(0f, -0.12f, 0f), new Vector3(1f, 0.4f, 1f), car.Color);
        DrawPart(frame, box, place, new Vector3(0f, 0.26f, -0.04f), new Vector3(0.84f, 0.4f, 0.52f), DarkWindowColor);
        DrawPart(frame, box, place, new Vector3(0f, 0.48f, -0.04f), new Vector3(0.86f, 0.05f, 0.5f), car.Color);

        for (int corner = 0; corner < 4; corner++)
        {
            float side = corner % 2 == 0 ? -1f : 1f;
            float end = corner < 2 ? -1f : 1f;
            DrawPart(frame, box, place, new Vector3(side * 0.44f, -0.34f, end * 0.31f), new Vector3(0.14f, 0.32f, 0.17f), TireColor);

            if (corner < 2)
            {
                DrawPart(
                    frame, box, place, new Vector3(side * 0.38f, -0.04f, -0.5f), new Vector3(0.18f, 0.1f, 0.012f), TailLightColor, car.OwnLight ?? 0f);
            }
        }
    }

    /// <summary>Draws one shape of a thing. Its place and size are parts of the whole thing, which goes from -0.5 to 0.5 in each direction.</summary>
    private void DrawPart(Frame frame, Mesh mesh, in Placement place, Vector3 offset, Vector3 size, Color color, float ownLight = 0f)
    {
        Vector3 position = place.Middle + Vector3.Transform(offset * place.Size, place.Rotation);

        if (place.MirrorLayer is not null)
        {
            if (ownLight == 0f)
            {
                return;
            }

            position.Y = -position.Y;
        }

        frame.Draw(new MeshInstance(mesh, white)
        {
            Position = position,
            Rotation = place.Rotation,
            Scale = size * place.Size,
            Tint = color,
            OwnLight = ownLight,
            Layer = place.MirrorLayer ?? 0,
        });
    }

    /// <summary>Makes a cone that is as high and wide as 1, with flat sides.</summary>
    private static MeshData CreateCone(int sides)
    {
        List<MeshVertex> corners = [];
        Vector3 top = new(0f, 0.5f, 0f);
        Vector3 bottom = new(0f, -0.5f, 0f);

        for (int side = 0; side < sides; side++)
        {
            Vector3 left = FindRim(side);
            Vector3 right = FindRim(side + 1);
            AddTriangle(corners, top, left, right);
            AddTriangle(corners, bottom, right, left);
        }

        return ToMesh(corners);

        Vector3 FindRim(int side)
        {
            (float sine, float cosine) = MathF.SinCos(MathF.Tau * side / sides);
            return new Vector3(sine * 0.5f, -0.5f, cosine * 0.5f);
        }
    }

    /// <summary>Makes a roof that is as high, wide and deep as 1. Its ridge goes from left to right.</summary>
    private static MeshData CreateRoof()
    {
        List<MeshVertex> corners = [];
        Vector3 ridgeLeft = new(-0.5f, 0.5f, 0f);
        Vector3 ridgeRight = new(0.5f, 0.5f, 0f);
        Vector3 frontLeft = new(-0.5f, -0.5f, 0.5f);
        Vector3 frontRight = new(0.5f, -0.5f, 0.5f);
        Vector3 backLeft = new(-0.5f, -0.5f, -0.5f);
        Vector3 backRight = new(0.5f, -0.5f, -0.5f);
        AddTriangle(corners, ridgeLeft, frontLeft, frontRight);
        AddTriangle(corners, ridgeLeft, frontRight, ridgeRight);
        AddTriangle(corners, ridgeRight, backRight, backLeft);
        AddTriangle(corners, ridgeRight, backLeft, ridgeLeft);
        AddTriangle(corners, ridgeLeft, backLeft, frontLeft);
        AddTriangle(corners, ridgeRight, frontRight, backRight);
        AddTriangle(corners, frontLeft, backLeft, backRight);
        AddTriangle(corners, frontLeft, backRight, frontRight);
        return ToMesh(corners);
    }

    /// <summary>Adds a triangle that is seen from the side on which its corners go around against the clock.</summary>
    private static void AddTriangle(List<MeshVertex> corners, Vector3 first, Vector3 second, Vector3 third)
    {
        Vector3 normal = Vector3.Normalize(Vector3.Cross(second - first, third - first));

        foreach (Vector3 corner in (ReadOnlySpan<Vector3>)[first, second, third])
        {
            corners.Add(new MeshVertex(corner, Vector2.Zero, Color.White) { Normal = normal });
        }
    }

    private static MeshData ToMesh(List<MeshVertex> corners)
    {
        return new MeshData([.. corners], [.. Enumerable.Range(0, corners.Count)]);
    }

    /// <summary>Where a thing is, from its entry.</summary>
    private readonly record struct Placement
    {
        public Placement(SolidEntry thing, int? mirrorLayer)
        {
            MirrorLayer = mirrorLayer;
            Size = new Vector3(thing.Width, thing.Height, thing.Depth ?? thing.Width);
            Middle = new Vector3(thing.X, (thing.Bottom ?? 0f) + (thing.Height / 2f), thing.Z);
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(thing.TurnDegrees ?? 0f));
        }

        /// <summary>The layer for the mirrored lights of the thing, or null for the thing itself.</summary>
        public int? MirrorLayer { get; }

        public Vector3 Middle { get; }

        public Vector3 Size { get; }

        public Quaternion Rotation { get; }
    }
}
