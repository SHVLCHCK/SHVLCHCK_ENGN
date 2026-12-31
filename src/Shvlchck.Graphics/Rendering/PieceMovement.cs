// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Moves a sprite as one piece of its broken figure moves.</summary>
internal readonly struct PieceMovement
{
    private readonly BrokenPiece piece;
    private readonly ThingFrame figure;
    private readonly Vector2 pieceCenter;

    /// <param name="piece">The piece.</param>
    /// <param name="sprite">The sprite before the figure broke.</param>
    /// <param name="camera">The camera, which some sprites always face.</param>
    public PieceMovement(in BrokenPiece piece, in SpriteInstance sprite, in CameraPose camera)
    {
        this.piece = piece;
        figure = ThingFrame.OfSprite(piece.Center, rotation: 0f, sprite.Facing, camera);
        pieceCenter = piece.Pattern.GetCenter(piece.Index);

        ThingFrame thing = ThingFrame.OfSprite(sprite, camera);
        Vector3 middle = thing.FindPlace(piece.Center);
        MiddleSeenFromSprite = new Vector2(middle.X, middle.Y);

        Vector3 place = figure.FindPlace(sprite.Center);
        float farthest = piece.Pattern.GetReach(piece.Index) + (sprite.Size.Length() / 2f);
        HasNothing = piece.Size == 0f
            || piece.Pattern.GetArea(piece.Index) == 0f
            || Vector2.Distance(new Vector2(place.X, place.Y), pieceCenter) > farthest;
    }

    /// <summary>Where the middle of the figure is on the sprite, to its right and up.</summary>
    public Vector2 MiddleSeenFromSprite { get; }

    /// <summary>Whether the piece certainly has nothing of the sprite.</summary>
    public bool HasNothing { get; }

    /// <summary>
    /// Gives the sprite where the piece has moved it. A part of a figure is turned only by the shader, because it is stretched before it breaks.
    /// </summary>
    public SpriteInstance Move(in SpriteInstance sprite)
    {
        SpriteInstance moved = sprite;

        // Without a turn or another size, the place must stay exactly the same.
        if (piece.Rotation != 0f || piece.Size != 1f)
        {
            Vector3 middleOfPiece = piece.Center + (figure.Right * pieceCenter.X) + (figure.Up * pieceCenter.Y);
            Quaternion turn = Quaternion.CreateFromAxisAngle(figure.Front, piece.Rotation);
            moved.Center = middleOfPiece + (Vector3.Transform(sprite.Center - middleOfPiece, turn) * piece.Size);
            moved.Rotation += sprite.Part.IsPart ? 0f : piece.Rotation;
            moved.Size *= piece.Size;
        }

        moved.Center += piece.Offset;
        return moved;
    }

    /// <summary>Gives the figure where the piece has moved it, for the order in which things are drawn.</summary>
    public SpriteFigure? Move(SpriteFigure? partOf)
    {
        return partOf is SpriteFigure whole ? whole with { StandsAt = whole.StandsAt + piece.Offset } : null;
    }
}
