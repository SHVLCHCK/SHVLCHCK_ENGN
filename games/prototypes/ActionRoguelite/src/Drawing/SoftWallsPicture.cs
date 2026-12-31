// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.ActionRoguelite.Digging;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws the walls that break. Each tile is a block of its own, which falls into solid pieces of earth.</summary>
internal sealed class SoftWallsPicture
{
    /// <summary>A block that was hit trembles for this long, and moves this far, in tiles.</summary>
    private const float SecondsOfTrembling = 0.18f;
    private const float Trembling = 0.03f;
    private const float TremblesPerSecond = 28f;

    /// <summary>A block is a little smaller than its tile, so that its sides do not flicker where it touches a wall.</summary>
    private const float Gap = 0.004f;

    private readonly Block[] blocks;
    private readonly float middle;

    /// <param name="walls">The tiles.</param>
    /// <param name="look">How they look.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    public SoftWallsPicture(IEnumerable<TileMark> walls, SoftWallLook look, GameData data, GraphicsDevice graphics)
    {
        middle = look.Height / 2f;
        MeshData shape = MeshData.CreateBox(new Vector3(1f - Gap, look.Height, 1f - Gap));
        Mesh mesh = graphics.CreateMesh(shape);
        Texture picture = graphics.CreateTexture(Image.Load(data, look.Picture), smallerCopies: 4);
        blocks =
        [
            .. walls.Select((tile, index) => new Block(
                new MeshInstance(mesh, picture) { Position = FindMiddle(tile) },
                new BrokenMesh(graphics, shape, BreakMaterial.Earth, new Vector3(0f, 0f, 0.5f), look.Inside, FindChance(index), look.Pieces))),
        ];
    }

    /// <summary>Lets all of them stand again, because another visit begins.</summary>
    public void Restore()
    {
        foreach (Block block in blocks)
        {
            block.Look.Restore();
            block.Look.BreaksInto = block.Pieces;
            block.SecondsSinceHit = SecondsOfTrembling;
        }
    }

    /// <summary>Gives the middle of a block in the world.</summary>
    public Vector3 GetPlace(int tile)
    {
        return blocks[tile].Whole.Position;
    }

    /// <summary>Lets a block tremble, and prepares it for an effect that breaks it.</summary>
    /// <returns>What an effect can change.</returns>
    public FigureLook Hit(int tile)
    {
        Block block = blocks[tile];
        block.SecondsSinceHit = 0f;
        block.Look.Remember([block.Whole]);
        return block.Look;
    }

    public void Step(float seconds)
    {
        foreach (Block block in blocks)
        {
            block.SecondsSinceHit = MathF.Min(block.SecondsSinceHit + seconds, SecondsOfTrembling);
        }
    }

    public void Draw(Frame frame, SoftWalls walls)
    {
        for (int tile = 0; tile < blocks.Length; tile++)
        {
            Block block = blocks[tile];
            float left = 1f - (block.SecondsSinceHit / SecondsOfTrembling);
            float aside = left * Trembling * MathF.Sin(block.SecondsSinceHit * TremblesPerSecond * MathF.Tau);

            // The effect breaks it one step after the rules opened the way, so until then it is still whole.
            if (!walls.IsBroken(tile) || block.Look.IsGone || block.SecondsSinceHit < SecondsOfTrembling)
            {
                block.Look.Draw(frame, block.Whole with { Position = block.Whole.Position + (Vector3.UnitX * aside) });
            }
        }
    }

    private Vector3 FindMiddle(TileMark tile)
    {
        return RoomShapes.ToWorld(new Vector2(tile.Column + 0.5f, tile.Row + 0.5f), middle);
    }

    /// <summary>Two blocks side by side do not break in the same way.</summary>
    private static float FindChance(int index)
    {
        const float ShareBetweenTwo = 0.382f;
        return index * ShareBetweenTwo % 1f;
    }

    private sealed class Block(MeshInstance whole, BrokenMesh pieces)
    {
        public MeshInstance Whole { get; } = whole;

        public BrokenMesh Pieces { get; } = pieces;

        public FigureLook Look { get; } = new() { BreaksInto = pieces };

        public float SecondsSinceHit { get; set; } = SecondsOfTrembling;
    }
}
