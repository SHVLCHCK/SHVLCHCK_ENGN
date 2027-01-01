// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;
using Shvlchck.Traps;

namespace Shvlchck.TrapViews;

/// <summary>
/// Draws the walls that break. Each tile is a block of its own, which falls into solid pieces of earth. Breaking a block takes about 30 milliseconds,
/// so the pieces are made once, before the first room, and every room uses them again.
/// </summary>
/// <example>
/// <code>
/// SoftWallsPicture picture = new(mostInARoom: 4, look, pictures, context.Graphics);
/// // When a room begins:
/// picture.Enter(walls.Tiles);
/// // In each step, for the hits of the step. The effect breaks the block when its file says so:
/// foreach (SoftWallHit hit in walls.Hits)
/// {
///     FigureLook block = picture.Hit(hit.Tile);
///     effects.Start(hit.IsBroken ? breaks : crumbles, picture.GetPlace(hit.Tile)).ShowOn(block);
/// }
/// </code>
/// </example>
public sealed class SoftWallsPicture
{
    /// <summary>A block that was hit trembles for this long, and moves this far, in tiles.</summary>
    private const float SecondsOfTrembling = 0.18f;
    private const float Trembling = 0.03f;
    private const float TremblesPerSecond = 28f;

    /// <summary>How brightly the blocks glow for somebody who sees them, how much that goes up and down, and how often in a second.</summary>
    private const float Glow = 0.45f;
    private const float GlowWaves = 0.2f;
    private const float WavesPerSecond = 0.6f;

    /// <summary>The glow has less blue, so that it looks like the light of a candle.</summary>
    private const float YellowShare = 0.3f;

    /// <summary>A block is a little smaller than its tile, so that its sides do not flicker where it touches a wall.</summary>
    private const float Gap = 0.004f;

    private readonly MeshInstance whole;
    private readonly BrokenMesh[] pieces;
    private readonly float middle;
    private Block[] blocks = [];

    /// <summary>Makes the blocks and their pieces.</summary>
    /// <param name="mostInARoom">How many tiles that break the room with the most of them has.</param>
    /// <param name="look">How they look.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="graphics">The graphics card.</param>
    public SoftWallsPicture(int mostInARoom, SoftWallLook look, PictureShelf shelf, GraphicsDevice graphics)
    {
        middle = look.Height / 2f;
        MeshData shape = MeshData.CreateBox(new Vector3(1f - Gap, look.Height, 1f - Gap));
        whole = new MeshInstance(graphics.CreateMesh(shape), shelf.Get(look.Picture));
        pieces =
        [
            .. Enumerable.Range(0, mostInARoom).Select(index =>
                new BrokenMesh(graphics, shape, BreakMaterial.Earth, new Vector3(0f, 0f, 0.5f), look.Inside, FindChance(index), look.Pieces)),
        ];
    }

    /// <summary>Puts whole blocks where the walls of another room are.</summary>
    /// <param name="walls">The tiles, from <see cref="SoftWalls.Tiles"/>.</param>
    /// <exception cref="ArgumentException">Thrown when there are more than were prepared.</exception>
    public void Enter(IEnumerable<TileMark> walls)
    {
        TileMark[] tiles = [.. walls];

        if (tiles.Length > pieces.Length)
        {
            throw new ArgumentException($"The room has {tiles.Length} tiles that break, but only {pieces.Length} were prepared. Raise 'mostInARoom'.", nameof(walls));
        }

        blocks = [.. tiles.Select((tile, index) => new Block(whole with { Position = FindMiddle(tile) }, pieces[index]))];
    }

    /// <summary>Gives the middle of a block in the world.</summary>
    /// <param name="tile">The number of its tile.</param>
    /// <returns>The middle.</returns>
    public Vector3 GetPlace(int tile)
    {
        return blocks[tile].Whole.Position;
    }

    /// <summary>Lets a block tremble, and prepares it for an effect that breaks it.</summary>
    /// <param name="tile">The number of its tile.</param>
    /// <returns>What an effect can change.</returns>
    public FigureLook Hit(int tile)
    {
        Block block = blocks[tile];
        block.SecondsSinceHit = 0f;
        block.Look.Remember([block.Whole]);
        return block.Look;
    }

    /// <summary>Lets the trembling go on.</summary>
    /// <param name="stepSeconds">How long the step is.</param>
    public void Step(float stepSeconds)
    {
        foreach (Block block in blocks)
        {
            block.SecondsSinceHit = MathF.Min(block.SecondsSinceHit + stepSeconds, SecondsOfTrembling);
        }
    }

    /// <summary>Draws all blocks.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="walls">Which of them are still there.</param>
    /// <param name="glowsAt">The time in the room while they glow, or null while they do not.</param>
    public void Draw(Frame frame, SoftWalls walls, float? glowsAt)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(walls);
        float glow = glowsAt is float seconds ? Glow + (GlowWaves * MathF.Sin(seconds * WavesPerSecond * MathF.Tau)) : 0f;
        Color tint = new(1f + glow, 1f + glow, 1f + (glow * YellowShare), 1f);

        for (int tile = 0; tile < blocks.Length; tile++)
        {
            Block block = blocks[tile];
            float left = 1f - (block.SecondsSinceHit / SecondsOfTrembling);
            float aside = left * Trembling * MathF.Sin(block.SecondsSinceHit * TremblesPerSecond * MathF.Tau);

            // The effect breaks it one step after the rules opened the way, so until then it is still whole.
            if (!walls.IsBroken(tile) || block.Look.IsGone || block.SecondsSinceHit < SecondsOfTrembling)
            {
                block.Look.Draw(frame, block.Whole with { Position = block.Whole.Position + (Vector3.UnitX * aside), Tint = tint });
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

        public FigureLook Look { get; } = new() { BreaksInto = pieces };

        public float SecondsSinceHit { get; set; } = SecondsOfTrembling;
    }
}
