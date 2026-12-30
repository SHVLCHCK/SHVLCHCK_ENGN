// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What a meadow is made of on the graphics card. All views share it, because the many blades take a moment and much memory.</summary>
internal sealed class MeadowPlace
{
    /// <summary>The ground goes on to the horizon, where the haze is.</summary>
    private const float HalfLand = 420f;
    private const float PoleThickness = 0.07f;

    /// <summary>How far the blades reach. There are fewer and fewer toward the end, so that nobody sees it.</summary>
    private const float HalfGrass = 62f;
    private const float FullGrassRadius = 12f;
    private const float NoGrassRadius = 60f;
    private static readonly Color PoleColor = new(0.82f, 0.8f, 0.75f);
    private static readonly Color BarkTint = Color.White;

    private readonly SpaceMeadowEntry entry;
    private readonly Mesh ground;
    private readonly Mesh trunk;
    private readonly Mesh crown;
    private readonly Mesh bush;
    private readonly Mesh pole;
    private readonly Mesh ball;
    private readonly MeshCopies trunks;
    private readonly MeshCopies crowns;
    private readonly MeshCopies bushes;
    private readonly GrassField? field;
    private readonly Texture flag;
    private readonly Texture white;
    private readonly Texture ballPicture;

    public MeadowPlace(SpaceMeadowEntry entry, GraphicsDevice graphics, Texture white)
    {
        const int GroundSteps = 110;
        const int SmallerPictures = 5;
        this.entry = entry;
        this.white = white;
        Land = new MeadowLand(entry.HillHeight);
        ground = graphics.CreateMesh(Land.CreateMesh(HalfLand, GroundSteps));
        trunk = graphics.CreateMesh(MeadowShapes.CreateTrunk());
        crown = graphics.CreateMesh(MeadowShapes.CreateCrown());
        bush = graphics.CreateMesh(MeadowShapes.CreateBush());
        pole = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        ball = graphics.CreateMesh(MeshData.CreateBall(0.5f));
        flag = graphics.CreateTexture(MeadowShapes.PaintFlag(entry.FlagColor, Color.White), TextureFilter.Smooth, SmallerPictures);
        ballPicture = graphics.CreateTexture(PaintBall(entry.BallColor), TextureFilter.Smooth, SmallerPictures);
        List<MeshCopy> trees = Scatter(entry.Trees, nearest: 15f, farthest: 130f, entry.TreeColor, chance: 11);
        crowns = graphics.CreateMeshCopies([.. trees]);
        trunks = graphics.CreateMeshCopies([.. trees.Select(tree => tree with { Tint = BarkTint })]);
        bushes = graphics.CreateMeshCopies([.. Scatter(entry.Bushes, nearest: 12f, farthest: 70f, entry.BushColor, chance: 23)]);
        field = entry.BladesPerUnit > 0f
            ? graphics.CreateGrassField(Land.CreateMesh(HalfGrass, steps: 60), new GrassPlan { BladesPerUnit = entry.BladesPerUnit, FindAmount = FindGrass })
            : null;
    }

    public MeadowLand Land { get; }

    /// <summary>Draws all of it.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="look">What the grass looks like.</param>
    /// <param name="wind">The wind.</param>
    /// <param name="pushes">What goes through the grass.</param>
    /// <param name="marks">Whether the ground shows what went over it.</param>
    public void Draw(Frame frame, GrassLook look, Wind wind, ReadOnlySpan<GrassPush> pushes, GroundMarks marks)
    {
        const float LightThroughLeaves = 0.3f;
        frame.Draw(new MeshInstance(ground, white) { Tint = entry.LandColor ?? look.GroundColor, Marks = marks });
        Sway tree = new(MeadowShapes.TreeHeight, Bend: 9f);
        frame.Draw(new CopiedMesh(trunk, white, trunks) { Wind = wind, Sway = tree });
        frame.Draw(new CopiedMesh(crown, white, crowns) { Wind = wind, Sway = tree with { Flutter = 0.07f }, LightFromBehind = LightThroughLeaves });
        frame.Draw(new CopiedMesh(bush, white, bushes)
        {
            Wind = wind,
            Sway = new Sway(MeadowShapes.BushHeight, Bend: 26f) { Flutter = 0.035f },
            LightFromBehind = LightThroughLeaves,
        });
        DrawFlag(frame, wind);

        if (field is not null)
        {
            frame.Draw(new Grass(field, look) { Wind = wind }, pushes);
        }
    }

    /// <summary>Draws the ball that somebody can roll.</summary>
    public void DrawBall(Frame frame, Vector3 position, Quaternion rotation)
    {
        frame.Draw(new MeshInstance(ball, ballPicture) { Position = position, Rotation = rotation, Scale = new Vector3(entry.BallWidth) });
    }

    private void DrawFlag(Frame frame, Wind wind)
    {
        const float ShownAbove = 0.06f;
        Vector3 foot = Land.FindPlace(entry.FlagX, entry.FlagZ);
        frame.Draw(new MeshInstance(pole, white)
        {
            Position = foot + new Vector3(0f, entry.PoleHeight / 2f, 0f),
            Scale = new Vector3(PoleThickness, entry.PoleHeight, PoleThickness),
            Tint = PoleColor,
        });
        float height = entry.PoleHeight * 0.28f;
        frame.Draw(new Flag(flag, foot + new Vector3(0f, entry.PoleHeight - ShownAbove, 0f), new Vector2(height * 1.5f, height)) { Wind = wind });
    }

    /// <summary>Puts copies around the middle, none in front of the camera and none too near to another.</summary>
    private List<MeshCopy> Scatter(int count, float nearest, float farthest, Color color, int chance)
    {
        const int MostTries = 40;
        const float FreeForNearest = 0.35f;
        RandomNumbers random = new(chance);
        List<MeshCopy> copies = [];

        for (int attempt = 0; attempt < count * MostTries && copies.Count < count; attempt++)
        {
            // The square makes more of them stand near, where they are seen.
            float share = random.NextFloat();
            float distance = float.Lerp(nearest, farthest, share * share);
            (float sine, float cosine) = MathF.SinCos(random.NextFloat(0f, MathF.Tau));
            Vector3 place = Land.FindPlace(cosine * distance, sine * distance);
            float size = random.NextFloat(0.75f, 1.35f);
            float turn = random.NextFloat(0f, MathF.Tau);
            float light = random.NextFloat(0.8f, 1.05f);

            if (copies.TrueForAll(other => Vector3.Distance(other.Position, place) > nearest * FreeForNearest))
            {
                copies.Add(new MeshCopy(place)
                {
                    Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn),
                    Scale = new Vector3(size, size * random.NextFloat(0.9f, 1.15f), size),
                    Tint = Color.Blend(Color.Black, color, MathF.Min(light, 1f)),
                });
            }
        }

        return copies;
    }

    private static float FindGrass(Vector3 place)
    {
        float share = (new Vector2(place.X, place.Z).Length() - FullGrassRadius) / (NoGrassRadius - FullGrassRadius);
        float left = 1f - Math.Clamp(share, 0f, 1f);
        return left * left;
    }

    /// <summary>Paints stripes from the top of the ball to its bottom, so that one sees it roll.</summary>
    private static Image PaintBall(Color color)
    {
        const int Width = 128;
        const int Height = 64;
        const int Stripes = 6;
        Image image = new(Width, Height);

        for (int index = 0; index < Width * Height; index++)
        {
            image.SetPixel(index % Width, index / Width, (index % Width) * Stripes / Width % 2 == 0 ? color : Color.White);
        }

        return image;
    }
}
