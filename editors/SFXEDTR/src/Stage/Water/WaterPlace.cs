// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What a place with water is made of, before it is on the graphics card.</summary>
internal sealed record WaterPlaceShape
{
    /// <summary>The ground, also the one below the water.</summary>
    public required MeshData Ground { get; init; }

    /// <summary>The picture of the ground, whose colors the ground changes.</summary>
    public required Image GroundPicture { get; init; }

    /// <summary>Everything that stands on the ground.</summary>
    public required MeshData Things { get; init; }

    /// <summary>The outline of the water at height 0. It reaches a little into the shore, which hides its edge.</summary>
    public required MeshData Water { get; init; }

    /// <summary>Whether there is water at an X and Z, and no rock or post.</summary>
    public required Func<Vector2, bool> IsWater { get; init; }

    /// <summary>How far the water reaches from the middle along X and along Z.</summary>
    public required Vector2 Reach { get; init; }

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

/// <summary>A place with water: a lake, a pool or a yard with puddles.</summary>
internal sealed class WaterPlace
{
    private const int SmallerPictures = 8;

    private readonly WaterPlaceShape shape;
    private readonly SpaceWaterEntry entry;
    private readonly Mesh ground;
    private readonly Mesh things;
    private readonly Texture groundPicture;
    private readonly Texture white;

    public WaterPlace(SpaceWaterEntry entry, GraphicsDevice graphics, Texture white)
    {
        this.entry = entry;
        this.white = white;
        shape = entry.Shape switch
        {
            WaterShape.Pool => PoolShape.Create(entry.Height),
            WaterShape.Puddles => PuddleShape.Create(entry.Height),
            _ => LakeShape.Create(),
        };
        ground = graphics.CreateMesh(shape.Ground);
        things = graphics.CreateMesh(shape.Things);
        Water = graphics.CreateMesh(shape.Water);
        groundPicture = graphics.CreateTexture(shape.GroundPicture, TextureFilter.Smooth, SmallerPictures);
    }

    /// <summary>The outline of the water.</summary>
    public Mesh Water { get; }

    /// <summary>Whether a ring can begin at an X and Z.</summary>
    public bool IsWater(Vector2 place)
    {
        return shape.IsWater(place);
    }

    /// <summary>Makes rings that run on the water of this place.</summary>
    public WaterRings CreateRings()
    {
        return new WaterRings(-shape.Reach, shape.Reach * 2f, entry.RingCellSize, shape.IsWater);
    }

    /// <summary>Draws everything but the water.</summary>
    public void Draw(Frame frame)
    {
        frame.Draw(new MeshInstance(ground, groundPicture));
        frame.Draw(new MeshInstance(things, white));
    }
}
