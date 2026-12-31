// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws the village: its ground, its houses made of plain shapes, those who live there, and her. It never changes the rules.</summary>
internal sealed class VillagePicture
{
    /// <summary>The camera looks a little above the ground.</summary>
    private const float LooksAbove = 0.6f;

    /// <summary>Each of the villagers begins to breathe this much later than the one before.</summary>
    private const float ShareBetweenTwo = 0.382f;

    private readonly VillageFile file;
    private readonly GraphicsDevice graphics;
    private readonly Light light;
    private readonly WorldEffects worldEffects = new();
    private readonly FigurePainter painter;
    private readonly HeroineFigure heroine;
    private readonly MeshInstance[] ground;
    private readonly Lamp[] lamps;
    private readonly (string Word, Vector2 Place, PersonFigure Figure)[] villagers;
    private readonly MeshInstance[] scenery;

    /// <summary>For each building, its shape at each size, where 0 is the empty place. A frame must not make a new text to find one.</summary>
    private readonly MeshInstance[][][] places;
    private readonly Dictionary<PieceShape, Mesh> meshes = [];
    private readonly Dictionary<Color, Material> materials = [];
    private FollowCamera camera;
    private VillageVisit? shownVisit;

    /// <param name="rules">What the village is.</param>
    /// <param name="look">How she looks.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    public VillagePicture(VillageRules rules, LookFile look, PictureShelf shelf, GameData data, GraphicsDevice graphics)
    {
        file = rules.File;
        this.graphics = graphics;
        light = file.Light.CreateLight();
        painter = new FigurePainter(graphics);
        heroine = new HeroineFigure(look, FigureModel.Load(data, look.Heroine.Figure, look.Heroine.Movements, graphics));
        camera = new FollowCamera(file.Camera.Camera, FindTarget(VillageVisit.ToPlace(file.Start)));
        ground = CreateGround(shelf);
        lamps =
        [
            .. file.Lamps.Select(lamp => new Lamp(lamp.Reach)
            {
                Position = RoomShapes.ToWorld(VillageVisit.ToPlace(lamp.At), lamp.Height),
                Color = lamp.Color,
                Strength = lamp.Strength,
            }),
        ];
        villagers =
        [
            .. file.Villagers.Select((villager, number) => (
                villager.Word,
                VillageVisit.ToPlace(villager.At),
                new PersonFigure(
                    villager.Look, FigureModel.Load(data, villager.Look.Figure, villager.Look.Movements, graphics), number * ShareBetweenTwo % 1f))),
        ];

        scenery = [.. file.Scenery.SelectMany(thing => CreateModel(thing.Model, VillageVisit.ToPlace(thing.At)))];
        places =
        [
            .. file.Buildings.Select(building => (MeshInstance[][])
            [
                CreateModel("empty", VillageVisit.ToPlace(building.At)),
                .. building.Levels.Select(level => CreateModel(level.Model, VillageVisit.ToPlace(building.At))),
            ]),
        ];
    }

    /// <summary>The camera at the last step, which turns a click into a place on the ground.</summary>
    public Camera Camera => camera.GetCamera(1f);

    /// <summary>Moves all figures and the camera on by one step.</summary>
    /// <param name="visit">What happens in the village.</param>
    /// <param name="talker">The word for the villager who talks to her, or null.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(VillageVisit visit, string? talker, float seconds)
    {
        Enter(visit);
        Vector2 toViewer = RoomShapes.ToMap(-camera.UpOnScreen);

        foreach ((string word, Vector2 place, PersonFigure figure) in villagers)
        {
            figure.Step(place, visit.Feet, toViewer, word == talker, seconds);
        }

        heroine.Walk(visit.Feet, visit.PreviousFeet, visit.Heading, FindTool(visit), visit.Stay.Belongings, seconds);
        camera.Follow(FindTarget(visit.Feet), seconds);
    }

    /// <summary>Draws everything but the words.</summary>
    public void Draw(Frame frame, VillageVisit visit, float blend)
    {
        Enter(visit);
        Camera shown = camera.GetCamera(blend);
        worldEffects.DarkCorners = file.Light.DarkCorners;
        frame.Clear(file.Light.Background);
        frame.UseCamera(shown);
        frame.UseLight(light);
        frame.UseEffects(worldEffects);

        foreach (MeshInstance surface in ground)
        {
            frame.Draw(surface);
        }

        foreach (Lamp lamp in lamps)
        {
            frame.Draw(lamp);
        }

        DrawScenery(frame);
        DrawPlaces(frame, visit);
        FigureDrawing drawing = new(frame, camera.UpOnScreen, shown, blend);

        foreach ((_, Vector2 place, PersonFigure figure) in villagers)
        {
            figure.Draw(drawing, painter, place);
        }

        heroine.Draw(drawing, painter, RoomShapes.ToWorld(Vector2.Lerp(visit.PreviousFeet, visit.Feet, blend)));
    }

    private void DrawScenery(Frame frame)
    {
        foreach (MeshInstance piece in scenery)
        {
            frame.Draw(piece);
        }
    }

    private void DrawPlaces(Frame frame, VillageVisit visit)
    {
        for (int number = 0; number < file.Buildings.Count; number++)
        {
            VillageBuilding building = file.Buildings[number];
            int level = visit.Stay.State.GetLevel(building.Name);
            float risen = visit.Rising == building.Name ? visit.RisenShare : 1f;

            foreach (MeshInstance piece in places[number][level])
            {
                // A new house grows out of the ground.
                frame.Draw(risen >= 1f ? piece : piece with
                {
                    Position = piece.Position with { Y = piece.Position.Y * risen },
                    Scale = piece.Scale with { Y = piece.Scale.Y * MathF.Max(risen, 0.01f) },
                });
            }
        }
    }

