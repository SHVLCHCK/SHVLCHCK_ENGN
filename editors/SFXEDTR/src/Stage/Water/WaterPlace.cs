// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What a place with water is made of, before it is on the graphics card.</summary>
internal sealed record WaterPlaceShape
{
    /// <summary>The ground, also the one below the water. An open sea has none.</summary>
    public MeshData? Ground { get; init; }

    /// <summary>The picture of the ground, whose colors the ground changes.</summary>
    public Image? GroundPicture { get; init; }

    /// <summary>Everything that stands on the ground.</summary>
    public IReadOnlyList<MeshData> Things { get; init; } = [];

    /// <summary>
    /// The outline of the water at height 0, or the surface of a river. It reaches a little into the shore, which hides its edge. A sea has none,
    /// because it is everywhere.
    /// </summary>
    public MeshData? Water { get; init; }

    /// <summary>The way that the water flows, or null when it stands still.</summary>
    public River? River { get; init; }

    /// <summary>The foot of the waterfall, or null when there is none.</summary>
    public RiverPlace? Fall { get; init; }

    /// <summary>What floats there.</summary>
    public IReadOnlyList<FloatingPlan> Floats { get; init; } = [];

    /// <summary>What the things that float cannot go through.</summary>
    public IReadOnlyList<SolidTriangle> Solid { get; init; } = [];

    /// <summary>Whether there is water at an X and Z, and no rock or post.</summary>
    public required Func<Vector2, bool> IsWater { get; init; }

    /// <summary>The corner of the area in which rings run that has the smallest X and Z.</summary>
    public required Vector2 Corner { get; init; }

    /// <summary>How far rings run along X and along Z.</summary>
    public required Vector2 Size { get; init; }

    /// <summary>Makes a flat outline with four corners at height 0.</summary>
    /// <param name="reach">How far it reaches from the middle along X and along Z.</param>
    public static MeshData CreateSheet(Vector2 reach)
    {
        ShapeBuilder shape = new();
        shape.AddQuad(
            new Vector3(-reach.X, 0f, reach.Y),
            new Vector3(reach.X, 0f, reach.Y),
            new Vector3(reach.X, 0f, -reach.Y),
            new Vector3(-reach.X, 0f, -reach.Y),
            Color.White);
        return shape.CreateMesh();
    }
}

/// <summary>A place with water: a lake, a pool, a yard with puddles, a sea or a river.</summary>
internal sealed class WaterPlace
{
    private const int SmallerPictures = 8;

    private readonly WaterPlaceShape shape;
    private readonly SpaceWaterEntry entry;
    private readonly GraphicsDevice graphics;
    private readonly Mesh? ground;
    private readonly Mesh[] things;
    private readonly Texture? groundPicture;
    private readonly Texture white;

    public WaterPlace(SpaceWaterEntry entry, GraphicsDevice graphics, Texture white)
    {
        this.entry = entry;
        this.white = white;
        this.graphics = graphics;
        shape = entry.Shape switch
        {
            WaterShape.Pool => PoolShape.Create(entry.Height),
            WaterShape.Puddles => PuddleShape.Create(entry.Height),
            WaterShape.Sea => SeaShape.Create(),
            WaterShape.River => RiverShape.Create(),
            _ => LakeShape.Create(),
        };
        ground = shape.Ground is null ? null : graphics.CreateMesh(shape.Ground);
        things = [.. shape.Things.Select(graphics.CreateMesh)];
        Water = shape.Water is null ? null : graphics.CreateMesh(shape.Water);
        groundPicture = shape.GroundPicture is null ? null : graphics.CreateTexture(shape.GroundPicture, TextureFilter.Smooth, SmallerPictures);
    }

    /// <summary>The outline of the water, or null for a sea.</summary>
    public Mesh? Water { get; }

    /// <summary>The way that the water flows, or null when it stands still.</summary>
    public River? River => shape.River;

    /// <summary>The foot of the waterfall, or null when there is none.</summary>
    public RiverPlace? Fall => shape.Fall;

    /// <summary>Whether things float here, so that somebody can throw in balls too.</summary>
    public bool HasFloats => shape.Floats.Count > 0;

    /// <summary>Whether a ring can begin at an X and Z.</summary>
    public bool IsWater(Vector2 place)
    {
        return shape.IsWater(place);
    }

    /// <summary>Makes rings that run on the water of this place.</summary>
    public WaterRings CreateRings()
    {
        return new WaterRings(shape.Corner, shape.Size, entry.RingCellSize, shape.IsWater);
    }

    /// <summary>Makes everything that floats here.</summary>
    /// <param name="findWater">Gives the water at an X and Z.</param>
    public FloatingThings CreateThings(Func<Vector2, WaterPoint?> findWater)
    {
        return new FloatingThings(shape, graphics, white, findWater);
    }

    /// <summary>Draws everything but the water.</summary>
    public void Draw(Frame frame)
    {
        if (ground is not null && groundPicture is not null)
        {
            frame.Draw(new MeshInstance(ground, groundPicture));
        }

        foreach (Mesh thing in things)
        {
            frame.Draw(new MeshInstance(thing, white));
        }
    }
}
