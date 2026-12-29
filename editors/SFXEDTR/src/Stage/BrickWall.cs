// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What all rows of bricks share: their pictures, and the solid ones with their pieces.</summary>
internal sealed class BrickWall
{
    /// <summary>So large that nobody sees single pixels.</summary>
    private const int FinePixelsPerUnit = 128;

    private readonly Dictionary<BrickEntry, Look> looks = new(ReferenceEqualityComparer.Instance);
    private readonly Mesh whole;

    /// <summary>Paints the bricks and cuts the solid ones, which takes a moment.</summary>
    /// <param name="entry">What is known about them.</param>
    /// <param name="pixelsPerUnit">How large the pixels of pixel art are.</param>
    /// <param name="graphics">The connection to the graphics card.</param>
    public BrickWall(BricksEntry entry, int pixelsPerUnit, GraphicsDevice graphics)
    {
        Entry = entry;
        Vector3 size = new(entry.Width, entry.Height, entry.Depth);
        MeshData box = MeshData.CreateBox(size);
        whole = graphics.CreateMesh(box);
        Vector3 hit = new(0f, -entry.Height / 2f, 0f);

        foreach (BrickEntry brick in entry.Row)
        {
            Vector2 side = new(entry.Width, entry.Height);
            Texture fine = graphics.CreateTexture(BrickPicture.Paint(brick, side, FinePixelsPerUnit));
            Texture pixels = graphics.CreateTexture(BrickPicture.Paint(brick, side, pixelsPerUnit), TextureFilter.Pixelated);
            looks.Add(brick, new Look(
                new SpriteSheet(fine, FinePixelsPerUnit),
                new SpriteSheet(pixels, pixelsPerUnit),
                new BrokenMesh(graphics, box, brick.Material, hit, Color.White, chance: 0.4f)));
        }
    }

    public BricksEntry Entry { get; }

    /// <summary>Gives the pieces into which a solid brick breaks.</summary>
    public BrokenMesh GetPieces(BrickEntry brick)
    {
        return looks[brick].Pieces;
    }

    /// <summary>Gives a flat brick.</summary>
    public Sprite CreateSprite(BrickEntry brick, Vector2 middle, bool isPixelArt)
    {
        Look look = looks[brick];
        return new Sprite(isPixelArt ? look.Pixels : look.Fine) { Position = new Vector3(middle, 0f) };
    }

    /// <summary>Gives a solid brick.</summary>
    public MeshInstance CreateMesh(BrickEntry brick, Vector2 middle, bool isPixelArt)
    {
        Look look = looks[brick];
        return new MeshInstance(whole, (isPixelArt ? look.Pixels : look.Fine).Texture) { Position = new Vector3(middle, 0f) };
    }

    private sealed record Look(SpriteSheet Fine, SpriteSheet Pixels, BrokenMesh Pieces);
}