    private void Enter(VillageVisit visit)
    {
        if (ReferenceEquals(visit, shownVisit))
        {
            return;
        }

        shownVisit = visit;
        heroine.Begin(visit.Feet, visit.Heading, FindTool(visit), visit.Stay.Belongings);
        camera.JumpTo(FindTarget(visit.Feet));
    }

    private static string FindTool(VillageVisit visit)
    {
        return visit.Stay.Files.Heroine.Tools[visit.Stay.Belongings.ToolNumber].Name;
    }

    /// <summary>The camera goes along with her, but never so far that much around the village is in the picture.</summary>
    private Vector3 FindTarget(Vector2 feet)
    {
        Vector2 size = new(file.Map.Rows[0].Length, file.Map.Rows.Count);
        Vector2 middle = size / 2f;
        Vector2 most = Vector2.Max((size - new Vector2(file.ShowsTiles[0], file.ShowsTiles[1])) / 2f, Vector2.Zero);
        return RoomShapes.ToWorld(Vector2.Clamp(feet, middle - most, middle + most), LooksAbove);
    }

    private MeshInstance[] CreateGround(PictureShelf shelf)
    {
        VillageGround look = file.Ground;
        Vector2 size = new(file.Map.Rows[0].Length, file.Map.Rows.Count);

        // The grass goes on beyond the edge of the map, so that no edge is seen.
        const float Beyond = 8f;
        List<MeshInstance> surfaces =
        [
            new(graphics.CreateMesh(CreateFlat(new Vector2(-Beyond), size + new Vector2(Beyond * 2f), 0f, look.TilesPerPicture)), shelf.Get(look.Picture)),
        ];

        foreach (IReadOnlyList<float> path in look.Paths)
        {
            MeshData shape = CreateFlat(new Vector2(path[0], path[1]), new Vector2(path[2], path[3]), 0.01f, look.TilesPerPicture);
            surfaces.Add(new MeshInstance(graphics.CreateMesh(shape), shelf.Get(look.PathPicture)));
        }

        return [.. surfaces];
    }

    /// <summary>A flat rectangle of ground, whose picture repeats.</summary>
    private static MeshData CreateFlat(Vector2 corner, Vector2 size, float height, float tilesPerPicture)
    {
        Span<MeshVertex> vertices = stackalloc MeshVertex[4];
        Vector2[] corners = [corner, corner + new Vector2(size.X, 0f), corner + size, corner + new Vector2(0f, size.Y)];

        for (int number = 0; number < corners.Length; number++)
        {
            vertices[number] = new MeshVertex(RoomShapes.ToWorld(corners[number], height), corners[number] / tilesPerPicture, Color.White);
        }

        ReadOnlySpan<int> indices = [0, 1, 2, 0, 2, 3];
        return new MeshData(vertices, indices);
    }

    private MeshInstance[] CreateModel(string name, Vector2 at)
    {
        return
        [
            .. file.Models[name].Select(piece =>
            {
                Vector3 size = new(piece.Size[0], piece.Size[1], piece.Size[2]);
                Vector2 place = at + new Vector2(piece.At[0], piece.At[2]);

                // A ball and a roof have their middle in another place than a box.
                float height = piece.At[1] + (piece.Shape == PieceShape.Roof ? 0f : size.Y / 2f);
                return new MeshInstance(FindMesh(piece.Shape), FindMaterial(piece.Color))
                {
                    Position = RoomShapes.ToWorld(place, height),
                    Scale = size,
                };
            }),
        ];
    }

    private Mesh FindMesh(PieceShape shape)
    {
        if (!meshes.TryGetValue(shape, out Mesh? mesh))
        {
            MeshData data = shape switch
            {
                PieceShape.Ball => MeshData.CreateBall(0.5f, sides: 16),
                PieceShape.Roof => CreateRoof(),
                _ => MeshData.CreateBox(Vector3.One),
            };
            mesh = graphics.CreateMesh(data);
            meshes.Add(shape, mesh);
        }

        return mesh;
    }

    private Material FindMaterial(Color color)
    {
        if (!materials.TryGetValue(color, out Material? material))
        {
            material = new Material { Color = color, Roughness = 1f };
            materials.Add(color, material);
        }

        return material;
    }

    /// <summary>A roof of the size 1 whose ridge goes from left to right. Its lower side is at the height 0.</summary>
    private static MeshData CreateRoof()
    {
        Vector3 frontLeft = new(-0.5f, 0f, 0.5f);
        Vector3 frontRight = new(0.5f, 0f, 0.5f);
        Vector3 backLeft = new(-0.5f, 0f, -0.5f);
        Vector3 backRight = new(0.5f, 0f, -0.5f);
        Vector3 ridgeLeft = new(-0.5f, 1f, 0f);
        Vector3 ridgeRight = new(0.5f, 1f, 0f);
        List<MeshVertex> vertices = [];
        List<int> indices = [];

        // Each side has its own corners, so that its light is even. Seen from outside, corners go counterclockwise.
        AddSide(frontLeft, frontRight, ridgeRight, ridgeLeft);
        AddSide(backRight, backLeft, ridgeLeft, ridgeRight);
        AddSide(frontRight, backRight, ridgeRight);
        AddSide(backLeft, frontLeft, ridgeLeft);
        return new MeshData([.. vertices], [.. indices]);

        void AddSide(params ReadOnlySpan<Vector3> corners)
        {
            int first = vertices.Count;

            foreach (Vector3 corner in corners)
            {
                vertices.Add(new MeshVertex(corner, Vector2.Zero, Color.White));
            }

            for (int corner = 2; corner < corners.Length; corner++)
            {
                indices.AddRange([first, first + corner - 1, first + corner]);
            }
        }
    }
}
